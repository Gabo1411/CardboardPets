using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>
    /// El escritorio del taller: madera oscura, tapete de corte verde cuadriculado, una lámpara de
    /// escritorio que ilumina desde arriba y algunos útiles. Se construye en un marco local (y = arriba
    /// del escritorio) para poder usarlo tanto en la vista cenital del recorte (P1) como en la
    /// orbitable de extrusión (P2).
    /// </summary>
    public static class WorkshopSet
    {
        public static readonly Color Dark = new Color(0.055f, 0.042f, 0.034f);

        /// <summary>
        /// Construye el escritorio bajo "root". Devuelve la luz de la lámpara.
        /// topDown = true: cámara ortográfica mirando el escritorio desde arriba (P1).
        /// </summary>
        public static Light Build(Transform root, bool topDown)
        {
            var wood = CardboardTextures.LitMaterial(Scenery.CreatePlanks(new Color(0.34f, 0.22f, 0.14f), 5, 9), 0.18f);
            Scenery.Plane("Desk", root, Vector3.zero, Vector3.right, Vector3.back, 120f, 120f, wood, 0.045f, false);

            // Tapete de corte
            Vector2 matSize = topDown ? new Vector2(19.5f, 11.8f) : new Vector2(13f, 9f);
            var matMat = CardboardTextures.LitMaterial(CreateCuttingMat(), 0.3f);
            matMat.mainTextureScale = matSize;
            Scenery.Box("CuttingMat", root, new Vector3(0f, 0.03f, 0f), new Vector3(matSize.x, 0.06f, matSize.y), matMat, false);

            if (topDown)
            {
                Pencils(root, new Vector3(6.4f, 0.1f, -4.9f), 20f);
                Eraser(root, new Vector3(8.0f, 0.12f, -3.6f), 15f);
                Scraps(root, new Vector3(-8.2f, 0.07f, -5.0f));
                Ruler(root, new Vector3(-1.5f, 0.1f, -5.3f), 0f);
                return Lamp(root, new Vector3(11.5f, 0f, 7.6f), new Vector3(9.6f, 5.2f, 6.8f),
                            new Vector3(6.6f, 7.6f, 4.8f), new Vector3(0f, 1f, 0f), 85f);
            }

            Mug(root, new Vector3(8.8f, 0f, 3.2f));
            Pencils(root, new Vector3(-7.6f, 0.02f, -2.0f), 70f);
            Eraser(root, new Vector3(-7.4f, 0.06f, 1.5f), 35f);
            Scraps(root, new Vector3(-8.4f, 0.01f, 4.6f));
            Ruler(root, new Vector3(0.5f, 0.07f, -5.6f), 4f);
            return Lamp(root, new Vector3(8.2f, 0f, -2.2f), new Vector3(7.0f, 5.6f, -2.8f),
                        new Vector3(3.8f, 8.8f, -3.4f), new Vector3(0f, 1.0f, 0f), 62f);
        }

        // ------------------------------------------------------------------ Lámpara

        static Light Lamp(Transform root, Vector3 basePos, Vector3 joint, Vector3 head, Vector3 aim, float spotAngle)
        {
            var metal = Scenery.Lit(new Color(0.72f, 0.56f, 0.30f), 0.55f);
            var enamel = Scenery.Lit(new Color(0.10f, 0.26f, 0.21f), 0.5f);

            var group = new GameObject("DeskLamp").transform;
            group.SetParent(root, false);

            // Base, brazos y articulación
            Scenery.Lathe("LampBase", group, basePos, new[]
            {
                new Vector2(0f, 0.32f), new Vector2(0.9f, 0.30f), new Vector2(1.25f, 0.18f), new Vector2(1.3f, 0f)
            }, enamel, 28);
            Vector3 b0 = basePos + new Vector3(0f, 0.3f, 0f);
            Scenery.Rod("LampArmLow", group, b0, joint, 0.12f, metal);
            Scenery.Sphere("LampJoint", group, joint, Vector3.one * 0.38f, metal);
            Scenery.Rod("LampArmHigh", group, joint, head + new Vector3(0f, 0.55f, 0f) * 0.4f, 0.1f, metal);

            // Cabeza: pantalla cónica abierta hacia abajo, orientada hacia el punto de mira.
            var headGo = new GameObject("LampHead").transform;
            headGo.SetParent(group, false);
            headGo.localPosition = head;
            Vector3 dir = (aim - head).normalized;
            headGo.localRotation = Quaternion.FromToRotation(Vector3.down, dir);

            Scenery.Lathe("LampShade", headGo, Vector3.zero, new[]
            {
                new Vector2(0.10f, 0.55f), new Vector2(0.45f, 0.42f), new Vector2(1.05f, -0.10f),
                new Vector2(1.55f, -0.70f), new Vector2(1.60f, -0.74f),
            }, enamel, 32, true);
            var bulb = Scenery.Sphere("Bulb", headGo, new Vector3(0f, -0.28f, 0f), Vector3.one * 0.62f,
                                      Scenery.Emissive(new Color(1f, 0.92f, 0.74f), 2.2f));
            bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Luz: foco cálido con sombras suaves
            var lg = new GameObject("DeskLampLight");
            lg.transform.SetParent(headGo, false);
            lg.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            lg.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, Vector3.down);
            var light = lg.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(1f, 0.86f, 0.64f);
            light.spotAngle = spotAngle;
            light.range = 45f;
            light.intensity = 3.2f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            return light;
        }

        // ------------------------------------------------------------------ Útiles

        static void Ruler(Transform root, Vector3 pos, float yawDeg)
        {
            var mat = CardboardTextures.LitMaterial(CreateRulerTexture(), 0.25f);
            var go = Scenery.Box("Ruler", root, pos, new Vector3(9f, 0.12f, 1.05f), mat);
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        static void Pencils(Transform root, Vector3 pos, float yawDeg)
        {
            Color[] cols =
            {
                new Color(0.88f, 0.62f, 0.15f), new Color(0.75f, 0.22f, 0.18f), new Color(0.20f, 0.45f, 0.65f)
            };
            var wood = Scenery.Lit(new Color(0.85f, 0.68f, 0.45f), 0.2f);
            var lead = Scenery.Lit(new Color(0.15f, 0.12f, 0.11f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Pencil" + i).transform;
                g.SetParent(root, false);
                g.localPosition = pos + new Vector3(0f, 0f, i * 0.42f);
                g.localRotation = Quaternion.Euler(0f, yawDeg + i * 7f, 0f);
                var body = Scenery.Rod("Body", g, new Vector3(-1.9f, 0f, 0f), new Vector3(1.4f, 0f, 0f), 0.13f, Scenery.Lit(cols[i], 0.3f));
                body.name = "Body";
                Scenery.Rod("Tip", g, new Vector3(1.4f, 0f, 0f), new Vector3(1.85f, 0f, 0f), 0.10f, wood);
                Scenery.Rod("Lead", g, new Vector3(1.85f, 0f, 0f), new Vector3(2.0f, 0f, 0f), 0.04f, lead);
            }
        }

        static void Eraser(Transform root, Vector3 pos, float yawDeg)
        {
            var go = Scenery.Box("Eraser", root, pos, new Vector3(1.3f, 0.45f, 0.65f), Scenery.Lit(new Color(0.93f, 0.62f, 0.66f), 0.15f));
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            Scenery.Box("EraserSleeve", go.transform, new Vector3(0.1f, 0f, 0f), new Vector3(0.35f, 1.04f, 1.04f),
                        Scenery.Lit(new Color(0.18f, 0.22f, 0.45f), 0.2f));
        }

        static void Scraps(Transform root, Vector3 pos)
        {
            var kraft = CardboardTextures.LitMaterial(CardboardTextures.CreateFace(256, 8));
            string[] names = { "Scrap0", "Scrap1", "Scrap2" };
            Vector3[] sizes = { new Vector3(2.3f, 0.1f, 1.6f), new Vector3(1.5f, 0.1f, 1.9f), new Vector3(1.2f, 0.1f, 1.0f) };
            Vector3[] offs = { Vector3.zero, new Vector3(0.5f, 0.1f, 0.3f), new Vector3(-0.3f, 0.2f, -0.2f) };
            float[] yaw = { 12f, -25f, 48f };
            for (int i = 0; i < 3; i++)
            {
                var go = Scenery.Box(names[i], root, pos + offs[i], sizes[i], kraft);
                go.transform.localRotation = Quaternion.Euler(0f, yaw[i], 0f);
            }
        }

        static void Mug(Transform root, Vector3 pos)
        {
            var ceramic = Scenery.Lit(new Color(0.93f, 0.88f, 0.78f), 0.6f);
            Scenery.Lathe("Mug", root, pos, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.72f, 0.12f), new Vector2(0.74f, 1.05f),
                new Vector2(0.66f, 1.08f), new Vector2(0.64f, 1.0f), new Vector2(0.6f, 0.2f), new Vector2(0f, 0.18f)
            }, ceramic, 28, true);
            // Café
            Scenery.Lathe("Coffee", root, pos + new Vector3(0f, 0.82f, 0f), new[]
            {
                new Vector2(0f, 0f), new Vector2(0.62f, 0f)
            }, Scenery.Lit(new Color(0.20f, 0.11f, 0.07f), 0.7f), 28);
            // Asa
            var handle = Scenery.Box("Handle", root, pos + new Vector3(0.88f, 0.55f, 0f), new Vector3(0.38f, 0.18f, 0.12f), ceramic);
            Scenery.Box("Handle2", handle.transform.parent, pos + new Vector3(1.0f, 0.45f, 0f), new Vector3(0.12f, 0.55f, 0.12f), ceramic);
        }

        // ------------------------------------------------------------------ Texturas

        static Texture2D CreateCuttingMat(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4
            };
            var px = new Color32[size * size];
            Color baseCol = new Color(0.10f, 0.27f, 0.21f);
            Color line = new Color(0.82f, 0.90f, 0.84f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 0.06f;
                    Color c = baseCol * (1f + n);
                    int dx = Mathf.Min(x, size - 1 - x), dy = Mathf.Min(y, size - 1 - y);
                    int d = Mathf.Min(dx, dy);
                    if (d < 1) c = Color.Lerp(c, line, 0.85f);
                    else if (x % (size / 4) == 0 || y % (size / 4) == 0) c = Color.Lerp(c, line, 0.16f); // subdivisiones
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D CreateRulerTexture()
        {
            int w = 512, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color wood = new Color(0.86f, 0.68f, 0.40f);
            Color ink = new Color(0.22f, 0.14f, 0.08f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = wood * (1f + (Mathf.PerlinNoise(x * 0.02f, y * 0.4f) - 0.5f) * 0.12f);
                    int tick = x % 16;
                    bool major = (x / 16) % 5 == 0;
                    float from = h * (major ? 0.45f : 0.68f);
                    if (tick < 2 && y > from) c = ink;
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }
    }
}
