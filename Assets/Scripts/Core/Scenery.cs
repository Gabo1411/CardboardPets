using System.Collections.Generic;
using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>
    /// Utilidades para armar escenografía procedural: geometría simple (paredes de una cara, tornos,
    /// varillas) y texturas (tablones, yeso, alfombra, tela, cielo, bokeh...). Todo se genera por código.
    /// </summary>
    public static class Scenery
    {
        // ------------------------------------------------------------------ Utilidades

        public static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        public static Material Lit(Color color, float smoothness = 0.05f)
        {
            var m = new Material(Shader.Find("Standard")) { color = color };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>Material que brilla por sí solo (bombillas, cielo tras la ventana).</summary>
        public static Material Emissive(Color color, float strength = 1f)
        {
            var m = new Material(Shader.Find("Standard")) { color = color };
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * strength);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        public static Material Unlit(Texture tex, Color tint)
        {
            return new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, color = tint };
        }

        public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat,
                                     bool castShadow = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Kill(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            if (!castShadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Kill(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Cilindro que une dos puntos.</summary>
        public static GameObject Rod(string name, Transform parent, Vector3 a, Vector3 b, float radius, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Kill(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            Vector3 d = b - a;
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(radius * 2f, d.magnitude * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Rectángulo de UNA sola cara que mira hacia (right × up). Visto desde atrás es invisible,
        /// lo que permite que la cámara salga de la habitación sin ver paredes por fuera.
        /// </summary>
        public static GameObject Plane(string name, Transform parent, Vector3 center, Vector3 right, Vector3 up,
                                       float width, float height, Material mat, float uvPerUnit = 0.1f,
                                       bool castShadow = true)
        {
            right = right.normalized; up = up.normalized;
            Vector3 r = right * (width * 0.5f), u = up * (height * 0.5f);
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { -r - u, -r + u, r + u, r - u };
            mesh.uv = new[]
            {
                Vector2.zero, new Vector2(0f, height * uvPerUnit),
                new Vector2(width * uvPerUnit, height * uvPerUnit), new Vector2(width * uvPerUnit, 0f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };      // sentido horario visto desde (right × up)
            Vector3 n = Vector3.Cross(right, up).normalized;
            mesh.normals = new[] { n, n, n, n };
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = castShadow
                ? UnityEngine.Rendering.ShadowCastingMode.TwoSided
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Superficie de revolución (macetas, tazas, pantallas de lámpara). Perfil = (radio, altura).</summary>
        public static GameObject Lathe(string name, Transform parent, Vector3 position, IList<Vector2> profile,
                                       Material mat, int segments = 28, bool doubleSided = false, float uvTile = 1f)
        {
            int rows = profile.Count;
            int ring = segments + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float totalLen = 0f;
            for (int i = 1; i < rows; i++) totalLen += Vector2.Distance(profile[i - 1], profile[i]);
            float acc = 0f;

            for (int i = 0; i < rows; i++)
            {
                if (i > 0) acc += Vector2.Distance(profile[i - 1], profile[i]);
                for (int s = 0; s < ring; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
                    uvs.Add(new Vector2(s / (float)segments * uvTile, acc / Mathf.Max(totalLen, 1e-4f) * uvTile));
                }
            }
            for (int i = 0; i < rows - 1; i++)
                for (int s = 0; s < segments; s++)
                {
                    int a0 = i * ring + s, a1 = a0 + 1, b0 = a0 + ring, b1 = b0 + 1;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();

            if (doubleSided)
            {
                // Copia con las caras invertidas para ver también el interior.
                int n = verts.Count;
                var normals = new List<Vector3>(mesh.normals);
                for (int i = 0; i < n; i++) { verts.Add(verts[i]); uvs.Add(uvs[i]); normals.Add(-normals[i]); }
                int triCount = tris.Count;
                for (int i = 0; i < triCount; i += 3) { tris.Add(tris[i] + n); tris.Add(tris[i + 2] + n); tris.Add(tris[i + 1] + n); }
                mesh.Clear();
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetNormals(normals);
                mesh.SetTriangles(tris, 0);
            }
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ------------------------------------------------------------------ Texturas

        static Texture2D NewTex(int w, int h, bool repeat, bool mips = true)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, mips)
            {
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
        }

        /// <summary>smoothstep estilo shader (Mathf.SmoothStep interpola, no es esto).</summary>
        static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 144665;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>Tablones de madera horizontales con vetas, ranuras y juntas escalonadas.</summary>
        public static Texture2D CreatePlanks(Color baseColor, int rows = 6, int seed = 3, int size = 512)
        {
            var tex = NewTex(size, size, true);
            var px = new Color32[size * size];
            int rowH = size / rows;
            for (int y = 0; y < size; y++)
            {
                int row = y / rowH;
                float rowTone = 0.86f + Hash(row, 0, seed) * 0.26f;
                float joint = Hash(row, 7, seed) * size;
                for (int x = 0; x < size; x++)
                {
                    // El segmento (entre juntas) cambia de tono.
                    int seg = (x + (int)joint) / (size / 2);
                    float segTone = 0.94f + Hash(row, seg + 11, seed) * 0.12f;
                    float fx = x / (float)size, fy = y / (float)size;
                    float grain = Mathf.PerlinNoise(seed * 9f + fx * 9f + row * 3.1f, fy * 90f) - 0.5f;
                    float fine = Mathf.PerlinNoise(fx * 120f, fy * 40f + row) - 0.5f;
                    Color c = baseColor * (rowTone * segTone * (1f + grain * 0.22f + fine * 0.08f));

                    int ry = y % rowH;
                    if (ry < 2 || ry >= rowH - 1) c *= 0.45f;                         // ranura entre tablones
                    int jx = (x + (int)joint) % (size / 2);
                    if (jx < 2) c *= 0.5f;                                              // junta
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>Yeso/pintura de pared: color liso con una textura muy sutil.</summary>
        public static Texture2D CreatePlaster(Color color, int size = 256, int seed = 5)
        {
            var tex = NewTex(size, size, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fx = x / (float)size, fy = y / (float)size;
                    float n = (Mathf.PerlinNoise(seed + fx * 4f, seed + fy * 4f) - 0.5f) * 0.05f
                            + (Hash(x, y, seed) - 0.5f) * 0.025f;
                    Color c = color * (1f + n);
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        public static Texture2D CreateFabric(Color color, int size = 128, int seed = 2)
        {
            var tex = NewTex(size, size, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float weave = ((x / 2 + y / 2) % 2 == 0 ? 1f : 0.93f);
                    float n = (Hash(x, y, seed) - 0.5f) * 0.08f;
                    Color c = color * (weave + n);
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>Alfombra tejida: campo con rombos, bandas y flecos de color.</summary>
        public static Texture2D CreateRug(Color field, Color accent, Color cream, int w = 512, int h = 384)
        {
            var tex = NewTex(w, h, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)w, fy = y / (float)h;
                    int d = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    Color c = field;
                    if (d < 10) c = cream;
                    else if (d < 26) c = accent;
                    else if (d < 34) c = cream;
                    else if (d < 52) c = Color.Lerp(field, accent, ((x / 12 + y / 12) % 2 == 0) ? 0.6f : 0.15f);
                    else if (d < 58) c = cream;
                    else
                    {
                        // rombos
                        float u = Mathf.Abs(Mathf.Repeat(x / 56f, 1f) - 0.5f);
                        float v = Mathf.Abs(Mathf.Repeat(y / 56f, 1f) - 0.5f);
                        if (u + v < 0.30f) c = Color.Lerp(field, cream, 0.75f);
                        if (u + v < 0.16f) c = accent;
                    }
                    float weave = ((x + y) % 2 == 0 ? 1f : 0.95f) + (Hash(x, y, 4) - 0.5f) * 0.08f;
                    c *= weave;
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>Cielo claro para ver por la ventana.</summary>
        public static Texture2D CreateSky(int w = 128, int h = 128)
        {
            var tex = NewTex(w, h, false, false);
            var px = new Color32[w * h];
            Color top = new Color(0.62f, 0.80f, 0.98f), bottom = new Color(1f, 0.93f, 0.76f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = y / (float)h;
                    Color c = Color.Lerp(bottom, top, t);
                    float cloud = Mathf.PerlinNoise(x * 0.05f + 3f, y * 0.09f);
                    c = Color.Lerp(c, Color.white, Smooth(0.55f, 0.85f, cloud) * 0.7f);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        /// <summary>Cuadro abstracto: paisaje de colinas con sol, para decorar paredes.</summary>
        public static Texture2D CreateArt(int seed, int w = 128, int h = 96)
        {
            var tex = NewTex(w, h, false, false);
            var px = new Color32[w * h];
            var rnd = new System.Random(seed);
            Color sky = Color.HSVToRGB((float)rnd.NextDouble() * 0.12f + 0.05f, 0.25f, 0.97f);
            Color sun = Color.HSVToRGB((float)rnd.NextDouble() * 0.08f, 0.55f, 1f);
            Color[] hills =
            {
                Color.HSVToRGB(0.08f + (float)rnd.NextDouble() * 0.08f, 0.45f, 0.78f),
                Color.HSVToRGB(0.30f + (float)rnd.NextDouble() * 0.1f, 0.35f, 0.62f),
                Color.HSVToRGB(0.55f + (float)rnd.NextDouble() * 0.1f, 0.35f, 0.42f),
            };
            float sunX = 0.3f + (float)rnd.NextDouble() * 0.4f;
            float[] phase = { (float)rnd.NextDouble() * 6f, (float)rnd.NextDouble() * 6f, (float)rnd.NextDouble() * 6f };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)w, fy = y / (float)h;
                    Color c = Color.Lerp(sky, Color.white, fy * 0.4f);
                    float dx = (fx - sunX) * w, dy = (fy - 0.62f) * h;
                    if (dx * dx + dy * dy < 14f * 14f) c = sun;
                    for (int i = 0; i < 3; i++)
                    {
                        float line = 0.50f - i * 0.14f + Mathf.Sin(fx * (3f + i) + phase[i]) * 0.06f;
                        if (fy < line) c = hills[i];
                    }
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        /// <summary>Marco oscuro hacia los bordes (alfa): viñeta para el "círculo de luz" de la lámpara.</summary>
        public static Texture2D CreateVignette(Color edge, float clearRadius = 0.45f, float fullRadius = 1.05f, int size = 256)
        {
            var tex = NewTex(size, size, false, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f, ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx * 0.8f + ny * ny);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(clearRadius, fullRadius, d));
                    px[y * size + x] = new Color(edge.r, edge.g, edge.b, a * edge.a);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        /// <summary>Fondo difuminado: degradado cálido con luces desenfocadas (bokeh).</summary>
        public static Texture2D CreateBokehBackdrop(int seed = 4, int w = 256, int h = 144)
        {
            var tex = NewTex(w, h, false, false);
            var buf = new Color[w * h];
            Color center = new Color(0.34f, 0.26f, 0.20f), edge = new Color(0.10f, 0.075f, 0.06f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f, ny = (y + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 0.55f + ny * ny * 0.9f));
                    buf[y * w + x] = Color.Lerp(center, edge, Mathf.SmoothStep(0f, 1f, d));
                }

            var rnd = new System.Random(seed);
            Color[] palette =
            {
                new Color(1f, 0.72f, 0.35f), new Color(1f, 0.55f, 0.25f),
                new Color(0.95f, 0.85f, 0.60f), new Color(0.85f, 0.60f, 0.45f),
            };
            for (int i = 0; i < 26; i++)
            {
                float cx = (float)rnd.NextDouble() * w, cy = (float)rnd.NextDouble() * h;
                float r = 5f + (float)rnd.NextDouble() * 15f;
                float strength = 0.10f + (float)rnd.NextDouble() * 0.20f;
                Color col = palette[rnd.Next(palette.Length)];
                int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(w - 1, (int)(cx + r));
                int y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(h - 1, (int)(cy + r));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                        if (d >= 1f) continue;
                        float a = (1f - Smooth(0.55f, 1f, d)) * strength;
                        Color b = buf[y * w + x];
                        buf[y * w + x] = new Color(b.r + col.r * a, b.g + col.g * a, b.b + col.b * a, 1f);
                    }
            }
            tex.SetPixels(buf);
            tex.Apply(false);
            return tex;
        }

        /// <summary>Anillo con relleno suave (indicador de "se puede agarrar"). Se tiñe con el color del material.</summary>
        public static Texture2D CreateRing(int size = 128, float inner = 0.80f, float outer = 0.95f)
        {
            var tex = NewTex(size, size, false, true);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half)) / half;
                    float edgeSoft = 1f - Smooth(outer - 0.03f, outer, d);          // corte exterior
                    float band = Smooth(inner - 0.03f, inner, d) * edgeSoft;         // aro
                    float fill = (1f - Smooth(0f, inner, d)) * 0.18f + 0.12f * edgeSoft * (d < inner ? 1f : 0f);
                    float a = Mathf.Clamp01(Mathf.Max(band, fill));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }
    }

    /// <summary>
    /// Quad pegado a la cámara (a una distancia fija) que siempre cubre la pantalla.
    /// Sirve para fondos difuminados y viñetas. Funciona con cámaras ortográficas y de perspectiva.
    /// </summary>
    public class CameraBackdrop : MonoBehaviour
    {
        Camera cam;
        float distance;

        public static CameraBackdrop Create(Camera camera, Material mat, float distance, string name = "Backdrop")
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Scenery.Kill(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            q.transform.SetParent(camera.transform, false);
            var b = q.AddComponent<CameraBackdrop>();
            b.cam = camera;
            b.distance = distance;
            b.Fit();
            return b;
        }

        void LateUpdate() { Fit(); }

        public void Fit()
        {
            if (cam == null) return;
            float h = cam.orthographic ? cam.orthographicSize * 2f
                                       : 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float w = h * cam.aspect;
            transform.localPosition = new Vector3(0f, 0f, distance);
            transform.localRotation = Quaternion.identity;
            transform.localScale = new Vector3(w * 1.02f, h * 1.02f, 1f);
        }
    }
}
