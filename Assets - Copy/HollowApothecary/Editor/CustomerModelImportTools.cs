using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary.EditorTools
{
    // Opt-in tools. No automatic changes to existing assets or the live visitor.
    public static class CustomerModelImportTools
    {
        const string Menu = "Tools/Hollow Apothecary/Customer Models/";
        static string SelectedFbx() => AssetDatabase.GetAssetPath(Selection.activeObject);
        static bool IsFbx() => string.Equals(Path.GetExtension(SelectedFbx()), ".fbx", System.StringComparison.OrdinalIgnoreCase);

        [MenuItem(Menu + "1. Configure selected FBX", true)]
        static bool CanConfigure() => IsFbx();
        [MenuItem(Menu + "1. Configure selected FBX")]
        static void Configure()
        {
            var importer = AssetImporter.GetAtPath(SelectedFbx()) as ModelImporter;
            if (importer == null) return;
            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.importBlendShapes = true;
            importer.importAnimation = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = true;
            importer.addCollider = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.SaveAndReimport();
            Debug.Log("HA: FBX configured. Inspect Rig > Configure, check T-pose and assign materials, then validate.");
        }

        [MenuItem(Menu + "2. Validate selected FBX", true)]
        static bool CanValidate() => IsFbx();
        [MenuItem(Menu + "2. Validate selected FBX")]
        static void ValidateMenu() => Validate(AssetDatabase.LoadAssetAtPath<GameObject>(SelectedFbx()));

        static readonly HumanBodyBones[] Required = {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot
        };
        static readonly string[] ExamShapes = {"JawOpen", "Blink_L", "Blink_R", "Smile", "MouthCorner_L", "MouthCorner_R"};

        static bool Validate(GameObject model)
        {
            if (model == null) { Debug.LogError("HA: select an FBX model in Project."); return false; }
            var errors = new List<string>(); var warnings = new List<string>();
            var root = Object.Instantiate(model);
            try
            {
                root.SetActive(true);
                var anim = root.GetComponentInChildren<Animator>(true);
                if (anim == null || anim.avatar == null || !anim.avatar.isValid || !anim.avatar.isHuman)
                    errors.Add("No valid Humanoid Avatar. Configure the rig and enforce T-pose.");
                else
                {
                    foreach (var bone in Required)
                        if (anim.GetBoneTransform(bone) == null) errors.Add("Missing mapped bone: " + bone);
                    if (anim.GetBoneTransform(HumanBodyBones.LeftIndexProximal) == null || anim.GetBoneTransform(HumanBodyBones.RightIndexProximal) == null)
                        warnings.Add("Finger bones not fully mapped; inspect hands before gameplay integration.");
                }
                var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length != 1) errors.Add("Expected one SkinnedMeshRenderer for character geometry, found " + skins.Length);
                if (root.GetComponentsInChildren<MeshRenderer>(true).Length != 0)
                    errors.Add("Rigid MeshRenderer geometry present. Join visible character parts into the skinned mesh.");
                long triangles = 0;
                if (skins.Length == 1)
                {
                    var skin = skins[0]; var mesh = skin.sharedMesh;
                    if (mesh == null) errors.Add("Missing sharedMesh.");
                    else
                    {
                        for (int i = 0; i < mesh.subMeshCount; i++)
                        {
                            if (mesh.GetTopology(i) != MeshTopology.Triangles) errors.Add("Non-triangle topology on submesh " + i);
                            else triangles += (long)mesh.GetIndexCount(i) / 3;
                        }
                        if (triangles < 2500 || triangles > 5000) errors.Add("Triangle budget 2500–5000; actual " + triangles);
                        if (skin.rootBone == null || skin.bones.Length == 0 || mesh.bindposes.Length != skin.bones.Length)
                            errors.Add("Missing/inconsistent skin bind poses or root bone.");
                        foreach (var bone in skin.bones) if (bone == null) { errors.Add("Null bone reference."); break; }
                        if (skin.sharedMaterials.Length > 2) warnings.Add("Prefer one atlas, or two material slots for special eyes/mouth.");
                        if (mesh.isReadable)
                        {
                            var weights = mesh.boneWeights;
                            if (weights.Length != mesh.vertexCount) errors.Add("Missing per-vertex skin weights.");
                            else foreach (var w in weights)
                            {
                                if (Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1f) > .015f)
                                { errors.Add("Non-normalized or unweighted vertex found."); break; }
                            }
                        }
                        else warnings.Add("Read/Write disabled: vertex weights not checked.");
                        foreach (string shape in ExamShapes)
                            if (mesh.GetBlendShapeIndex(shape) < 0) warnings.Add("Missing examination blendshape: " + shape);
                    }
                    float height = skin.bounds.size.y;
                    if (height < 1.50f || height > 2.00f) warnings.Add("Rest bounds height " + height.ToString("F2") + " m: check scale and pose.");
                }
                foreach (string e in errors) Debug.LogError("HA: " + e, model);
                foreach (string w in warnings) Debug.LogWarning("HA: " + w, model);
                Debug.Log("HA model check: " + triangles + " triangles, " + errors.Count + " errors, " + warnings.Count + " warnings. Visual anatomy, topology and posing require manual review.", model);
                return errors.Count == 0;
            }
            finally { Object.DestroyImmediate(root); }
        }

        [MenuItem(Menu + "3. Create isolated review prefab", true)]
        static bool CanCreate() => IsFbx();
        [MenuItem(Menu + "3. Create isolated review prefab")]
        static void CreateReviewPrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SelectedFbx());
            if (!Validate(model)) return;
            string path = EditorUtility.SaveFilePanelInProject("Save customer review prefab", model.name + "_Review", "prefab", "Choose an Assets folder. This prefab is not connected to the live visitor.");
            if (string.IsNullOrEmpty(path)) return;
            var root = new GameObject(model.name + "_Review");
            try
            {
                var child = (GameObject)PrefabUtility.InstantiatePrefab(model);
                child.transform.SetParent(root.transform, false);
                foreach (var anim in child.GetComponentsInChildren<Animator>(true))
                { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
                foreach (var skin in child.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                { skin.quality = SkinQuality.Bone4; skin.updateWhenOffscreen = true; skin.shadowCastingMode = ShadowCastingMode.On; skin.receiveShadows = true; }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Selection.activeObject = prefab;
                Debug.Log("HA: review prefab saved. It does not replace the game customer.", prefab);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
