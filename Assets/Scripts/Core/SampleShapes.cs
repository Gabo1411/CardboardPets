using System.Collections.Generic;
using UnityEngine;

namespace CardboardPets.Core
{
    /// <summary>Siluetas de prueba compartidas por los visores. El índice 0 está reservado al recorte del taller.</summary>
    public static class SampleShapes
    {
        public static readonly string[] Names =
            { "Del taller", "Estrella", "Gota", "Gato", "Letra L", "Círculo", "Irregular",
              "Cuadrado", "Corazón", "Triángulo" };

        public static List<Vector2> Get(int index)
        {
            var p = new List<Vector2>();
            switch (index)
            {
                case 1: // Estrella
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                        float r = (i % 2 == 0) ? 1f : 0.45f;
                        p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                    }
                    break;
                case 2: // Gota / blob suave
                    for (int i = 0; i < 80; i++)
                    {
                        float a = i / 80f * Mathf.PI * 2f;
                        float r = 1f + 0.25f * Mathf.Sin(3f * a) + 0.12f * Mathf.Sin(5f * a + 1f);
                        p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                    }
                    break;
                case 3: // Gato (orejas = zonas cóncavas)
                    p.AddRange(new[]
                    {
                        new Vector2(-0.8f, 0f), new Vector2(0.8f, 0f), new Vector2(1.0f, 0.6f),
                        new Vector2(0.9f, 1.2f), new Vector2(1.0f, 1.9f), new Vector2(0.6f, 1.6f),
                        new Vector2(-0.6f, 1.6f), new Vector2(-1.0f, 1.9f), new Vector2(-0.9f, 1.2f),
                        new Vector2(-1.0f, 0.6f)
                    });
                    break;
                case 4: // L (esquinas vivas)
                    p.AddRange(new[]
                    {
                        new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 0.7f),
                        new Vector2(0.7f, 0.7f), new Vector2(0.7f, 2), new Vector2(0, 2)
                    });
                    break;
                case 5: // Círculo
                    for (int i = 0; i < 48; i++)
                    {
                        float a = i / 48f * Mathf.PI * 2f;
                        p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                    }
                    break;
                case 7: // Cuadrado
                    p.AddRange(new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) });
                    break;
                case 8: // Corazón
                    for (int i = 0; i < 100; i++)
                    {
                        float t = i / 100f * Mathf.PI * 2f;
                        float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                        float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                        p.Add(new Vector2(x, y) / 16f);
                    }
                    break;
                case 9: // Triángulo
                    p.AddRange(new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, 1.7f) });
                    break;
                default: // Irregular (muchos puntos, ruido)
                    for (int i = 0; i < 140; i++)
                    {
                        float a = i / 140f * Mathf.PI * 2f;
                        float n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.6f + 5f, Mathf.Sin(a) * 1.6f + 5f);
                        float r = 0.55f + n * 0.9f;
                        p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                    }
                    break;
            }
            return p;
        }
    }
}
