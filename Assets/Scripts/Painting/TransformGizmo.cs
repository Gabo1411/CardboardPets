using System.Collections.Generic;
using CardboardPets.Core;
using UnityEngine;

namespace CardboardPets.Painting
{
    /// <summary>
    /// Gizmos de transformación al estilo de Unity: Mover (flechas + cuadro central en el plano de la
    /// pantalla), Rotar (anillos por eje) y Escalar (ejes con cubos + cubo central uniforme).
    /// Mover usa ejes globales; Rotar y Escalar usan los ejes locales del objeto. Se dibujan siempre encima
    /// y con tamaño constante en pantalla. La selección de manijas se hace en píxeles de pantalla.
    /// </summary>
    public class TransformGizmo
    {
        public enum Tool { Move, Rotate, Scale }

        public Tool tool = Tool.Move;
        public Transform target;
        public bool Dragging => active >= 0;
        public bool Hovering => hover >= 0;

        const float PickPixels = 13f;
        const int Center = 3;
        static readonly Color[] AxisColors =
        {
            new Color(0.95f, 0.25f, 0.22f), new Color(0.35f, 0.82f, 0.28f), new Color(0.28f, 0.52f, 0.98f), new Color(0.92f, 0.92f, 0.92f)
        };
        static readonly Color Highlight = new Color(1f, 0.88f, 0.25f);

        readonly Transform root;
        readonly Transform[] moveH = new Transform[4], rotH = new Transform[3], scaleH = new Transform[4];
        readonly Material[][] mats = new Material[3][];     // por herramienta: material de cada manija
        Camera cam;
        float size = 1f;

        int hover = -1, active = -1;

        // estado del arrastre
        Vector3 startPos, startAxis, hit0;
        Quaternion startRot;
        Vector3 startScale;
        float t0, dist0;
        Vector2 originScreen0;

        public TransformGizmo(Transform parent)
        {
            root = new GameObject("TransformGizmo").transform;
            root.SetParent(parent, false);
            var shader = Resources.Load<Shader>("Shaders/CardboardGizmo");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            mats[0] = NewMats(shader, 4);
            mats[1] = NewMats(shader, 3);
            mats[2] = NewMats(shader, 4);
            BuildMove();
            BuildRotate();
            BuildScale();
            root.gameObject.SetActive(false);
        }

        static Material[] NewMats(Shader sh, int n)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) m[i] = new Material(sh) { color = AxisColors[i] };
            return m;
        }

        public void Dispose() { if (root != null) Scenery.Kill(root.gameObject); }

        public void Hide() { if (root.gameObject.activeSelf) root.gameObject.SetActive(false); hover = active = -1; }

        // ------------------------------------------------------------------ Modelos (a lo largo de +Y local; longitud 1)

        static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        void BuildMove()
        {
            for (int i = 0; i < 3; i++)
            {
                var h = Group(root, "Move" + i); moveH[i] = h;
                Scenery.Rod("Shaft", h, Vector3.zero, new Vector3(0f, 0.8f, 0f), 0.022f, mats[0][i]);
                Scenery.Lathe("Head", h, new Vector3(0f, 0.8f, 0f),
                              new[] { new Vector2(0.075f, 0f), new Vector2(0f, 0.22f) }, mats[0][i], 14);
                Scenery.Lathe("HeadBase", h, new Vector3(0f, 0.8f, 0f),
                              new[] { new Vector2(0f, 0f), new Vector2(0.075f, 0f) }, mats[0][i], 14);
            }
            moveH[Center] = Group(root, "MoveCenter");
            Scenery.Box("Square", moveH[Center], Vector3.zero, Vector3.one * 0.14f, mats[0][Center]);
        }

        void BuildRotate()
        {
            for (int i = 0; i < 3; i++)
            {
                var h = Group(root, "Rot" + i); rotH[i] = h;
                var go = new GameObject("Ring");
                go.transform.SetParent(h, false);
                go.AddComponent<MeshFilter>().sharedMesh = Torus(0.85f, 0.016f, 64, 6);
                go.AddComponent<MeshRenderer>().sharedMaterial = mats[1][i];
            }
        }

        void BuildScale()
        {
            for (int i = 0; i < 3; i++)
            {
                var h = Group(root, "Scale" + i); scaleH[i] = h;
                Scenery.Rod("Stem", h, Vector3.zero, new Vector3(0f, 0.88f, 0f), 0.022f, mats[2][i]);
                Scenery.Box("Cube", h, new Vector3(0f, 0.92f, 0f), Vector3.one * 0.13f, mats[2][i]);
            }
            scaleH[Center] = Group(root, "ScaleCenter");
            Scenery.Box("Cube", scaleH[Center], Vector3.zero, Vector3.one * 0.16f, mats[2][Center]);
        }

        static Mesh Torus(float R, float r, int segs, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j < sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    v.Add(c + outDir * (Mathf.Cos(b) * r) + Vector3.up * (Mathf.Sin(b) * r));
                }
            }
            for (int i = 0; i < segs; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = i * sides + j, a1 = i * sides + (j + 1) % sides;
                    int b0 = (i + 1) * sides + j, b1 = (i + 1) * sides + (j + 1) % sides;
                    t.Add(a0); t.Add(b0); t.Add(a1);
                    t.Add(a1); t.Add(b0); t.Add(b1);
                }
            var m = new Mesh { name = "GizmoTorus" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ Matemática (estática y comprobable)

        /// <summary>Parámetro t del punto de la recta (o + a·t) más cercano al rayo; NaN si son casi paralelos.</summary>
        public static float RayAxisParam(Ray ray, Vector3 o, Vector3 a)
        {
            a.Normalize();
            Vector3 d = ray.direction.normalized, w0 = o - ray.origin;
            float b = Vector3.Dot(a, d), dd = Vector3.Dot(a, w0), e = Vector3.Dot(d, w0);
            float den = 1f - b * b;
            if (den < 1e-4f) return float.NaN;
            return (b * e - dd) / den;
        }

        public static bool RayPlane(Ray ray, Vector3 point, Vector3 normal, out Vector3 hit)
        {
            var plane = new Plane(normal.normalized, point);
            if (plane.Raycast(ray, out float enter)) { hit = ray.GetPoint(enter); return true; }
            hit = default;
            return false;
        }

        /// <summary>Distancia en 2D de un punto a un segmento.</summary>
        public static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return Vector2.Distance(p, a + ab * t);
        }

        // ------------------------------------------------------------------ Bucle

        Vector3 AxisDir(int i, bool local)
        {
            Vector3 w = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
            return local ? target.rotation * w : w;
        }

        bool ToScreen(Vector3 world, out Vector2 s)
        {
            Vector3 p = cam.WorldToScreenPoint(world);
            s = new Vector2(p.x, p.y);
            return p.z > 0.01f;
        }

        /// <summary>
        /// Actualiza y dibuja el gizmo. mouse en píxeles de pantalla (origen abajo-izquierda).
        /// Devuelve true si el gizmo usa el ratón (sobre una manija o arrastrando).
        /// </summary>
        public bool Tick(Camera camera, Vector2 mouse, bool down, bool held, bool up, bool enabled)
        {
            cam = camera;
            if (target == null || !enabled) { Hide(); return false; }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);

            Vector3 o = target.position;
            size = Mathf.Max(0.05f, Vector3.Distance(cam.transform.position, o) * 0.21f);
            root.position = o;
            root.localScale = Vector3.one * size;

            bool local = tool != Tool.Move;
            var group = tool == Tool.Move ? moveH : tool == Tool.Rotate ? rotH : scaleH;
            moveHVisible(moveH, tool == Tool.Move);
            moveHVisible(rotH, tool == Tool.Rotate);
            moveHVisible(scaleH, tool == Tool.Scale);

            for (int i = 0; i < 3; i++)
                group[i].rotation = Quaternion.FromToRotation(Vector3.up, AxisDir(i, local));
            if (group.Length > Center) group[Center].rotation = cam.transform.rotation;

            if (active < 0)
            {
                hover = Pick(mouse, o, local);
                if (down && hover >= 0) BeginDrag(hover, mouse, o);
            }
            else if (held) Drag(mouse, o);
            if (active >= 0 && (up || !held)) active = -1;

            Recolor(Dragging ? active : hover);
            return Dragging || hover >= 0;
        }

        static void moveHVisible(Transform[] g, bool on)
        {
            foreach (var t in g) if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }

        void Recolor(int hot)
        {
            var m = mats[(int)tool];
            for (int i = 0; i < m.Length; i++) m[i].color = i == hot ? Highlight : AxisColors[i];
        }

        // ------------------------------------------------------------------ Selección en pantalla

        int Pick(Vector2 mouse, Vector3 o, bool local)
        {
            int best = -1;
            float bestD = PickPixels;
            bool hasCenter = tool != Tool.Rotate;

            if (hasCenter && ToScreen(o, out Vector2 c))
            {
                float d = Vector2.Distance(mouse, c);
                if (d < PickPixels * 1.1f) return Center;
            }

            for (int i = 0; i < 3; i++)
            {
                Vector3 a = AxisDir(i, local);
                float d = float.MaxValue;
                if (tool == Tool.Rotate)
                {
                    Vector3 u = Vector3.Cross(a, Mathf.Abs(a.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    Vector3 v = Vector3.Cross(a, u);
                    Vector2 prev = default; bool hasPrev = false;
                    for (int k = 0; k <= 48; k++)
                    {
                        float ang = k / 48f * Mathf.PI * 2f;
                        Vector3 w = o + (u * Mathf.Cos(ang) + v * Mathf.Sin(ang)) * (0.85f * size);
                        if (!ToScreen(w, out Vector2 s)) { hasPrev = false; continue; }
                        if (hasPrev) d = Mathf.Min(d, DistToSegment(mouse, prev, s));
                        prev = s; hasPrev = true;
                    }
                }
                else
                {
                    float len = tool == Tool.Move ? 1.0f : 0.95f;
                    if (ToScreen(o, out Vector2 s0) && ToScreen(o + a * (len * size), out Vector2 s1))
                        d = DistToSegment(mouse, s0, s1);
                }
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ Arrastre

        void BeginDrag(int handle, Vector2 mouse, Vector3 o)
        {
            active = handle;
            startPos = target.position;
            startRot = target.rotation;
            startScale = target.localScale;
            Ray ray = cam.ScreenPointToRay(mouse);

            if (tool == Tool.Move)
            {
                if (handle == Center) { RayPlane(ray, startPos, -cam.transform.forward, out hit0); }
                else { startAxis = AxisDir(handle, false); t0 = RayAxisParam(ray, startPos, startAxis); }
            }
            else if (tool == Tool.Rotate)
            {
                startAxis = AxisDir(handle, true);
                if (!RayPlane(ray, startPos, startAxis, out hit0)) active = -1;
            }
            else
            {
                if (handle == Center)
                {
                    ToScreen(o, out originScreen0);
                    dist0 = Mathf.Max(8f, Vector2.Distance(mouse, originScreen0));
                }
                else { startAxis = AxisDir(handle, true); t0 = RayAxisParam(ray, startPos, startAxis); }
            }
        }

        void Drag(Vector2 mouse, Vector3 o)
        {
            Ray ray = cam.ScreenPointToRay(mouse);

            if (tool == Tool.Move)
            {
                if (active == Center)
                {
                    if (RayPlane(ray, startPos, -cam.transform.forward, out Vector3 hit)) target.position = startPos + (hit - hit0);
                }
                else
                {
                    float t = RayAxisParam(ray, startPos, startAxis);
                    if (!float.IsNaN(t) && !float.IsNaN(t0)) target.position = startPos + startAxis * (t - t0);
                }
            }
            else if (tool == Tool.Rotate)
            {
                if (RayPlane(ray, startPos, startAxis, out Vector3 hit))
                {
                    float ang = Vector3.SignedAngle(hit0 - startPos, hit - startPos, startAxis);
                    target.rotation = Quaternion.AngleAxis(ang, startAxis) * startRot;
                }
            }
            else
            {
                if (active == Center)
                {
                    float f = Mathf.Clamp(Vector2.Distance(mouse, originScreen0) / dist0, 0.1f, 10f);
                    target.localScale = startScale * f;
                }
                else
                {
                    float t = RayAxisParam(ray, startPos, startAxis);
                    if (float.IsNaN(t) || float.IsNaN(t0) || Mathf.Abs(t0) < 0.03f * size) return;
                    float f = Mathf.Clamp(t / t0, 0.1f, 10f);
                    Vector3 s = startScale;
                    s[active] = startScale[active] * f;
                    target.localScale = s;
                }
            }
        }
    }
}
