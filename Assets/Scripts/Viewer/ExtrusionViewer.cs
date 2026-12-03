using System.Collections.Generic;
using CardboardPets.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardboardPets.Viewer
{
    /// <summary>
    /// Prototipo 2 — Visor de la extrusión 2D -> lámina de cartón 3D.
    /// Toma el recorte del taller (ShapeStore) o una silueta de prueba, genera la malla
    /// y deja inspeccionarla con una cámara orbital sobre una "mesa".
    /// Si la pieza del taller fue pintada (Prototipo 3), se ve la pintura en el frente.
    /// </summary>
    public class ExtrusionViewer : MonoBehaviour
    {
        [Header("Criatura")]
        public float creatureSize = 3f;
        [Range(0.02f, 0.6f)] public float thickness = 0.1f;
        public float edgeTile = 0.45f;

        Camera cam;
        WireframeCamera wire;
        GameObject creature, ground;
        Mesh mesh;
        Material plainMat, edgeMat, paintedMat;

        List<Vector2> source;
        int sampleIndex;                      // 0 = recorte del taller
        int polyCount, triCount, vertCount;
        string status = "";

        float yaw = -30f, pitch = 18f, dist = 7f;
        bool autoRotate = true;
        float lastThickness;
        Rect panelRect;

        void Awake()
        {
            cam = Camera.main;
            cam.orthographic = false;
            cam.fieldOfView = 35f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.18f, 0.17f);
            wire = cam.gameObject.GetComponent<WireframeCamera>() ?? cam.gameObject.AddComponent<WireframeCamera>();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.42f, 0.4f);

            var light = FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.shadows = LightShadows.Soft;
                light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                light.intensity = 1.1f;
            }

            plainMat = CardboardTextures.LitMaterial(CardboardTextures.CreateFace(512, 11));
            edgeMat = CardboardTextures.LitMaterial(CardboardTextures.CreateEdge());

            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Table";
            Destroy(ground.GetComponent<Collider>());
            ground.transform.localScale = new Vector3(2f, 1f, 2f);
            ground.GetComponent<Renderer>().sharedMaterial =
                CardboardTextures.LitMaterial(MakeWoodTexture(), 0.1f);

            sampleIndex = ShapeStore.HasShape ? 0 : 1;
            lastThickness = thickness;
            LoadSample(sampleIndex);
        }

        // ------------------------------------------------------------------ Datos

        void LoadSample(int index)
        {
            sampleIndex = index;
            List<Vector2> poly;

            if (index == 0)
            {
                if (!ShapeStore.HasShape)
                {
                    status = "No hay recorte del taller todavía. Usá una silueta de prueba.";
                    return;
                }
                poly = new List<Vector2>(ShapeStore.Current);
            }
            else poly = SampleShapes.Get(index);

            if (!PolygonUtils.TryClean(poly, 0.0005f, 1e-4f, out var clean, out string err))
            {
                status = "Silueta inválida: " + err;
                return;
            }
            source = PolygonUtils.NormalizeToBase(clean, creatureSize);
            status = "";
            Rebuild();
        }

        Material FrontMaterial()
        {
            if (sampleIndex == 0 && PaintStore.HasPaint)
            {
                if (paintedMat == null) paintedMat = CardboardTextures.LitMaterial(PaintStore.Final);
                return paintedMat;
            }
            return plainMat;
        }

        void Rebuild()
        {
            if (source == null) return;
            if (creature == null)
            {
                creature = new GameObject("CardboardCreature");
                creature.AddComponent<MeshFilter>();
                creature.AddComponent<MeshRenderer>();
            }
            if (mesh != null) Destroy(mesh);

            mesh = CardboardMeshBuilder.Build(source, thickness, edgeTile);
            creature.GetComponent<MeshFilter>().sharedMesh = mesh;
            // Submeshes: 0 frente (pintura si existe), 1 canto, 2 dorso liso.
            creature.GetComponent<MeshRenderer>().sharedMaterials = new[] { FrontMaterial(), edgeMat, plainMat };
            creature.transform.position = Vector3.zero;

            polyCount = source.Count;
            vertCount = mesh.vertexCount;
            triCount = (int)((mesh.GetIndexCount(0) + mesh.GetIndexCount(1) + mesh.GetIndexCount(2)) / 3);
            lastThickness = thickness;
        }

        static Texture2D MakeWoodTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            Color baseCol = new Color(0.55f, 0.4f, 0.28f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float g = Mathf.PerlinNoise(x * 0.01f, y * 0.25f) * 0.35f + Mathf.PerlinNoise(x * 0.05f, y * 0.9f) * 0.12f;
                    Color c = baseCol * (0.78f + g);
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        // ------------------------------------------------------------------ Cámara / entrada

        void Update()
        {
            bool overUi = PointerOverPanel();

            if (!overUi && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
            {
                yaw += Input.GetAxis("Mouse X") * 4f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 4f, 2f, 85f);
                autoRotate = false;
            }
            else if (autoRotate) yaw += 20f * Time.deltaTime;

            if (!overUi) dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * 0.6f, 3f, 16f);

            for (int i = 0; i < SampleShapes.Names.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + i)) LoadSample(i);

            Vector3 target = new Vector3(0f, creatureSize * 0.45f, 0f);
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.position = target - rot * Vector3.forward * dist;
            cam.transform.rotation = rot;

            if (!Mathf.Approximately(thickness, lastThickness)) Rebuild();
        }

        float GuiScale() => Mathf.Max(1f, Screen.height / 720f);

        bool PointerOverPanel()
        {
            Vector2 gui = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / GuiScale();
            return panelRect.Contains(gui);
        }

        // ------------------------------------------------------------------ UI

        void OnGUI()
        {
            float s = GuiScale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            panelRect = new Rect(10, 10, 320, 450);

            GUI.Box(panelRect, "PROTOTIPO 2 — Extrusión a cartón");
            GUILayout.BeginArea(new Rect(panelRect.x + 10, panelRect.y + 28, panelRect.width - 20, panelRect.height - 36));

            GUILayout.Label("Silueta (teclas 0-6):");
            for (int i = 0; i < SampleShapes.Names.Length; i++)
            {
                bool disabled = i == 0 && !ShapeStore.HasShape;
                GUI.enabled = !disabled;
                bool selected = i == sampleIndex;
                if (GUILayout.Toggle(selected, $"{i}  {SampleShapes.Names[i]}", GUI.skin.button) && !selected) LoadSample(i);
                GUI.enabled = true;
            }

            GUILayout.Space(6);
            GUILayout.Label($"Grosor: {thickness:0.00}");
            thickness = GUILayout.HorizontalSlider(thickness, 0.02f, 0.6f);

            autoRotate = GUILayout.Toggle(autoRotate, "Rotación automática");
            wire.wireframe = GUILayout.Toggle(wire.wireframe, "Ver topología (alambre)");

            GUILayout.Space(6);
            GUILayout.Label($"Polígono: {polyCount} pts   Malla: {vertCount} vértices / {triCount} triángulos");
            GUILayout.Label("Arrastrá para orbitar, rueda para zoom.");
            if (!string.IsNullOrEmpty(status))
                GUILayout.Label("<color=#ffd27f>" + status + "</color>", Rich());

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Pintar la pieza  ▶  (Prototipo 3)")) SceneManager.LoadScene("P3_Pintura");
            if (GUILayout.Button("◀  Volver al taller (Prototipo 1)")) SceneManager.LoadScene("P1_Recorte");
            GUILayout.EndArea();
        }

        GUIStyle rich;
        GUIStyle Rich()
        {
            if (rich == null) rich = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            return rich;
        }
    }
}
