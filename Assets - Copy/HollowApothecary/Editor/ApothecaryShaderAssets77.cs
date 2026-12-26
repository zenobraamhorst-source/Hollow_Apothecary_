using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HollowApothecary
{
    // This scene creates its materials from code, so it has no serialized shader
    // references. Keep the combinations actually used by the game in Resources.
    public sealed class ApothecaryShaderAssets77 : IPreprocessBuildWithReport
    {
        private const string Root = "Assets/HollowApothecary/Resources";
        private const string Folder = Root + "/HA77";
        private const string RepairMenu = "Hollow Apothecary/Prepare Build Materials";

        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            EditorApplication.delayCall += PrepareWhenReady;
        }

        private static void PrepareWhenReady()
        {
            if (EditorApplication.isUpdating || EditorApplication.isCompiling ||
                EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            {
                EditorApplication.delayCall += PrepareWhenReady;
                return;
            }
            Prepare();
        }

        [MenuItem(RepairMenu)]
        private static void Prepare()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                throw new InvalidOperationException("Missing game Resources folder at " + Root);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root, "HA77");
            CheckAssets(true);
        }

        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report)
        {
            // Validate for both Build Profiles and the Friends ZIP command.
            CheckAssets(false);
            Debug.Log("[HA 77] Build materials verified.");
        }

        private static void CheckAssets(bool create)
        {
            Check("Room", "Standard", create);
            Check("Terminal", "Unlit/Color", create);
            Check("Light", "Standard", create, "_EMISSION");
            Check("Glass", "Standard", create, "_ALPHABLEND_ON");
            Check("Surface", "Standard", create, "_NORMALMAP");
            Check("Wood", "Standard", create, "_NORMALMAP", "_METALLICGLOSSMAP");
            Check("Finish", "Standard", create, "_METALLICGLOSSMAP");
            Check("GlowSurface", "Standard", create, "_NORMALMAP", "_EMISSION");
        }

        private static void Check(string id, string name, bool create, params string[] keywords)
        {
            string path = Folder + "/" + id + ".mat";
            Material asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset != null && asset.shader != null && asset.shader.name == name &&
                Array.TrueForAll(keywords, k => asset.IsKeywordEnabled(k))) return;
            if (!create)
                throw new BuildFailedException("Missing build material " + id + ". Run " + RepairMenu + " and rebuild.");
            Shader shader = Shader.Find(name);
            if (shader == null) throw new InvalidOperationException("Editor could not find shader " + name);
            bool fresh = asset == null;
            if (fresh) asset = new Material(shader);
            else asset.shader = shader;
            foreach (string key in keywords) asset.EnableKeyword(key);
            if (fresh) AssetDatabase.CreateAsset(asset, path);
            else
            {
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }
    }
}
