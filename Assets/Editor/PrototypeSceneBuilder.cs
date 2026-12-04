using System;
using System.IO;
using CardboardPets.Painting;
using CardboardPets.Table;
using CardboardPets.Viewer;
using CardboardPets.Workshop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardPets.EditorTools
{
    /// <summary>Genera las escenas de los prototipos y las registra en Build Settings.</summary>
    public static class PrototypeSceneBuilder
    {
        const string ScenesDir = "Assets/Scenes";

        [MenuItem("CardboardPets/Build Prototype Scenes")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ScenesDir);
            string p1 = BuildScene("P1_Recorte", typeof(WorkshopController));
            string p2 = BuildScene("P2_Extrusion", typeof(ExtrusionViewer));

            string p3 = BuildScene("P3_Pintura", typeof(PaintController));
            string p4 = BuildScene("P4_Mesa", typeof(TableController));

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(p1, true),
                new EditorBuildSettingsScene(p2, true),
                new EditorBuildSettingsScene(p3, true),
                new EditorBuildSettingsScene(p4, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[CardboardPets] Escenas generadas: " + p1 + ", " + p2 + ", " + p3 + ", " + p4);
        }

        static string BuildScene(string sceneName, Type controllerType)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(35f, -20f, 0f);

            var ctrl = new GameObject("Controller");
            ctrl.AddComponent(controllerType);

            string path = $"{ScenesDir}/{sceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }
    }
}
