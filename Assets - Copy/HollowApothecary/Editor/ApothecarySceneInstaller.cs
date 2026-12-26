using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowApothecary
{
    internal static class ApothecarySceneInstaller
    {
        private const string ScenePath = "Assets/HollowApothecary/HollowApothecary.unity";

        [InitializeOnLoadMethod]
        private static void OpenOnFirstImport()
        {
            if (PlayerSettings.bundleVersion == "0.16.5")
                PlayerSettings.bundleVersion = ApothecaryPrototype.ReleaseVersion;
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                const string openedKey = "HollowApothecary.OpenedInitialScene";
                if (SessionState.GetBool(openedKey, false)) return;
                SessionState.SetBool(openedKey, true);
                var current = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (!EditorApplication.isPlayingOrWillChangePlaymode && string.IsNullOrEmpty(current.path)
                    && !current.isDirty && File.Exists(ScenePath))
                    EditorSceneManager.OpenScene(ScenePath);
            };
        }

        [MenuItem("Hollow Apothecary/Open prototype")]
        private static void OpenPrototype()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("The Hollow Apothecary").AddComponent<ApothecaryPrototype>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("Hollow Apothecary: de prototypescène kon niet worden opgeslagen.");
                return;
            }
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }
    }
}
