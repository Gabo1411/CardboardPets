using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardboardPets.EditorTools
{
    /// <summary>
    /// Mantiene las escenas de Assets/Scenes registradas en Build Settings, para que
    /// SceneManager.LoadScene("P1_Recorte" / "P2_Extrusion" / "P3_Personalizar" ...) funcione en el Editor
    /// sin tener que correr el menú de generación.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildSettingsGuard
    {
        const string ScenesDir = "Assets/Scenes";

        static BuildSettingsGuard()
        {
            EditorApplication.delayCall += Ensure;
        }

        [MenuItem("CardboardPets/Register Scenes In Build Settings")]
        public static void Ensure()
        {
            if (!Directory.Exists(ScenesDir)) return;

            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { ScenesDir }))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(System.StringComparer.Ordinal); // P1_, P2_, P3_...

            var current = EditorBuildSettings.scenes;
            bool same = current.Length == paths.Count;
            for (int i = 0; same && i < paths.Count; i++)
                same = current[i].path == paths[i] && current[i].enabled;
            if (same) return;

            var list = new EditorBuildSettingsScene[paths.Count];
            for (int i = 0; i < paths.Count; i++) list[i] = new EditorBuildSettingsScene(paths[i], true);
            EditorBuildSettings.scenes = list;
            Debug.Log("[CardboardPets] Build Settings actualizado: " + string.Join(", ", paths));
        }
    }
}
