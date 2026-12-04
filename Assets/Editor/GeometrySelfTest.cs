using System.Collections.Generic;
using System.Text;
using CardboardPets.Core;
using CardboardPets.Painting;
using CardboardPets.Table;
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

            // 6) Animación de salto
            {
                bool continuous = true, inRange = true;
                float prev = HopAnimation.Squash(0f);
                for (int i = 1; i <= 1000; i++)
                {
                    float p = i / 1000f;
                    float sq = HopAnimation.Squash(p);
                    if (Mathf.Abs(sq - prev) > 0.02f) continuous = false;
                    if (sq < 0.78f || sq > 1.15f) inRange = false;
                    prev = sq;
                }
                Check("salto: squash continuo", continuous);
                Check("salto: squash acotado", inRange);
                Check("salto: empieza y termina en el suelo",
                      HopAnimation.Height(0f, 1f) == 0f && HopAnimation.Height(1f, 1f) == 0f);
                float mid = (HopAnimation.Anticipation + (1f - HopAnimation.Landing)) * 0.5f;
                Check("salto: la cima alcanza la altura máxima", Mathf.Abs(HopAnimation.Height(mid, 2f) - 2f) < 1e-3f);
                Check("salto: el tambaleo empieza y termina en 0",
                      Mathf.Abs(HopAnimation.RollShape(0f)) < 1e-5f && Mathf.Abs(HopAnimation.RollShape(1f)) < 1e-5f);
                Check("salto: easeOutBack llega a 1", Mathf.Abs(HopAnimation.EaseOutBack(1f) - 1f) < 1e-5f);
            }

            // 7) Colección y simulación de una criatura en la mesa (sin escena)
            {
                CreatureStore.Clear();
                var sq = new List<Vector2> { new(-1, 0), new(1, 0), new(1, 2), new(-1, 2) };
                var data = CreatureStore.Add(PolygonUtils.NormalizeToBase(sq, CreatureStore.StandardSize), null, 0.25f);
                Check("colección: agrega", CreatureStore.Count == 1 && !data.HasPosition);

                var ctx = new FakeTable { mat = new Rect(-5f, -3f, 10f, 6f) };
                var go = new GameObject("TestCreature");
                var actor = go.AddComponent<CreatureActor>();
                var plain = CardboardTextures.LitMaterial(null);
                actor.Init(data, ctx, plain, plain, 0.5f);
                actor.SpawnAt(Vector2.zero, true);

                bool finite = true, inside = true;
                float path = 0f, maxLift = 0f;
                Vector2 last = actor.Ground;
                for (int i = 0; i < 6000; i++)
                {
                    actor.Tick(1f / 60f);
                    if (!float.IsFinite(actor.Ground.x) || !float.IsFinite(actor.Ground.y) || !float.IsFinite(actor.Lift)) finite = false;
                    if (!ctx.mat.Contains(actor.Ground)) inside = false;
                    path += Vector2.Distance(actor.Ground, last);
                    last = actor.Ground;
                    maxLift = Mathf.Max(maxLift, actor.Lift);
                }
                Check("criatura: valores finitos", finite);
                Check("criatura: se queda dentro del tapete", inside);
                Check("criatura: deambula", path > 10f, $"(recorrido={path:0.0})");
                Check("criatura: salta", maxLift > 0.1f, $"(altura máx={maxLift:0.00})");

                // Agarrar, mover y soltar: debe volver al suelo y quedar quieta/idle
                actor.Grab(1.4f);
                actor.SetHeldTarget(new Vector2(2f, 1f));
                for (int i = 0; i < 120; i++) actor.Tick(1f / 60f);
                Check("criatura: levantada", actor.Lift > 1.2f && Vector2.Distance(actor.Ground, new Vector2(2f, 1f)) < 0.1f,
                      $"(lift={actor.Lift:0.00})");
                actor.Drop();
                // Se detiene en cuanto aterriza (después puede empezar otro salto al azar).
                for (int i = 0; i < 240 && actor.CurrentMode == CreatureActor.Mode.Falling; i++) actor.Tick(1f / 60f);
                Check("criatura: cae y se asienta", actor.Lift < 0.01f && actor.CurrentMode == CreatureActor.Mode.Idle,
                      $"(modo={actor.CurrentMode}, lift={actor.Lift:0.000})");

                // Nombre: aparece con transición al pasar el cursor y se desvanece al salir
                actor.Hovered = true;
                for (int i = 0; i < 6; i++) actor.Tick(1f / 60f);
                float mid = actor.NameAlpha;
                for (int i = 0; i < 60; i++) actor.Tick(1f / 60f);
                Check("criatura: nombre aparece suave", mid > 0f && mid < 0.5f && actor.NameAlpha > 0.99f, $"(a los 0.1 s={mid:0.00})");
                actor.Hovered = false;
                for (int i = 0; i < 60; i++) actor.Tick(1f / 60f);
                Check("criatura: nombre se desvanece", actor.NameAlpha < 0.01f);

                // Agarre por el punto más alto: la cima de un rectángulo de 3 de alto, a escala 0.5, está a 1.5
                Check("criatura: altura del punto más alto", Mathf.Abs(actor.TopHeight - 1.5f) < 1e-3f, $"({actor.TopHeight:0.00})");
                Check("criatura: el punto más alto queda bajo el cursor",
                      Vector2.Distance(actor.GroundForTop(new Vector2(2f, 1f)), new Vector2(2f, 1f)) < 1e-3f);

                // Accesorios: se crean como hijos de la criatura
                var heart = AccessoryStore.Add(Star(), "Test");
                var withAcc = CreatureStore.Add(PolygonUtils.NormalizeToBase(sq, CreatureStore.StandardSize), null, 0.25f);
                withAcc.Accessories.Add(new PlacedAccessory { Data = heart, Position = new Vector3(0f, 1f, -0.2f) });
                var go2 = new GameObject("TestCreature2");
                var actor2 = go2.AddComponent<CreatureActor>();
                actor2.Init(withAcc, ctx, plain, plain, 0.5f);
                Check("accesorios: se pegan a la criatura", go2.GetComponentInChildren<AccessoryInstance>() != null);
                Object.DestroyImmediate(go2);

                Object.DestroyImmediate(go);
                Object.DestroyImmediate(plain);
                CreatureStore.Clear();
            }

            // 8) Accesorios y gizmos (matemática)
            {
                var data = AccessoryStore.Add(new List<Vector2> { new(10, 4), new(14, 4), new(14, 6), new(10, 6) }, "Caja");
                Rect bb = PolygonUtils.Bounds(data.Polygon);
                Check("accesorios: se normalizan (centro 0, dimensión mayor 1)",
                      Mathf.Abs(bb.center.x) < 1e-4f && Mathf.Abs(bb.center.y) < 1e-4f && Mathf.Abs(Mathf.Max(bb.width, bb.height) - 1f) < 1e-4f);
                Check("accesorios: nombre y biblioteca", data.Name == "Caja" && AccessoryStore.Library.Count >= 1);

                var ray = new Ray(new Vector3(2f, 0f, -5f), Vector3.forward);
                float t = TransformGizmo.RayAxisParam(ray, Vector3.zero, Vector3.right);
                Check("gizmo: punto de la recta más cercano al rayo", Mathf.Abs(t - 2f) < 1e-4f, $"(t={t})");
                Check("gizmo: recta paralela al rayo no se mueve",
                      float.IsNaN(TransformGizmo.RayAxisParam(ray, Vector3.zero, Vector3.forward)));
                Check("gizmo: rayo contra plano", TransformGizmo.RayPlane(ray, Vector3.zero, Vector3.forward, out var hit)
                                                  && Vector3.Distance(hit, new Vector3(2f, 0f, 0f)) < 1e-4f);
                Check("gizmo: distancia a segmento",
                      Mathf.Abs(TransformGizmo.DistToSegment(new Vector2(1f, 1f), Vector2.zero, new Vector2(2f, 0f)) - 1f) < 1e-4f &&
                      Mathf.Abs(TransformGizmo.DistToSegment(new Vector2(-1f, 0f), Vector2.zero, new Vector2(2f, 0f)) - 1f) < 1e-4f);

                // Arrastrar una flecha de mover cambia la posición solo a lo largo del eje (sin escena: cámara real)
                var camGo = new GameObject("TestCam");
                var cam = camGo.AddComponent<Camera>();
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.transform.rotation = Quaternion.identity;
                var target = new GameObject("GizmoTarget").transform;
                var gizmo = new TransformGizmo(null) { target = target };
                Vector2 c0 = cam.WorldToScreenPoint(Vector3.zero);
                float px = cam.WorldToScreenPoint(Vector3.right).x - c0.x;
                Vector2 start = c0 + new Vector2(px * 0.5f, 0f);       // sobre la flecha roja (eje X)
                gizmo.Tick(cam, start, true, true, false, true);
                gizmo.Tick(cam, start + new Vector2(px * 0.5f, 40f), false, true, false, true);   // arrastra en X y algo en Y
                gizmo.Tick(cam, start, false, false, true, true);
                Check("gizmo: mover por el eje X", target.position.x > 0.3f && Mathf.Abs(target.position.y) < 1e-3f, $"({target.position})");
                gizmo.Dispose();

                Check("gizmo: punto dentro de un cuadrilátero",
                      TransformGizmo.InQuad(new Vector2(1f, 1f), Vector2.zero, new Vector2(2f, 0f), new Vector2(2f, 2f), new Vector2(0f, 2f)) &&
                      !TransformGizmo.InQuad(new Vector2(3f, 1f), Vector2.zero, new Vector2(2f, 0f), new Vector2(2f, 2f), new Vector2(0f, 2f)));

                // Accesorio en curso (recorte -> extrusión -> pintura) y bandeja
                AccessoryDraft.Clear();
                Check("accesorio en curso: inactivo al inicio", !AccessoryDraft.Active && !ActiveWork.IsAccessory);
                AccessoryDraft.Begin(new List<Vector2> { new(0, 0), new(2, 0), new(2, 2), new(0, 2) });
                Check("accesorio en curso: ActiveWork usa el accesorio", ActiveWork.IsAccessory && ActiveWork.HasShape && ActiveWork.Shape.Count == 4);
                var layer = new Color32[4];
                var paintTex = new Texture2D(2, 2);
                AccessoryDraft.SavePaint(layer, 2, paintTex);
                Check("accesorio en curso: guarda la pintura", ActiveWork.HasPaint && ActiveWork.PaintSize == 2);
                AccessoryDraft.Begin(new List<Vector2> { new(0, 0), new(2, 0), new(2, 2), new(0, 2) });
                Check("accesorio en curso: misma forma conserva la pintura", ActiveWork.HasPaint);
                AccessoryDraft.Begin(new List<Vector2> { new(0, 0), new(3, 0), new(3, 3), new(0, 3) });
                Check("accesorio en curso: otra forma descarta la pintura", !ActiveWork.HasPaint);
                AccessoryDraft.Clear();
                Object.DestroyImmediate(paintTex);

                var painted = AccessoryStore.Add(Star(), "Pintada", CardboardTextures.CreateTinted(Color.red, 64, 1));
                Check("accesorios: tienen miniatura y pintura", painted.Thumb != null && painted.Face != null && painted.Thumb.width == 64);
                Check("accesorios: el material usa la pintura", AccessoryView.FaceFor(painted).mainTexture == painted.Face);
                Object.DestroyImmediate(target.gameObject);
                Object.DestroyImmediate(camGo);
                AccessoryStore.ClearPlaced();
            }

            sb.AppendLine(fails == 0 ? "RESULTADO: todo OK" : $"RESULTADO: {fails} FALLOS");
            Debug.Log(sb.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(fails == 0 ? 0 : 1);
        }

        class FakeTable : ITableContext
        {
            public Rect mat;
            public float SurfaceY => 2f;
            public Rect MatRect => mat;
            public float CameraYaw => 0f;
            public Vector2 PickWanderTarget(CreatureActor who) =>
                new Vector2(Random.Range(mat.xMin + 0.5f, mat.xMax - 0.5f), Random.Range(mat.yMin + 0.5f, mat.yMax - 0.5f));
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
