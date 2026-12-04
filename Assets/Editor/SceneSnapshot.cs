using System;
using System.IO;
using System.Reflection;
using CardboardPets.Painting;
using CardboardPets.Table;
using CardboardPets.Viewer;
using CardboardPets.Workshop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardPets.EditorTools
{
    /// <summary>Renderiza capturas de las escenas desde el modo edición (para revisar el aspecto sin abrir el juego).</summary>
    public static class SceneSnapshot
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        static string OutDir()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-snapOut") return args[i + 1];
            return Path.Combine(Application.dataPath, "../Snapshots");
        }

        static void Invoke(object o, string method, params object[] a) => o.GetType().GetMethod(method, Any).Invoke(o, a);
        static void SetField(object o, string f, object v) => o.GetType().GetField(f, Any).SetValue(o, v);

        public static void Run()
        {
            string dir = OutDir();
            Directory.CreateDirectory(dir);
            try
            {
                Shoot<WorkshopController>("P1_Recorte", dir, "P1_taller", c => { });
                Shoot<WorkshopController>("P1_Recorte", dir, "P1_taller_forma", c =>
                {
                    Invoke(c, "UsePreset", 3);
                    SetField(c, "bladeDir", new Vector2(0.9f, -0.4f).normalized);
                    Invoke(c, "UpdateBlades", new Vector2(-1.0f, 2.2f));
                });
                Shoot<ExtrusionViewer>("P2_Extrusion", dir, "P2_extrusion", c => Invoke(c, "Update"));
                Shoot<PaintController>("P3_Pintura", dir, "P3_pintura", c => Invoke(c, "Update"));
                Shoot<TableController>("P4_Mesa", dir, "P4_mesa", c => PrepareTable(c, 0f, 48f, 16f, true));
                Shoot<TableController>("P4_Mesa", dir, "P4_hover", c =>
                {
                    PrepareTable(c, 0f, 60f, 6.5f, true);
                    var all = c.GetComponentsInChildren<CreatureActor>();
                    for (int i = 1; i < all.Length; i++) all[i].gameObject.SetActive(false);
                    SetField(c, "camTarget", new Vector3(all[0].Ground.x, 2f, all[0].Ground.y));
                    Invoke(c, "ApplyCamera", 0f);
                });
                Shoot<TableController>("P4_Mesa", dir, "P4_mesa_sala", c => PrepareTable(c, 55f, 30f, 18f, false));
                Shoot<TableController>("P4_Mesa", dir, "P4_mesa_ventana", c => PrepareTable(c, -90f, 32f, 18f, false));
                Debug.Log("[Snapshot] listo en " + dir);
            }
            catch (Exception e) { Debug.LogError("[Snapshot] " + e); }
        }

        static void PrepareTable(TableController c, float yaw, float pitch, float dist, bool hover)
        {
            for (int i = 0; i < 4; i++) Invoke(c, "AddTestCreature");
            var actors = c.GetComponentsInChildren<CreatureActor>();
            for (int t = 0; t < 40; t++) foreach (var a in actors) a.Tick(0.05f);
            if (hover && actors.Length > 0)
            {
                actors[0].Hovered = true;
                for (int t = 0; t < 12; t++) actors[0].Tick(0.05f);
                var ringGo = (GameObject)typeof(CreatureActor).GetField("ring", Any).GetValue(actors[0]);
                var mat = (Material)typeof(CreatureActor).GetField("ringMat", Any).GetValue(actors[0]);
                var rr = ringGo.GetComponent<Renderer>();
                Debug.Log("[Snapshot] ringTex=" + (mat.mainTexture != null) + " shader=" + mat.shader.name + " queue=" + mat.renderQueue + " rendererEnabled=" + rr.enabled + " bounds=" + rr.bounds + " layer=" + ringGo.layer);
                Debug.Log("[Snapshot] ring active=" + ringGo.activeSelf + " pos=" + ringGo.transform.position + " scale=" + ringGo.transform.localScale + " color=" + mat.color + " actor=" + actors[0].Ground + " mode=" + actors[0].CurrentMode);
            }
            SetField(c, "camYaw", yaw); SetField(c, "camPitch", pitch); SetField(c, "camDist", dist);
            Invoke(c, "ApplyCamera", 0f);
            foreach (var ps in c.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(8f, true, true);
        }

        static void Shoot<T>(string scene, string dir, string file, Action<T> setup) where T : MonoBehaviour
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity", OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<T>();
            Invoke(ctrl, "Awake");
            setup(ctrl);

            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            foreach (var b in cam.GetComponentsInChildren<CardboardPets.Core.CameraBackdrop>()) b.Fit();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, file + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
