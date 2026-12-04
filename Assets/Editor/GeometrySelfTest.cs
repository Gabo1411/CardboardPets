using System.Collections.Generic;
using System.Text;
using CardboardPets.Core;
using UnityEditor;
using UnityEngine;

namespace CardboardPets.EditorTools
{
    /// <summary>Pruebas rápidas de la geometría (limpieza, triangulación, extrusión). Menú o -executeMethod.</summary>
    public static class GeometrySelfTest
    {
        [MenuItem("CardboardPets/Run Geometry Self Test")]
        public static void Run()
        {
            var sb = new StringBuilder("[SelfTest]\n");
            int fails = 0;

            void Check(string name, bool ok, string detail = "")
            {
                if (!ok) fails++;
                sb.AppendLine($"  {(ok ? "OK  " : "FAIL")} {name} {detail}");
            }

            // 1) Formas de prueba: limpieza + triangulación + área + malla
            var shapes = new Dictionary<string, List<Vector2>>
            {
                ["cuadrado"] = new List<Vector2> { new(0, 0), new(1, 0), new(1, 1), new(0, 1) },
                ["L"] = new List<Vector2> { new(0, 0), new(2, 0), new(2, .7f), new(.7f, .7f), new(.7f, 2), new(0, 2) },
                ["horario (invertido)"] = new List<Vector2> { new(0, 0), new(0, 1), new(1, 1), new(1, 0) },
                ["estrella"] = Star(),
                ["blob ruidoso"] = Noisy(200, 1234),
                ["blob ruidoso 2"] = Noisy(400, 99),
            };
            foreach (var kv in shapes)
            {
                bool ok = PolygonUtils.TryClean(kv.Value, 0.0005f, 1e-4f, out var poly, out string err);
                Check($"limpiar {kv.Key}", ok, err);
                if (!ok) continue;

                int[] tris = PolygonUtils.Triangulate(poly);
                float triArea = 0f;
                for (int i = 0; i < tris.Length; i += 3)
                    triArea += Mathf.Abs(PolygonUtils.Cross(poly[tris[i + 1]] - poly[tris[i]], poly[tris[i + 2]] - poly[tris[i]])) * 0.5f;
                float polyArea = Mathf.Abs(PolygonUtils.SignedArea(poly));
                Check($"triangular {kv.Key}",
                      tris.Length == (poly.Count - 2) * 3 && Mathf.Abs(triArea - polyArea) < polyArea * 1e-3f,
                      $"(n={poly.Count}, tris={tris.Length / 3}, área tris={triArea:0.0000} vs poly={polyArea:0.0000})");

                var mesh = CardboardMeshBuilder.Build(poly, 0.1f);
                bool meshOk = mesh.vertexCount == poly.Count * 6 &&
                              (mesh.GetIndexCount(0) + mesh.GetIndexCount(1) + mesh.GetIndexCount(2)) == (uint)(tris.Length * 2 + poly.Count * 6)
                              && mesh.GetIndexCount(0) == mesh.GetIndexCount(2);
                Check($"malla {kv.Key}", meshOk, $"(v={mesh.vertexCount})");
                Object.DestroyImmediate(mesh);
            }

            // 2) Autointersección: ocho (corbata) debe quedar simple
            var bow = new List<Vector2> { new(0, 0), new(2, 2), new(2, 0), new(0, 2) };
            Check("corbata detectada como no simple", !PolygonUtils.IsSimple(bow));
            bool bowOk = PolygonUtils.TryClean(bow, 0.0005f, 1e-4f, out var bowClean, out string bowErr);
            Check("corbata limpiada a polígono simple", bowOk && PolygonUtils.IsSimple(bowClean), bowErr);

            // 3) Sobrecorte: círculo recorrido 1.3 vueltas con ruido => no debe perder el cuerpo
            var over = new List<Vector2>();
            for (int i = 0; i <= 260; i++)
            {
                float a = i / 200f * Mathf.PI * 2f;
                float r = 2f + 0.03f * Mathf.Sin(i * 0.7f);
                over.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            bool overOk = PolygonUtils.TryClean(over, 0.03f, 0.3f, out var overClean, out string overErr);
            float overArea = overOk ? Mathf.Abs(PolygonUtils.SignedArea(overClean)) : 0f;
            Check("sobrecorte conserva el cuerpo", overOk && overArea > Mathf.PI * 4f * 0.85f,
                  $"(área={overArea:0.00} esperada≈{Mathf.PI * 4f:0.00}, {overErr})");

            // 4) Casos inválidos
            Check("rechaza 2 puntos", !PolygonUtils.TryClean(new List<Vector2> { new(0, 0), new(1, 1) }, 0.03f, 0.3f, out _, out _));
            Check("rechaza área mínima", !PolygonUtils.TryClean(new List<Vector2> { new(0, 0), new(.1f, 0), new(.1f, .1f) }, 0.001f, 0.3f, out _, out _));

            // 4b) Formas predeterminadas del taller, remuestreo y distancia al polígono
            for (int i = 1; i < SampleShapes.Names.Length; i++)
            {
                var raw = SampleShapes.Get(i);
                bool ok = PolygonUtils.TryClean(raw, 0.0005f, 1e-4f, out var clean, out string err);
                bool tri = ok && PolygonUtils.Triangulate(clean).Length == (clean.Count - 2) * 3;
                Check($"forma predeterminada '{SampleShapes.Names[i]}'", ok && tri, err);
                if (!ok) continue;
                var dense = PolygonUtils.Resample(clean, 0.06f * PolygonUtils.Bounds(clean).width / 2f);
                Check($"remuestreo '{SampleShapes.Names[i]}' conserva el área",
                      Mathf.Abs(Mathf.Abs(PolygonUtils.SignedArea(dense)) - Mathf.Abs(PolygonUtils.SignedArea(clean))) < 1e-3f);
            }
            {
                var sq = new List<Vector2> { new(0, 0), new(2, 0), new(2, 2), new(0, 2) };
                Check("distancia: dentro = 0", PolygonUtils.DistanceToPolygon(sq, new Vector2(1, 1)) == 0f);
                Check("distancia: fuera", Mathf.Abs(PolygonUtils.DistanceToPolygon(sq, new Vector2(3, 1)) - 1f) < 1e-4f);
                Check("distancia: esquina", Mathf.Abs(PolygonUtils.DistanceToPolygon(sq, new Vector2(3, 3)) - Mathf.Sqrt(2f)) < 1e-4f);
            }

            // 5) Motor de pintura
            {
                const int N = 128;
                var basePx = new Color32[N * N];
                for (int i = 0; i < basePx.Length; i++) basePx[i] = new Color32(194, 148, 94, 255);
                var cv = new CardboardPets.Painting.PaintCanvas(N, basePx);
                var red = new Color(0.9f, 0.1f, 0.1f);

                cv.BeginStroke();
                cv.Stamp(64, 64, 20, red, 1f, 1f, false);
                cv.EndStroke();
                Check("pintura: centro pintado", cv.PixelAt(64, 64).a == 255 && cv.PixelAt(64, 64).r > 200);
                Check("pintura: lejos intacto", cv.PixelAt(5, 5).a == 0 && cv.FinalAt(5, 5).r == 194);

                cv.BeginStroke();
                cv.Stamp(100, 100, 10, red, 0.5f, 1f, false);
                cv.Stamp(100, 100, 10, red, 0.5f, 1f, false);
                cv.Stamp(101, 100, 10, red, 0.5f, 1f, false);
                cv.EndStroke();
                int a = cv.PixelAt(100, 100).a;
                Check("pintura: opacidad no se acumula en un trazo", a >= 120 && a <= 135, $"(alfa={a})");

                cv.BeginStroke();
                cv.Stamp(64, 64, 8, Color.white, 1f, 1f, true);
                cv.EndStroke();
                Check("borrador quita pintura", cv.PixelAt(64, 64).a == 0 && cv.PixelAt(64 + 15, 64).a == 255);

                Check("deshacer", cv.Undo() && cv.PixelAt(64, 64).a == 255);
                Check("rehacer", cv.Redo() && cv.PixelAt(64, 64).a == 0);

                cv.FillAll(red, 1f, false);
                Check("rellenar todo", cv.PixelAt(0, 0).a == 255 && cv.PixelAt(N - 1, N - 1).a == 255);
                cv.FillAll(red, 1f, true);
                Check("borrar todo", cv.PixelAt(0, 0).a == 0);
                for (int i = 0; i < 20; i++) cv.FillAll(red, 1f, false);
                int undos = 0; while (cv.Undo()) undos++;
                Check("historial acotado", undos == CardboardPets.Painting.PaintCanvas.MaxHistory, $"(undos={undos})");
                Object.DestroyImmediate(cv.Texture);

                // Rueda de color: conversión HSV <-> RGB estable
                var wheel = new CardboardPets.Painting.ColorWheel();
                var teal = new Color(0.10f, 0.65f, 0.65f);
                wheel.SetColor(teal);
                var back = wheel.Color;
                Check("rueda de color: ida y vuelta", Mathf.Abs(back.r - teal.r) < 0.01f && Mathf.Abs(back.g - teal.g) < 0.01f && Mathf.Abs(back.b - teal.b) < 0.01f);
                wheel.Destroy();
            }

            sb.AppendLine(fails == 0 ? "RESULTADO: todo OK" : $"RESULTADO: {fails} FALLOS");
            Debug.Log(sb.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(fails == 0 ? 0 : 1);
        }

        static List<Vector2> Star()
        {
            var p = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 1f : 0.45f;
                p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return p;
        }

        static List<Vector2> Noisy(int count, int seed)
        {
            var rnd = new System.Random(seed);
            var p = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                float r = 1.5f + 0.5f * Mathf.Sin(a * 3f) + (float)(rnd.NextDouble() - 0.5) * 0.08f;
                p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return p;
        }
    }
}
