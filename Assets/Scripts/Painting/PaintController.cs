using System.Collections.Generic;
using System.IO;
using CardboardPets.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardboardPets.Painting
{
    /// <summary>
    /// Prototipo 3 — Pintar la cara visible de la pieza recortada.
    /// El mouse se proyecta sobre el plano de la cara frontal -> UV -> sellos sobre PaintCanvas.
    /// Se puede pintar mientras el pincel (su radio) toque la pieza, aunque el centro del cursor quede fuera.
    /// </summary>
    public class PaintController : MonoBehaviour
    {
        enum Tool { Brush, Eraser }

        [Header("Pieza")]
        public float creatureSize = 4f;
        public int canvasSize = 1024;

        [Header("Pincel")]
        public float radiusWorld = 0.12f;
        [Range(0f, 1f)] public float opacity = 1f;
        [Range(0f, 1f)] public float hardness = 0.7f;
        public bool mirror = false;

        // Mismo grosor relativo que el visor de extrusión (0.25 sobre una pieza de 3 unidades).
        float Thickness => ExtrusionDefaults.ThicknessFor(creatureSize);

        static readonly Color[] Palette =
        {
            new Color(0.88f, 0.18f, 0.16f), new Color(0.96f, 0.55f, 0.12f), new Color(0.98f, 0.85f, 0.20f),
            new Color(0.55f, 0.80f, 0.25f), new Color(0.15f, 0.55f, 0.30f), new Color(0.10f, 0.65f, 0.65f),
            new Color(0.35f, 0.70f, 0.95f), new Color(0.15f, 0.30f, 0.80f), new Color(0.50f, 0.25f, 0.70f),
            new Color(0.95f, 0.45f, 0.70f), new Color(0.97f, 0.97f, 0.97f), new Color(0.08f, 0.08f, 0.08f),
            new Color(0.40f, 0.25f, 0.15f), new Color(0.50f, 0.50f, 0.50f),
        };
        static readonly string[] PresetNames = System.Array.FindAll(SampleShapes.Names, n => n != SampleShapes.Names[0]);

        Camera cam;
        GameObject creature;
        Mesh mesh;
        Material edgeMat, plainMat, paintMat;
        Color32[] basePixels;
        PaintCanvas canvas;
        ColorWheel wheel;
        LineRenderer cursorRing;

        List<Vector2> source;
        Rect sourceBounds;
        float uvScale, mirrorU;
        int sampleIndex;
        string status = "";

        Tool tool = Tool.Brush;
        bool holding, strokeOpen, hasLast;
        Vector2 lastPx;

        float yaw, pitch = 4f, dist = 9.5f;
        Rect panelRect;
        Vector2 panelScroll;
        string lastExport = "";

        Color Color => wheel.Color;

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

            wheel = new ColorWheel();
            wheel.SetColor(Palette[0]);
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
            }
            if (mesh != null) Destroy(mesh);
            mesh = CardboardMeshBuilder.Build(source, Thickness, 0.45f);
            creature.GetComponent<MeshFilter>().sharedMesh = mesh;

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

        void OnDestroy()
        {
            SaveToStore();
            if (wheel != null) wheel.Destroy();
        }

        // ------------------------------------------------------------------ Entrada

        float GuiScale() => Mathf.Max(1f, Screen.height / 720f);

        bool PointerOverPanel()
        {
            Vector2 gui = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / GuiScale();
            return panelRect.Contains(gui);
        }

        /// <summary>Proyecta el mouse sobre el plano de la cara frontal (z = -grosor/2).</summary>
        bool TryPickPlane(out Vector3 point)
        {
            point = default;
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            if (ray.direction.z <= 1e-4f) return false;
            float t = (-Thickness * 0.5f - ray.origin.z) / ray.direction.z;
            if (t < 0f) return false;
            point = ray.origin + ray.direction * t;
            return true;
        }

        /// <summary>¿El pincel (con su radio) toca la pieza? El centro del cursor puede estar fuera de la silueta.</summary>
        bool BrushTouchesPiece(Vector3 p)
        {
            if (PolygonUtils.DistanceToPolygon(source, p) <= radiusWorld) return true;
            return mirror && PolygonUtils.DistanceToPolygon(source, new Vector2(-p.x, p.y)) <= radiusWorld;
        }

        Vector2 ToPixel(Vector3 p) =>
            new Vector2((p.x - sourceBounds.xMin) * uvScale, (p.y - sourceBounds.yMin) * uvScale) * canvas.Size;

        float RadiusPx => radiusWorld / creatureSize * canvas.Size;

        void Update()
        {
            if (canvas == null) return;
            if (previewing) { UpdatePreview(); return; }
            HandleShortcuts();
            UpdateCamera();

            bool overUi = PointerOverPanel();
            Vector3 pt = default;
            bool onPlane = !overUi && TryPickPlane(out pt);
            bool canPaint = onPlane && BrushTouchesPiece(pt);
            UpdateRing(canPaint, pt);

            if (!overUi && Input.GetMouseButtonDown(0))
            {
                holding = true;
                hasLast = false;
            }

            if (holding && Input.GetMouseButton(0))
            {
                if (canPaint)
                {
                    if (!strokeOpen) { canvas.BeginStroke(); strokeOpen = true; }
                    Vector2 px = ToPixel(pt);
                    DoStamp(hasLast ? lastPx : px, px);
                    lastPx = px;
                    hasLast = true;
                }
                else hasLast = false;
            }

            if (Input.GetMouseButtonUp(0))
            {
                if (strokeOpen) { canvas.EndStroke(); strokeOpen = false; }
                holding = false;
                hasLast = false;
            }

            canvas.Apply();
        }

        void DoStamp(Vector2 from, Vector2 to)
        {
            bool erase = tool == Tool.Eraser;
            canvas.StampSegment(from, to, RadiusPx, Color, opacity, hardness, erase);
            if (mirror)
            {
                float axis = mirrorU * canvas.Size * 2f;
                canvas.StampSegment(new Vector2(axis - from.x, from.y), new Vector2(axis - to.x, to.y),
                                    RadiusPx, Color, opacity, hardness, erase);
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
            pos -= rot * Vector3.right * 1.7f;    // la pieza queda a la derecha del panel
            cam.transform.SetPositionAndRotation(pos, rot);
        }

        void UpdateRing(bool visible, Vector3 point)
        {
            cursorRing.enabled = visible;
            if (!visible) return;

            Vector3 center = new Vector3(point.x, point.y, -Thickness * 0.5f - 0.02f);
            float lum = 0.299f * Color.r + 0.587f * Color.g + 0.114f * Color.b;
            Color ringColor = (tool == Tool.Eraser || lum < 0.5f) ? Color.white : new Color(0.1f, 0.1f, 0.1f);
            cursorRing.startColor = cursorRing.endColor = ringColor;

            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                cursorRing.SetPosition(i, center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radiusWorld);
            }
        }

        // ------------------------------------------------------------------ UI

        void OnGUI()
        {
            if (canvas == null) return;
            float s = GuiScale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (previewing) { DrawPreviewUI(s); return; }
            panelRect = new Rect(10, 10, 330, Mathf.Min(690f, Screen.height / s - 20f));

            GUI.Box(panelRect, "PROTOTIPO 3 — Pintura");
            GUILayout.BeginArea(new Rect(panelRect.x + 8, panelRect.y + 26, panelRect.width - 16, panelRect.height - 32));
            panelScroll = GUILayout.BeginScrollView(panelScroll);

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tool == Tool.Brush, "Pincel (B)", GUI.skin.button)) tool = Tool.Brush;
            if (GUILayout.Toggle(tool == Tool.Eraser, "Borrador (E)", GUI.skin.button)) tool = Tool.Eraser;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label("Color");
            if (wheel.OnGUI(170f)) tool = Tool.Brush;

            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int i = row * 7; i < row * 7 + 7; i++)
                {
                    var prev = GUI.backgroundColor;
                    GUI.backgroundColor = Palette[i];
                    if (GUILayout.Button("", GUILayout.Width(37), GUILayout.Height(24)))
                    {
                        wheel.SetColor(Palette[i]);
                        tool = Tool.Brush;
                    }
                    GUI.backgroundColor = prev;
                }
                GUILayout.EndHorizontal();
            }
            var p2 = GUI.backgroundColor;
            GUI.backgroundColor = Color;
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
            if (GUILayout.Button("Rellenar todo")) canvas.FillAll(Color, opacity, false);
            if (GUILayout.Button("Borrar todo")) canvas.FillAll(Color, 1f, true);
            GUILayout.EndHorizontal();

            if (!ShapeStore.HasShape || sampleIndex != 0)
            {
                GUILayout.Space(4);
                GUILayout.Label("Silueta de prueba (no hay recorte del taller):");
                int pick = GUILayout.SelectionGrid(-1, PresetNames, 3);
                if (pick >= 0) LoadShape(pick + 1);
            }

            GUILayout.Space(4);
            GUILayout.Label("Click izq: pintar · Click der + arrastrar: orbitar · Rueda: zoom · F: vista frontal");
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status);
            if (!string.IsNullOrEmpty(lastExport)) GUILayout.Label("Exportado: " + lastExport);

            GUILayout.Space(6);
            if (GUILayout.Button("Exportar textura PNG")) Export();
            if (GUILayout.Button("Finalizar  ▶  vista previa de la criatura", GUILayout.Height(30))) StartPreview();
            if (GUILayout.Button("Ver en 3D con grosor  ▶  (Prototipo 2)")) { SaveToStore(); SceneManager.LoadScene("P2_Extrusion"); }
            if (GUILayout.Button("◀  Volver al taller (Prototipo 1)")) { SaveToStore(); SceneManager.LoadScene("P1_Recorte"); }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ Vista previa / entrega a la mesa

        bool previewing;
        float previewT;
        GameObject previewShadow;
        GUIStyle previewTitle;

        void StartPreview()
        {
            if (strokeOpen) { canvas.EndStroke(); strokeOpen = false; }
            holding = false;
            cursorRing.enabled = false;
            previewing = true;
            previewT = 0f;
            if (previewShadow == null) previewShadow = BlobShadow.Create("PreviewShadow");
            previewShadow.SetActive(true);
            canvas.Apply();
        }

        void EndPreview()
        {
            previewing = false;
            creature.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (previewShadow != null) previewShadow.SetActive(false);
        }

        void UpdatePreview()
        {
            previewT += Time.deltaTime;
            float lift = 0.9f + 0.18f * Mathf.Sin(previewT * 1.6f);
            creature.transform.SetPositionAndRotation(new Vector3(0f, lift, 0f), Quaternion.Euler(0f, previewT * 40f, 0f));

            Vector3 target = new Vector3(0f, lift + sourceBounds.height * 0.35f, 0f);
            Quaternion rot = Quaternion.Euler(12f, 0f, 0f);
            cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * (creatureSize * 2.6f), rot);

            float k = Mathf.InverseLerp(0.72f, 1.08f, lift);
            BlobShadow.Place(previewShadow, new Vector3(0f, 0.01f, 0f),
                             creatureSize * 0.42f * Mathf.Lerp(1.05f, 0.9f, k), Mathf.Lerp(0.42f, 0.3f, k));
        }

        void DrawPreviewUI(float s)
        {
            panelRect = Rect.zero;
            float w = Screen.width / s, h = Screen.height / s;

            if (previewTitle == null)
                previewTitle = new GUIStyle(GUI.skin.label)
                    { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(0, 18, w, 36), "Vista previa de tu criatura", previewTitle);

            if (GUI.Button(new Rect(20, h - 70, 210, 48), "◀  Seguir pintando")) EndPreview();
            if (GUI.Button(new Rect(w - 250, h - 70, 230, 48), "Llevar a la mesa  ▶")) BringToTable();
        }

        void BringToTable()
        {
            var normalized = PolygonUtils.NormalizeToBase(source, CreatureStore.StandardSize);
            var face = Instantiate(canvas.Texture);
            face.name = "CreatureFace";
            CreatureStore.Add(normalized, face, Viewer.ExtrusionViewer.DefaultThickness);
            SaveToStore();
            SceneManager.LoadScene("P4_Mesa");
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

    /// <summary>Grosor por defecto de la lámina, expresado relativo al tamaño de la pieza.</summary>
    public static class ExtrusionDefaults
    {
        public static float ThicknessFor(float creatureSize) => Viewer.ExtrusionViewer.DefaultThickness * creatureSize / 3f;
    }
}
