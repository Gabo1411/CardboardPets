using System;
using System.Collections.Generic;
using CardboardPets.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardboardPets.Painting
{
    /// <summary>
    /// Pestaña "Accesorios" de Personalizar a tu criatura: pegar piezas de cartón sobre la criatura y
    /// moverlas, girarlas y escalarlas con gizmos. La cámara es libre (orbita con clic derecho, zoom con la
    /// rueda) pero siempre centrada en el accesorio seleccionado (o en la criatura si no hay ninguno).
    /// </summary>
    public class AccessoryEditor
    {
        public TransformGizmo Gizmo { get; private set; }
        public AccessoryInstance Selected { get; private set; }
        public int Count => items.Count;

        /// <summary>Se llama justo antes de salir a otra escena (para guardar la pintura, etc.).</summary>
        public Action BeforeLeave;

        readonly Camera cam;
        readonly Transform body;
        readonly float creatureSize, bodyHeight, bodyThickness;
        readonly List<AccessoryInstance> items = new List<AccessoryInstance>();

        // cámara orbital
        float yaw, pitch, dist;
        Vector3 focus;
        bool focusInit;
        Vector2 listScroll;

        public AccessoryEditor(Camera camera, Transform creatureRoot, float creatureSize, float bodyHeight, float bodyThickness)
        {
            cam = camera;
            body = creatureRoot;
            this.creatureSize = creatureSize;
            this.bodyHeight = bodyHeight;
            this.bodyThickness = bodyThickness;
            Gizmo = new TransformGizmo(null);
            Rebuild();
        }

        public void Dispose()
        {
            foreach (var it in items) if (it != null) Scenery.Kill(it.gameObject);
            items.Clear();
            Gizmo.Dispose();
        }

        // ------------------------------------------------------------------ Instancias

        /// <summary>(Re)crea los objetos 3D a partir de AccessoryStore.Placed.</summary>
        public void Rebuild()
        {
            foreach (var it in items) if (it != null) Scenery.Kill(it.gameObject);
            items.Clear();
            Selected = null;
            foreach (var p in AccessoryStore.Placed) Spawn(p);
        }

        AccessoryInstance Spawn(PlacedAccessory p)
        {
            var go = AccessoryView.Create(p, body, true);
            var inst = go.GetComponent<AccessoryInstance>();
            items.Add(inst);
            return inst;
        }

        public void AddFromLibrary(AccessoryData d)
        {
            float k = creatureSize / 3f;
            var p = new PlacedAccessory
            {
                Data = d,
                Scale = Vector3.one * k,
                // Cada accesorio nuevo queda un poco delante y al costado del anterior (evita caras superpuestas en el mismo plano).
                Position = new Vector3(0.18f * k * items.Count, bodyHeight * 0.55f,
                                       -(bodyThickness * 0.5f + d.Thickness * k * (0.5f + 1.1f * items.Count) + 0.01f)),
            };
            AccessoryStore.Placed.Add(p);
            Select(Spawn(p));
        }

        public void DeleteSelected()
        {
            if (Selected == null) return;
            AccessoryStore.Placed.Remove(Selected.Placed);
            items.Remove(Selected);
            Scenery.Kill(Selected.gameObject);
            Select(null);
        }

        public void DuplicateSelected()
        {
            if (Selected == null) return;
            Selected.Sync();
            var c = Selected.Placed.Clone();
            c.Position += new Vector3(0.25f, -0.25f, 0f) * (creatureSize / 3f);
            AccessoryStore.Placed.Add(c);
            Select(Spawn(c));
        }

        public void Select(AccessoryInstance inst)
        {
            Selected = inst;
            Gizmo.target = inst != null ? inst.transform : null;
        }

        /// <summary>Guarda el transform de todos los accesorios en sus datos.</summary>
        public void SyncAll() { foreach (var it in items) if (it != null) it.Sync(); }

        // ------------------------------------------------------------------ Cámara y entrada

        public void Enter(float fromYaw, float fromPitch, float fromDist)
        {
            yaw = fromYaw; pitch = fromPitch; dist = Mathf.Clamp(fromDist, 2f, 20f);
            focusInit = false;
        }

        public void Exit()
        {
            Gizmo.Hide();
        }

        public (float yaw, float pitch, float dist) CameraState => (yaw, pitch, dist);

        public void Tick(bool overUi, float dt)
        {
            bool down = Input.GetMouseButtonDown(0) && !overUi;
            bool held = Input.GetMouseButton(0);
            bool up = Input.GetMouseButtonUp(0);

            HandleShortcuts();

            bool used = Gizmo.Tick(cam, Input.mousePosition, down, held, up, Selected != null);
            if (Selected != null && Gizmo.Dragging) Selected.Sync();

            if (down && !used) PickAccessory();

            UpdateCamera(overUi, dt);
        }

        void HandleShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.W)) Gizmo.tool = TransformGizmo.Tool.Move;
            if (Input.GetKeyDown(KeyCode.E)) Gizmo.tool = TransformGizmo.Tool.Rotate;
            if (Input.GetKeyDown(KeyCode.R)) Gizmo.tool = TransformGizmo.Tool.Scale;
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) DeleteSelected();
            if (Input.GetKeyDown(KeyCode.Escape)) Select(null);
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (ctrl && Input.GetKeyDown(KeyCode.D)) DuplicateSelected();
        }

        void PickAccessory()
        {
            Physics.SyncTransforms();
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            AccessoryInstance hit = null;
            if (Physics.Raycast(ray, out RaycastHit h, 200f)) hit = h.collider.GetComponentInParent<AccessoryInstance>();
            Select(hit);
        }

        void UpdateCamera(bool overUi, float dt)
        {
            if (Input.GetMouseButton(1) && !overUi)
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -80f, 80f);
            }
            if (!overUi) dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * 0.6f, 2f, 20f);

            // El foco sigue al accesorio seleccionado (o al cuerpo) con suavidad.
            Vector3 want = Selected != null ? Selected.transform.position : new Vector3(0f, bodyHeight * 0.5f, 0f);
            if (!focusInit) { focus = want; focusInit = true; }
            focus = Vector3.Lerp(focus, want, dt <= 0f ? 1f : 1f - Mathf.Exp(-9f * dt));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos = focus - rot * Vector3.forward * dist;
            pos -= rot * Vector3.right * (1.7f * dist / 9.5f);          // el foco queda a la derecha del panel
            cam.transform.SetPositionAndRotation(pos, rot);
        }

        // ------------------------------------------------------------------ Panel (IMGUI, dentro de un área)

        public void DrawPanel()
        {
            GUILayout.Label("Herramienta", UiTheme.Heading);
            GUILayout.BeginHorizontal();
            var tool = Gizmo.tool;
            if (GUILayout.Toggle(tool == TransformGizmo.Tool.Move, "Mover (W)", GUI.skin.button)) tool = TransformGizmo.Tool.Move;
            if (GUILayout.Toggle(tool == TransformGizmo.Tool.Rotate, "Rotar (E)", GUI.skin.button)) tool = TransformGizmo.Tool.Rotate;
            if (GUILayout.Toggle(tool == TransformGizmo.Tool.Scale, "Escalar (R)", GUI.skin.button)) tool = TransformGizmo.Tool.Scale;
            Gizmo.tool = tool;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            if (Selected != null)
            {
                GUILayout.Label("Seleccionado: " + Selected.Placed.Data.Name);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Duplicar (Ctrl+D)")) DuplicateSelected();
                if (GUILayout.Button("Eliminar (Supr)")) DeleteSelected();
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label("Haz clic sobre un accesorio para seleccionarlo.", UiTheme.Hint);

            GUILayout.Space(6);
            GUILayout.Label("Mis accesorios", UiTheme.Heading);
            if (AccessoryStore.Library.Count == 0)
                GUILayout.Label("Aún no recortaste ninguno. Crea el primero con el botón de abajo.", UiTheme.Hint);
            foreach (var d in AccessoryStore.Library)
                if (GUILayout.Button("+  " + d.Name)) AddFromLibrary(d);

            GUILayout.Space(4);
            if (GUILayout.Button("✂  Recortar un accesorio nuevo  ▶", GUILayout.Height(30)))
            {
                SyncAll();
                BeforeLeave?.Invoke();
                SceneManager.LoadScene(SceneNames.Accesorios);
            }

            GUILayout.Space(4);
            GUILayout.Label("Clic derecho + arrastrar: orbitar · Rueda: zoom. La cámara se centra en el accesorio seleccionado.", UiTheme.Hint);
        }
    }
}
