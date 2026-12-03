using System.Collections.Generic;
using System.IO;
using CardboardPets.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardboardPets.Painting
{
    /// <summary>
    /// Prototipo 3 — Pintar la cara visible de la pieza recortada.
    /// Raycast del mouse contra la malla extruida -> UV -> sellos sobre PaintCanvas.
    /// Pincel, borrador, rellenar, simetría y deshacer/rehacer.
    /// </summary>
    public class PaintController : MonoBehaviour
    {
        enum Tool { Brush, Eraser }

        [Header("Pieza")]
        public float creatureSize = 4f;
        public float thickness = 0.1f;
        public int canvasSize = 1024;

        [Header("Pincel")]
        public float radiusWorld = 0.12f;
        [Range(0f, 1f)] public float opacity = 1f;
        [Range(0f, 1f)] public float hardness = 0.7f;
        public bool mirror = false;

        static readonly Color[] Palette =
        {
            new Color(0.88f, 0.18f, 0.16f), new Color(0.96f, 0.55f, 0.12f), new Color(0.98f, 0.85f, 0.20f),
            new Color(0.55f, 0.80f, 0.25f), new Color(0.15f, 0.55f, 0.30f), new Color(0.10f, 0.65f, 0.65f),
            new Color(0.35f, 0.70f, 0.95f), new Color(0.15f, 0.30f, 0.80f), new Color(0.50f, 0.25f, 0.70f),
            new Color(0.95f, 0.45f, 0.70f), new Color(0.97f, 0.97f, 0.97f), new Color(0.08f, 0.08f, 0.08f),
            new Color(0.40f, 0.25f, 0.15f), new Color(0.50f, 0.50f, 0.50f),
        };

        Camera cam;
        GameObject creature;
        MeshCollider col;
        Mesh mesh;
        Material edgeMat, plainMat, paintMat;
        Color32[] basePixels;
        PaintCanvas canvas;
        LineRenderer cursorRing;

        List<Vector2> source;
        Rect sourceBounds;
        float uvScale, mirrorU;
        int sampleIndex;
        string status = "";

        Tool tool = Tool.Brush;
        Color color = new Color(0.88f, 0.18f, 0.16f);
        bool stroking, hasLast;
        Vector2 lastPx;

        float yaw, pitch = 4f, dist = 9.5f;
        Rect panelRect;
        string lastExport = "";

        // ------------------------------------------------------------------ Setup

        void Awake()
        {
            cam = Camera.main;
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.20f, 0.18f, 0.17f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.5f);
            var light = FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.intensity = 0.9f;
                light.shadows = LightShadows.None;
                light.transform.rotation = Quaternion.Euler(25f, -15f, 0f);
            }

            var baseTex = CardboardTextures.CreateFace(canvasSize, 11);
            basePixels = baseTex.GetPixels32();
            Destroy(baseTex);

            plainMat = CardboardTextures.LitMaterial(CardboardTextures.CreateFace(512, 11));
            edgeMat = CardboardTextures.LitMaterial(CardboardTextures.CreateEdge());

            cursorRing = MakeRing();

            sampleIndex = ShapeStore.HasShape ? 0 : 3;
            LoadShape(sampleIndex);
        }

        LineRenderer MakeRing()
        {
            var go = new GameObject("BrushRing");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = CardboardTextures.UnlitMaterial(Color.white);
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = 48;
            lr.startWidth = lr.endWidth = 0.025f;
            lr.enabled = false;
            return lr;
        }

        void LoadShape(int index)
        {
            sampleIndex = index;
            List<Vector2> poly = index == 0 && ShapeStore.HasShape
                ? new List<Vector2>(ShapeStore.Current)
                : SampleShapes.Get(Mathf.Max(1, index));

            if (!PolygonUtils.TryClean(poly, 0.0005f, 1e-4f, out var clean, out string err))
            {
                status = "Silueta inválida: " + err;
                return;
            }
            source = PolygonUtils.NormalizeToBase(clean, creatureSize);
            sourceBounds = PolygonUtils.Bounds(source);
            uvScale = 1f / Mathf.Max(sourceBounds.width, sourceBounds.height);
            mirrorU = (0f - sourceBounds.xMin) * uvScale;     // eje de simetría (x = 0 de la pieza)

            if (creature == null)
            {
                creature = new GameObject("PaintablePiece");
                creature.AddComponent<MeshFilter>();
                creature.AddComponent<MeshRenderer>();
                col = creature.AddComponent<MeshCollider>();
            }
            if (mesh != null) Destroy(mesh);
            mesh = CardboardMeshBuilder.Build(source, thickness, 0.45f);
            creature.GetComponent<MeshFilter>().sharedMesh = mesh;
            col.sharedMesh = null;
            col.sharedMesh = mesh;

            // Lienzo: retoma la pintura previa solo para la pieza del taller.
            Color32[] existing = index == 0 && PaintStore.Layer != null && PaintStore.Size == canvasSize
                ? PaintStore.Layer : null;
            canvas = new PaintCanvas(canvasSize, basePixels, existing);
            if (paintMat == null) paintMat = CardboardTextures.LitMaterial(canvas.Texture, 0.12f);
            else paintMat.mainTexture = canvas.Texture;

            creature.GetComponent<MeshRenderer>().sharedMaterials = new[] { paintMat, edgeMat, plainMat };
            status = index == 0 ? "" : "Silueta de prueba (no se guarda para el taller).";
        }

        void SaveToStore()
        {
            if (sampleIndex == 0 && canvas != null) PaintStore.Save(canvas.Layer, canvas.Size, canvas.Texture);
        }

        void OnDestroy() { SaveToStore(); }

        // ------------------------------------------------------------------ Entrada

        float GuiScale() => Mathf.Max(1f, Screen.height / 720f);

        bool PointerOverPanel()
        {
            Vector2 gui = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / GuiScale();
            return panelRect.Contains(gui);
        }

        bool TryPick(out RaycastHit hit)
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out hit, 100f) && hit.collider == col && hit.normal.z < -0.5f)
                return true;
            return false;
        }

        float RadiusPx => radiusWorld / creatureSize * canvas.Size;

        void Update()
        {
            if (canvas == null) return;
            HandleShortcuts();
            UpdateCamera();

            bool overUi = PointerOverPanel();
            RaycastHit hit = default;
            bool hover = !overUi && TryPick(out hit);

            UpdateRing(hover, hit);

            if (!overUi && Input.GetMouseButtonDown(0) && hover)
            {
                canvas.BeginStroke();
                stroking = true;
                hasLast = false;
            }

            if (stroking && Input.GetMouseButton(0))
            {
                if (hover)
                {
                    Vector2 px = hit.textureCoord * canvas.Size;
                    Vector2 from = hasLast ? lastPx : px;
                    DoStamp(from, px);
                    lastPx = px;
                    hasLast = true;
                }
                else hasLast = false;
            }

            if (stroking && Input.GetMouseButtonUp(0))
            {
                canvas.EndStroke();
                stroking = false;
                hasLast = false;
            }

            canvas.Apply();
        }

        void DoStamp(Vector2 from, Vector2 to)
        {
            bool erase = tool == Tool.Eraser;
            canvas.StampSegment(from, to, RadiusPx, color, opacity, hardness, erase);
            if (mirror)
            {
                float axis = mirrorU * canvas.Size * 2f;
                Vector2 f2 = new Vector2(axis - from.x, from.y);
                Vector2 t2 = new Vector2(axis - to.x, to.y);
                canvas.StampSegment(f2, t2, RadiusPx, color, opacity, hardness, erase);
            }
        }

        void HandleShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.B)) tool = Tool.Brush;
            if (Input.GetKeyDown(KeyCode.E)) tool = Tool.Eraser;
            if (Input.GetKeyDown(KeyCode.LeftBracket)) radiusWorld = Mathf.Max(0.02f, radiusWorld * 0.8f);
            if (Input.GetKeyDown(KeyCode.RightBracket)) radiusWorld = Mathf.Min(0.6f, radiusWorld * 1.25f);
            if (Input.GetKeyDown(KeyCode.M)) mirror = !mirror;
            if (Input.GetKeyDown(KeyCode.F)) { yaw = 0f; pitch = 4f; dist = 9.5f; }

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (ctrl && Input.GetKeyDown(KeyCode.Z)) canvas.Undo();
            if (ctrl && Input.GetKeyDown(KeyCode.Y)) canvas.Redo();
        }

        void UpdateCamera()
        {
            if (Input.GetMouseButton(1) && !PointerOverPanel())
            {
                yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * 3f, -70f, 70f);
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -45f, 60f);
            }
            if (!PointerOverPanel()) dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * 0.6f, 4f, 16f);

            Vector3 target = new Vector3(0f, sourceBounds.height * 0.5f, 0f);
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos = target - rot * Vector3.forward * dist;
            // Desplaza la pieza hacia la derecha en pantalla para que no quede detrás del panel.
            pos -= cam.transform.right * 1.7f;
            cam.transform.SetPositionAndRotation(pos, rot);
        }

        void UpdateRing(bool hover, RaycastHit hit)
        {
            cursorRing.enabled = hover;
            if (!hover) return;

            Vector3 n = hit.normal;
            Vector3 right = Vector3.Cross(Vector3.up, n);
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(n, right);
            Vector3 center = hit.point + n * 0.02f;

            float lum = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            Color ringColor = (tool == Tool.Eraser || lum < 0.5f) ? Color.white : new Color(0.1f, 0.1f, 0.1f);
            cursorRing.startColor = cursorRing.endColor = ringColor;

            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                cursorRing.SetPosition(i, center + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * radiusWorld);
            }
        }

        // ------------------------------------------------------------------ UI

        void OnGUI()
        {
            if (canvas == null) return;
            float s = GuiScale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            panelRect = new Rect(10, 10, 330, 650);

            GUI.Box(panelRect, "PROTOTIPO 3 — Pintura");
            GUILayout.BeginArea(new Rect(panelRect.x + 10, panelRect.y + 26, panelRect.width - 20, panelRect.height - 32));

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tool == Tool.Brush, "Pincel (B)", GUI.skin.button)) tool = Tool.Brush;
            if (GUILayout.Toggle(tool == Tool.Eraser, "Borrador (E)", GUI.skin.button)) tool = Tool.Eraser;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label("Color");
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int i = row * 7; i < row * 7 + 7; i++)
                {
                    var prev = GUI.backgroundColor;
                    GUI.backgroundColor = Palette[i];
                    if (GUILayout.Button("", GUILayout.Width(38), GUILayout.Height(24)))
                    {
                        color = Palette[i];
                        tool = Tool.Brush;
                    }
                    GUI.backgroundColor = prev;
                }
                GUILayout.EndHorizontal();
            }
            color.r = Slider("R", color.r, 0f, 1f);
            color.g = Slider("G", color.g, 0f, 1f);
            color.b = Slider("B", color.b, 0f, 1f);
            var p2 = GUI.backgroundColor;
            GUI.backgroundColor = color;
            GUILayout.Button("Color actual", GUILayout.Height(22));
            GUI.backgroundColor = p2;

            GUILayout.Space(4);
            radiusWorld = Slider("Tamaño ([ ])", radiusWorld, 0.02f, 0.6f);
            opacity = Slider("Opacidad", opacity, 0.05f, 1f);
            hardness = Slider("Dureza", hardness, 0f, 1f);
            mirror = GUILayout.Toggle(mirror, "Simetría izquierda/derecha (M)");

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUI.enabled = canvas.CanUndo;
            if (GUILayout.Button("Deshacer (Ctrl+Z)")) canvas.Undo();
            GUI.enabled = canvas.CanRedo;
            if (GUILayout.Button("Rehacer (Ctrl+Y)")) canvas.Redo();
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Rellenar todo")) canvas.FillAll(color, opacity, false);
            if (GUILayout.Button("Borrar todo")) canvas.FillAll(color, 1f, true);
            GUILayout.EndHorizontal();

            if (!ShapeStore.HasShape || sampleIndex != 0)
            {
                GUILayout.Space(4);
                GUILayout.Label("Silueta de prueba:");
                GUILayout.BeginHorizontal();
                for (int i = 1; i < SampleShapes.Names.Length; i++)
                    if (GUILayout.Button(i.ToString(), GUILayout.Width(36))) LoadShape(i);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            GUILayout.Label("Click izq: pintar · Click der + arrastrar: orbitar · Rueda: zoom · F: vista frontal");
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status);
            if (!string.IsNullOrEmpty(lastExport)) GUILayout.Label("Exportado: " + lastExport);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Exportar textura PNG")) Export();
            if (GUILayout.Button("Ver en 3D con grosor  ▶  (Prototipo 2)")) { SaveToStore(); SceneManager.LoadScene("P2_Extrusion"); }
            if (GUILayout.Button("◀  Volver al taller (Prototipo 1)")) { SaveToStore(); SceneManager.LoadScene("P1_Recorte"); }
            GUILayout.EndArea();
        }

        static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(95));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return value;
        }

        void Export()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "pintura_cartulina.png");
                File.WriteAllBytes(path, canvas.Texture.EncodeToPNG());
                lastExport = path;
            }
            catch (System.Exception e) { lastExport = "error: " + e.Message; }
        }
    }
}
