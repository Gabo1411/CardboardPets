using System.Collections.Generic;
using CardboardPets.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardboardPets.Table
{
    /// <summary>
    /// Prototipo 4 — La mesa de juegos: tapete de cartón sobre una mesa de madera, cámara estilo
    /// Sims/Animal Crossing, criaturas que deambulan a saltitos y que el jugador puede agarrar,
    /// mover y soltar. Si se sueltan fuera de la mesa reaparecen en el centro entre humo.
    /// </summary>
    public class TableController : MonoBehaviour, ITableContext
    {
        [Header("Mesa")]
        public Vector2 tableSize = new Vector2(14f, 9.5f);
        public Vector2 matSize = new Vector2(12.4f, 8.2f);
        public float tableHeight = 2f;

        [Header("Criaturas")]
        public float creatureScale = 0.5f;
        public float holdLift = 1.4f;

        const float MatThickness = 0.06f;

        public float SurfaceY => tableHeight + MatThickness;
        public Rect MatRect { get; private set; }
        public float CameraYaw => sYaw;

        Rect topRect;
        Camera cam;
        Material edgeMat, plainMat;
        readonly List<CreatureActor> actors = new List<CreatureActor>();

        // cámara
        Vector3 camTarget, sTarget;
        float camYaw, camPitch = 48f, camDist = 16f;
        float sYaw, sPitch = 48f, sDist = 16f;

        // agarrar
        CreatureActor held;
        Vector2 grabOffset;

        Rect panelRect;
        string status = "";

        // ------------------------------------------------------------------ Setup

        void Awake()
        {
            MatRect = new Rect(-matSize.x * 0.5f, -matSize.y * 0.5f, matSize.x, matSize.y);
            topRect = new Rect(-tableSize.x * 0.5f, -tableSize.y * 0.5f, tableSize.x, tableSize.y);

            cam = Camera.main;
            cam.orthographic = false;
            cam.fieldOfView = 35f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.17f, 0.15f, 0.14f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.47f, 0.45f);
            var light = FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.8f;
                light.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
            }

            plainMat = CardboardTextures.LitMaterial(CardboardTextures.CreateFace(512, 11));
            edgeMat = CardboardTextures.LitMaterial(CardboardTextures.CreateEdge());

            BuildTable();

            camTarget = sTarget = new Vector3(0f, tableHeight, 0f);
            sYaw = camYaw = 0f;

            foreach (var data in CreatureStore.All) SpawnActor(data);
            ApplyCamera(0f);
        }

        void BuildTable()
        {
            var wood = CardboardTextures.LitMaterial(CardboardTextures.CreateWood(), 0.15f);
            wood.mainTextureScale = new Vector2(4f, 3f);

            // Suelo
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            Destroy(floor.GetComponent<Collider>());
            floor.transform.localScale = new Vector3(8f, 1f, 8f);
            floor.GetComponent<Renderer>().sharedMaterial =
                new Material(Shader.Find("Standard")) { color = new Color(0.30f, 0.26f, 0.24f) };

            // Tablero
            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "TableTop";
            Destroy(top.GetComponent<Collider>());
            top.transform.position = new Vector3(0f, tableHeight - 0.125f, 0f);
            top.transform.localScale = new Vector3(tableSize.x, 0.25f, tableSize.y);
            top.GetComponent<Renderer>().sharedMaterial = wood;

            // Patas
            float lx = tableSize.x * 0.5f - 0.7f, lz = tableSize.y * 0.5f - 0.7f;
            float legH = tableHeight - 0.25f;
            for (int i = 0; i < 4; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "Leg" + i;
                Destroy(leg.GetComponent<Collider>());
                leg.transform.position = new Vector3((i % 2 == 0 ? -lx : lx), legH * 0.5f, (i < 2 ? -lz : lz));
                leg.transform.localScale = new Vector3(0.55f, legH, 0.55f);
                leg.GetComponent<Renderer>().sharedMaterial = wood;
            }

            // Tapete de cartón
            var mat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mat.name = "CardboardMat";
            Destroy(mat.GetComponent<Collider>());
            mat.transform.position = new Vector3(0f, tableHeight + MatThickness * 0.5f, 0f);
            mat.transform.localScale = new Vector3(matSize.x, MatThickness, matSize.y);
            mat.GetComponent<Renderer>().sharedMaterial = CardboardTextures.LitMaterial(MakeMatTexture(), 0.05f);
        }

        /// <summary>Cartón con un borde punteado impreso, como un tapete de juego.</summary>
        Texture2D MakeMatTexture()
        {
            int w = 640;
            int h = Mathf.RoundToInt(w * matSize.y / matSize.x);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            var kraft = new Color(0.78f, 0.60f, 0.39f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)w, fy = y / (float)h;
                    float n = (Mathf.PerlinNoise(fx * 8f, fy * 6f) - 0.5f) * 0.16f
                            + (Mathf.PerlinNoise(fx * 90f, fy * 14f) - 0.5f) * 0.12f;
                    Color c = kraft * (1f + n);

                    int dEdge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    if (dEdge >= 20 && dEdge <= 25)
                    {
                        bool horizontal = Mathf.Min(y, h - 1 - y) < Mathf.Min(x, w - 1 - x);
                        int along = horizontal ? x : y;
                        if ((along / 18) % 2 == 0) c *= 0.7f;
                    }
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        // ------------------------------------------------------------------ Criaturas

        CreatureActor SpawnActor(CreatureData data)
        {
            var go = new GameObject(data.Name);
            go.transform.SetParent(transform, false);
            var actor = go.AddComponent<CreatureActor>();
            actor.Init(data, this, edgeMat, plainMat, creatureScale);

            bool arrived = !data.HasPosition;
            Vector2 pos = arrived
                ? (actors.Count > 0 ? Random.insideUnitCircle * 1.5f : Vector2.zero)
                : new Vector2(data.Position.x, data.Position.z);
            actors.Add(actor);
            actor.SpawnAt(pos, arrived);
            if (arrived) SmokePuff.Spawn(new Vector3(pos.x, SurfaceY + 0.4f, pos.y), 1f);
            return actor;
        }

        void AddTestCreature()
        {
            int idx = Random.Range(1, SampleShapes.Names.Length);
            if (!PolygonUtils.TryClean(SampleShapes.Get(idx), 0.0005f, 1e-4f, out var clean, out _)) return;
            var poly = PolygonUtils.NormalizeToBase(clean, CreatureStore.StandardSize);
            Color tint = Color.HSVToRGB(Random.value, 0.55f, 0.95f);
            var face = CardboardTextures.CreateTinted(tint, 256, Random.Range(1, 999));
            var data = CreatureStore.Add(poly, face, Viewer.ExtrusionViewer.DefaultThickness);
            SpawnActor(data);
        }

        void ClearTable()
        {
            held = null;
            foreach (var a in actors) if (a != null) Destroy(a.gameObject);
            actors.Clear();
            CreatureStore.Clear();
        }

        void SavePositions()
        {
            foreach (var a in actors)
            {
                if (a == null || a.Data == null) continue;
                a.Data.HasPosition = true;
                a.Data.Position = new Vector3(a.Ground.x, 0f, a.Ground.y);
            }
        }

        void OnDestroy() { SavePositions(); }

        // ITableContext
        public Vector2 PickWanderTarget(CreatureActor who)
        {
            float margin = Mathf.Max(0.3f, who.HalfWidth + 0.2f);
            Rect r = MatRect;
            float x0 = r.xMin + margin, x1 = Mathf.Max(x0, r.xMax - margin);
            float y0 = r.yMin + margin, y1 = Mathf.Max(y0, r.yMax - margin);

            Vector2 best = who.Ground;
            float bestScore = -1f;
            for (int i = 0; i < 6; i++)
            {
                var cand = new Vector2(Random.Range(x0, x1), Random.Range(y0, y1));
                float score = 1000f;
                foreach (var o in actors)
                    if (o != null && o != who) score = Mathf.Min(score, Vector2.Distance(cand, o.Ground));
                if (score > bestScore) { bestScore = score; best = cand; }
            }
            return best;
        }

        /// <summary>Empuja suavemente a las criaturas que se amontonan.</summary>
        void Separate(float dt)
        {
            for (int i = 0; i < actors.Count; i++)
                for (int j = i + 1; j < actors.Count; j++)
                {
                    var a = actors[i]; var b = actors[j];
                    if (a == null || b == null) continue;
                    if (!Movable(a) || !Movable(b)) continue;

                    Vector2 d = b.Ground - a.Ground;
                    float min = (a.WorldWidth + b.WorldWidth) * 0.3f;
                    float dist = d.magnitude;
                    if (dist >= min) continue;
                    Vector2 dir = dist > 1e-3f ? d / dist : Vector2.right;
                    float push = (min - dist) * 2f * dt;
                    a.Ground -= dir * push;
                    b.Ground += dir * push;
                }
        }

        static bool Movable(CreatureActor a) =>
            a.CurrentMode == CreatureActor.Mode.Idle || a.CurrentMode == CreatureActor.Mode.Hopping;

        // ------------------------------------------------------------------ Entrada

        float GuiScale() => Mathf.Max(1f, Screen.height / 720f);

        bool PointerOverPanel()
        {
            Vector2 gui = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / GuiScale();
            return panelRect.Contains(gui);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool overUi = PointerOverPanel();

            HandleCamera(dt, overUi);
            HandleGrab(overUi);

            foreach (var a in actors) if (a != null) a.Tick(dt);
            Separate(dt);
            ApplyCamera(dt);
        }

        void HandleCamera(float dt, bool overUi)
        {
            if (!overUi)
            {
                if (Input.GetMouseButton(1))
                {
                    camYaw += Input.GetAxis("Mouse X") * 3f;
                    camPitch = Mathf.Clamp(camPitch - Input.GetAxis("Mouse Y") * 3f, 20f, 78f);
                }
                camDist = Mathf.Clamp(camDist - Input.mouseScrollDelta.y * 1.2f, 6f, 26f);

                if (Input.GetMouseButton(2))
                    Pan(-Input.GetAxis("Mouse X") * camDist * 0.05f, -Input.GetAxis("Mouse Y") * camDist * 0.05f);
            }

            float h = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float v = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            if (h != 0f || v != 0f) Pan(h * 9f * dt, v * 9f * dt);
        }

        void Pan(float right, float forward)
        {
            float r = camYaw * Mathf.Deg2Rad;
            Vector3 fwd = new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
            Vector3 rgt = new Vector3(Mathf.Cos(r), 0f, -Mathf.Sin(r));
            camTarget += rgt * right + fwd * forward;
            camTarget.x = Mathf.Clamp(camTarget.x, topRect.xMin, topRect.xMax);
            camTarget.z = Mathf.Clamp(camTarget.z, topRect.yMin, topRect.yMax);
        }

        void ApplyCamera(float dt)
        {
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-12f * dt);
            sYaw = Mathf.LerpAngle(sYaw, camYaw, k);
            sPitch = Mathf.Lerp(sPitch, camPitch, k);
            sDist = Mathf.Lerp(sDist, camDist, k);
            sTarget = Vector3.Lerp(sTarget, camTarget, k);

            Quaternion rot = Quaternion.Euler(sPitch, sYaw, 0f);
            cam.transform.SetPositionAndRotation(sTarget - rot * Vector3.forward * sDist, rot);
        }

        void HandleGrab(bool overUi)
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);

            if (held == null)
            {
                CreatureActor under = null;
                if (!overUi && Physics.Raycast(ray, out RaycastHit hit, 100f))
                    under = hit.collider.GetComponentInParent<CreatureActor>();

                foreach (var a in actors) if (a != null) a.Hovered = a == under;

                if (under != null && Input.GetMouseButtonDown(0) &&
                    under.CurrentMode != CreatureActor.Mode.Spawning)
                {
                    held = under;
                    held.Hovered = false;
                    held.Grab(holdLift);
                    Vector2 planeHit = RayToHoldPlane(ray);
                    grabOffset = held.Ground - planeHit;
                }
                return;
            }

            if (Input.GetMouseButton(0))
            {
                held.SetHeldTarget(RayToHoldPlane(ray) + grabOffset);
            }
            else
            {
                Vector2 at = held.Ground;
                if (topRect.Contains(at))
                {
                    held.Drop();
                }
                else
                {
                    // Soltada fuera de la mesa: reaparece en el centro con humo.
                    Vector2 center = Vector2.zero;
                    held.SpawnAt(center, true);
                    SmokePuff.Spawn(new Vector3(center.x, SurfaceY + 0.4f, center.y), 1f);
                }
                held = null;
            }
        }

        Vector2 RayToHoldPlane(Ray ray)
        {
            var plane = new Plane(Vector3.up, new Vector3(0f, SurfaceY + holdLift, 0f));
            if (plane.Raycast(ray, out float enter))
            {
                Vector3 p = ray.GetPoint(enter);
                return new Vector2(p.x, p.z);
            }
            return held != null ? held.Ground : Vector2.zero;
        }

        // ------------------------------------------------------------------ UI

        void OnGUI()
        {
            float s = GuiScale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            panelRect = new Rect(10, 10, 320, 330);

            GUI.Box(panelRect, "PROTOTIPO 4 — Mesa de juegos");
            GUILayout.BeginArea(new Rect(panelRect.x + 10, panelRect.y + 28, panelRect.width - 20, panelRect.height - 36));

            GUILayout.Label($"Criaturas en la mesa: {actors.Count}");
            GUILayout.Label("Click izq sobre una criatura: agarrarla y moverla; soltar para dejarla caer. " +
                            "Fuera de la mesa reaparece en el centro.");
            GUILayout.Label("Click der + arrastrar: rotar · Click central o WASD: desplazar · Rueda: zoom");
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Agregar criatura de prueba")) AddTestCreature();
            if (GUILayout.Button("Vaciar mesa")) ClearTable();
            GUI.enabled = ShapeStore.HasShape;
            if (GUILayout.Button("◀  Volver a pintar (Prototipo 3)")) { SavePositions(); SceneManager.LoadScene("P3_Pintura"); }
            GUI.enabled = true;
            if (GUILayout.Button("Crear otra criatura  ▶  (Taller)")) { SavePositions(); SceneManager.LoadScene("P1_Recorte"); }
            GUILayout.EndArea();
        }
    }
}
