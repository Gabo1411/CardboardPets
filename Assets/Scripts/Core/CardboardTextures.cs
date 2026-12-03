using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>Texturas procedurales de cartón (cara lisa y canto corrugado) y materiales base.</summary>
    public static class CardboardTextures
    {
        static readonly Color Kraft = new Color(0.76f, 0.58f, 0.37f);

        public static Texture2D CreateFace(int size = 512, int seed = 7)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "CardboardFace", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];
            float off = seed * 31.7f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fx = x / (float)size, fy = y / (float)size;
                    float big = Mathf.PerlinNoise(off + fx * 6f, off + fy * 6f) - 0.5f;
                    float fine = Mathf.PerlinNoise(off + fx * 60f, off + fy * 60f) - 0.5f;
                    float fibers = Mathf.PerlinNoise(off + fx * 200f, off + fy * 8f) - 0.5f; // fibras horizontales
                    float ridges = Mathf.Sin(fx * Mathf.PI * 2f * 40f) * 0.015f;           // ondulación suave
                    float v = 1f + big * 0.18f + fine * 0.12f + fibers * 0.14f + ridges;
                    Color c = Kraft * v;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>
        /// Canto corrugado: u recorre el perímetro, v recorre el grosor.
        /// Dos "liners" (capas lisas) arriba y abajo y una onda (flauta) en medio.
        /// </summary>
        public static Texture2D CreateEdge(int width = 128, int height = 64, int flutes = 4)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "CardboardEdge", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear
            };
            Color liner = Kraft * 0.95f;
            Color flute = Kraft * 0.62f;
            Color gap = Kraft * 0.28f;
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float n = (Mathf.PerlinNoise(u * 40f, v * 6f) - 0.5f) * 0.12f;
                    Color c;
                    if (v < 0.16f || v > 0.84f)
                    {
                        c = liner * (1f + n);
                    }
                    else
                    {
                        float centre = 0.5f + 0.2f * Mathf.Sin(u * Mathf.PI * 2f * flutes);
                        float d = Mathf.Abs(v - centre);
                        float k = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.05f, 0.11f, d));
                        c = Color.Lerp(gap, flute, k) * (1f + n);
                    }
                    c.a = 1f;
                    px[y * width + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        public static Material LitMaterial(Texture tex, float smoothness = 0.04f)
        {
            var m = new Material(Shader.Find("Standard")) { mainTexture = tex };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static Material UnlitMaterial(Color color)
        {
            return new Material(Shader.Find("Sprites/Default")) { color = color };
        }
    }
}
