using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>
    /// Cursor del juego: un pompón blanco y esponjoso en lugar de la flecha del sistema. Crece un poco al
    /// pasar sobre algo que se puede agarrar, se aplasta al agarrar y se inclina con el movimiento del mouse.
    /// Se dibuja en OnGUI (en píxeles reales de pantalla, ignorando la escala de la interfaz).
    /// </summary>
    public class GameCursor
    {
        const float BaseSize = 40f;

        readonly Texture2D pompom, shadow;
        float scale = 1f, squash = 1f, tilt;
        Vector2 lastMouse;
        bool hasLast;

        public GameCursor()
        {
            pompom = BuildPompom(128);
            shadow = CardboardTextures.CreateRadialSoft(64);
        }

        /// <summary>Oculta el cursor del sistema y vuelve a mostrarlo con Restore().</summary>
        public void Hide() { Cursor.visible = false; }
        public static void Restore() { Cursor.visible = true; }

        public void Destroy()
        {
            Restore();
            Scenery.Kill(pompom);
            Scenery.Kill(shadow);
        }

        /// <summary>Llamar al final de OnGUI. over = sobre algo agarrable; grabbing = sosteniendo algo.</summary>
        public void Draw(bool over, bool grabbing)
        {
            if (Event.current.type != EventType.Repaint) return;
            Hide();

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector2 m = Input.mousePosition;
            float vx = hasLast && dt > 0f ? (m.x - lastMouse.x) / dt : 0f;
            lastMouse = m; hasLast = true;

            float wantScale = grabbing ? 0.9f : over ? 1.25f : 1f;
            float wantSquash = grabbing ? 0.82f : 1f;
            float k = 1f - Mathf.Exp(-16f * dt);
            scale = Mathf.Lerp(scale, wantScale, k);
            squash = Mathf.Lerp(squash, wantSquash, k);
            tilt = Mathf.Lerp(tilt, Mathf.Clamp(-vx * 0.012f, -16f, 16f), 1f - Mathf.Exp(-10f * dt));

            float ui = Mathf.Max(1f, Screen.height / 720f);
            float size = BaseSize * ui * scale;
            Vector2 c = new Vector2(m.x, Screen.height - m.y);

            var prevMatrix = GUI.matrix;
            var prevColor = GUI.color;
            GUI.matrix = Matrix4x4.identity;

            // sombra suave
            GUI.color = new Color(0f, 0f, 0f, grabbing ? 0.18f : 0.28f);
            GUI.DrawTexture(new Rect(c.x - size * 0.5f + size * 0.10f, c.y - size * 0.45f + size * 0.16f, size, size * 0.9f), shadow);

            // pompón
            GUIUtility.RotateAroundPivot(tilt, c);
            GUI.color = Color.white;
            float w = size, h = size * squash;
            GUI.DrawTexture(new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h), pompom);

            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        // ------------------------------------------------------------------ Textura

        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Esfera de lana: borde irregular, sombreado de luz arriba-izquierda y hebras sutiles.</summary>
        static Texture2D BuildPompom(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Pompom"
            };
            var px = new Color32[size * size];
            Vector3 light = new Vector3(-0.5f, 0.6f, 0.62f).normalized;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f, ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    // contorno esponjoso: ondas suaves + pelusa fina
                    float edge = 0.88f
                               + 0.03f * Mathf.Sin(ang * 7f + 1.3f)
                               + 0.012f * Mathf.Sin(ang * 31f + 0.4f)
                               + (Mathf.PerlinNoise(Mathf.Cos(ang) * 9f + 5f, Mathf.Sin(ang) * 9f + 5f) - 0.5f) * 0.07f;
                    float a = 1f - Smooth(edge - 0.045f, edge, r);
                    if (a <= 0f) { px[y * size + x] = new Color(1f, 1f, 1f, 0f); continue; }

                    float z = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Min(1f, r / edge) * Mathf.Min(1f, r / edge)));
                    Vector3 n = new Vector3(nx / edge, ny / edge, z).normalized;
                    float d = Mathf.Clamp01(Vector3.Dot(n, light));
                    float b = Mathf.Lerp(0.62f, 1.0f, d);

                    float fur = (Mathf.PerlinNoise(x * 0.33f, y * 0.33f) - 0.5f) * 0.10f
                              + (Mathf.PerlinNoise(ang * 28f, r * 7f) - 0.5f) * 0.08f;
                    b = Mathf.Clamp01(b * (1f + fur));
                    px[y * size + x] = new Color(b, b * 0.985f, b * 0.95f, a);
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }
    }
}
