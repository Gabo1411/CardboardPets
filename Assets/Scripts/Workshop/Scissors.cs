using System.Collections.Generic;
using CardboardPets.Core;
using UnityEngine;

namespace CardboardPets.Workshop
{
    /// <summary>
    /// Unas tijeras de dos hojas dibujadas por código: hojas plateadas con filo brillante, mangos
    /// anaranjados con aro, tornillo dorado y sombra. Se abren y se cierran ("tijeretean") con la
    /// apertura que se les indique. Vista ortográfica: el plano XY, con las puntas hacia +X local.
    /// </summary>
    public class Scissors
    {
        const float Length = 2.15f;          // del pivote a la punta (local)
        const float CutPoint = 1.75f;        // dónde "muerden" las hojas, medido desde el pivote
        const float Scale = 0.85f;

        readonly Transform root, shadowRoot;
        readonly Transform halfA, halfB, shadowA, shadowB, screw;

        public Scissors(Transform parent, float z)
        {
            var mesh = BuildHalf();
            var tint = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            var dark = new Material(Shader.Find("Sprites/Default")) { color = new Color(0f, 0f, 0f, 0.30f) };

            root = new GameObject("Scissors").transform;
            root.SetParent(parent, false);
            shadowRoot = new GameObject("ScissorsShadow").transform;
            shadowRoot.SetParent(parent, false);

            halfA = Half("HalfA", root, mesh, tint, z);
            halfB = Half("HalfB", root, mesh, tint, z - 0.01f);
            halfB.localScale = new Vector3(1f, -1f, 1f);                  // la otra hoja es el espejo

            shadowA = Half("ShadowA", shadowRoot, mesh, dark, z + 0.05f);
            shadowB = Half("ShadowB", shadowRoot, mesh, dark, z + 0.05f);
            shadowB.localScale = new Vector3(1f, -1f, 1f);

            screw = Disc("Screw", root, 0.15f, new Color(0.86f, 0.68f, 0.28f), new Color(0.45f, 0.32f, 0.10f), z - 0.03f);
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
            shadowRoot.gameObject.SetActive(visible);
        }

        /// <summary>
        /// cutPoint = donde muerden las hojas (la posición de la punta de corte); dir = hacia dónde
        /// miran las puntas; openDegrees = semiapertura de cada hoja.
        /// </summary>
        public void Place(Vector2 cutPoint, Vector2 dir, float openDegrees)
        {
            dir = dir.sqrMagnitude < 1e-6f ? Vector2.right : dir.normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 pivot = cutPoint - dir * (CutPoint * Scale);

            Pose(root, pivot, angle, 0f);
            Pose(shadowRoot, pivot + new Vector2(0.16f, -0.16f), angle, 0f);
            halfA.localRotation = shadowA.localRotation = Quaternion.Euler(0f, 0f, openDegrees);
            halfB.localRotation = shadowB.localRotation = Quaternion.Euler(0f, 0f, -openDegrees);
        }

        static void Pose(Transform t, Vector2 pos, float angle, float z)
        {
            t.position = new Vector3(pos.x, pos.y, z);
            t.rotation = Quaternion.Euler(0f, 0f, angle);
            t.localScale = Vector3.one * Scale;
        }

        static Transform Half(string name, Transform parent, Mesh mesh, Material mat, float z)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        static Transform Disc(string name, Transform parent, float radius, Color fill, Color rim, float z)
        {
            var b = new Builder();
            b.Annulus(Vector2.zero, 0f, radius * 1.25f, rim, 20);
            b.Annulus(Vector2.zero, 0f, radius, fill, 20);
            var mesh = b.ToMesh(name);
            return Half(name, parent, mesh, new Material(Shader.Find("Sprites/Default")), z);
        }

        // ------------------------------------------------------------------ Geometría de una hoja

        static Mesh BuildHalf()
        {
            var b = new Builder();

            Color steelLight = new Color(0.93f, 0.95f, 0.98f), steelDark = new Color(0.52f, 0.56f, 0.64f);
            Color outline = new Color(0.24f, 0.26f, 0.32f);

            // Contorno oscuro (un poco más grande) para dar volumen.
            b.Poly(new[]
            {
                new Vector2(-0.45f, -0.03f), new Vector2(Length + 0.07f, -0.03f), new Vector2(1.3f, 0.145f),
                new Vector2(0.2f, 0.245f), new Vector2(-0.45f, 0.245f)
            }, outline);

            // Hoja: filo (y=0) claro, lomo oscuro.
            b.Poly(new[]
            {
                new Vector2(-0.4f, 0f), new Vector2(Length, 0f), new Vector2(1.3f, 0.12f),
                new Vector2(0.2f, 0.21f), new Vector2(-0.4f, 0.21f)
            }, new[] { steelLight, steelLight, steelDark, steelDark, steelDark });

            // Destello sobre el filo.
            b.Poly(new[]
            {
                new Vector2(-0.35f, 0f), new Vector2(Length - 0.05f, 0f), new Vector2(Length - 0.4f, 0.035f),
                new Vector2(-0.35f, 0.05f)
            }, Color.white);

            // Cuello hacia el mango.
            b.Poly(new[]
            {
                new Vector2(-1.25f, -0.02f), new Vector2(-0.4f, -0.02f), new Vector2(-0.4f, 0.23f), new Vector2(-1.25f, 0.23f)
            }, new Color(0.62f, 0.66f, 0.73f));

            // Mango: aro naranja con borde oscuro.
            Vector2 c = new Vector2(-1.75f, 0.14f);
            b.Annulus(c, 0.25f, 0.58f, new Color(0.45f, 0.16f, 0.08f), 28);
            b.Annulus(c, 0.31f, 0.52f, new Color(0.96f, 0.46f, 0.18f), 28);
            b.Annulus(c + new Vector2(-0.06f, 0.06f), 0.33f, 0.37f, new Color(1f, 0.74f, 0.45f), 12, 0.15f, 0.40f);   // brillo

            return b.ToMesh("ScissorHalf");
        }

        /// <summary>Constructor mínimo de mallas 2D con colores por vértice. El orden de dibujo es el orden de alta.</summary>
        class Builder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Color> col = new List<Color>();
            readonly List<int> tri = new List<int>();
            float z;

            public void Poly(Vector2[] pts, Color color)
            {
                var cols = new Color[pts.Length];
                for (int i = 0; i < cols.Length; i++) cols[i] = color;
                Poly(pts, cols);
            }

            public void Poly(Vector2[] pts, Color[] colors)
            {
                int start = v.Count;
                for (int i = 0; i < pts.Length; i++) { v.Add(new Vector3(pts[i].x, pts[i].y, z)); col.Add(colors[i]); }
                for (int i = 1; i < pts.Length - 1; i++) { tri.Add(start); tri.Add(start + i); tri.Add(start + i + 1); }
                z -= 0.0005f;
            }

            /// <summary>Anillo (o disco si rIn = 0). t0/t1 limitan el arco (fracción de vuelta).</summary>
            public void Annulus(Vector2 c, float rIn, float rOut, Color color, int segs, float t0 = 0f, float t1 = 1f)
            {
                int start = v.Count;
                int n = Mathf.Max(2, Mathf.RoundToInt(segs * (t1 - t0)));
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(t0, t1, i / (float)n) * Mathf.PI * 2f;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    v.Add(new Vector3(c.x + d.x * rIn, c.y + d.y * rIn, z)); col.Add(color);
                    v.Add(new Vector3(c.x + d.x * rOut, c.y + d.y * rOut, z)); col.Add(color);
                }
                for (int i = 0; i < n; i++)
                {
                    int a0 = start + i * 2;
                    tri.Add(a0); tri.Add(a0 + 1); tri.Add(a0 + 3);
                    tri.Add(a0); tri.Add(a0 + 3); tri.Add(a0 + 2);
                }
                z -= 0.0005f;
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v);
                m.SetColors(col);
                m.SetTriangles(tri, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
