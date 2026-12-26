using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowApothecary
{
    internal static class ApothecaryFriendsBuild
    {
        private const string Command = "Hollow Apothecary/Build Friends ZIP (Windows x64)";
        private const string Scene = "Assets/HollowApothecary/HollowApothecary.unity";
        private const string Game = "The Hollow Apothecary";

        private const string ModeFile = "Assets/HollowApothecary/Resources/HA_MenuMode76.txt";
        private const string FriendsMenu = "Hollow Apothecary/Menu Mode/Friends";
        private const string DeveloperMenu = "Hollow Apothecary/Menu Mode/Developer";

        [MenuItem(FriendsMenu, true)]
        private static bool CanSelectFriends() => CanBuild();

        [MenuItem(DeveloperMenu, true)]
        private static bool CanSelectDeveloper() => CanBuild();

        [MenuItem(FriendsMenu)]
        private static void EnableFriendsMenu() => SetMenuMode("Friends");

        [MenuItem(DeveloperMenu)]
        private static void EnableDeveloperMenu() => SetMenuMode("Developer");

        private static void SetMenuMode(string mode)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ModeFile));
            File.WriteAllText(ModeFile, mode);
            AssetDatabase.ImportAsset(ModeFile, ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Hollow Apothecary menu: " + mode + ". Applies to Play and normal builds. Friends ZIP always uses Friends.");
        }

        [MenuItem(Command, true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !BuildPipeline.isBuildingPlayer;

        [MenuItem(Command)]
        private static void Build()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (EditorUserBuildSettings.activeBuildTarget != target ||
                !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                EditorUtility.DisplayDialog(Game, "Select Windows x64 in File > Build Profiles and switch to it. Then run Build Friends ZIP again.", "OK");
                return;
            }
            if (!File.Exists(Scene))
            {
                EditorUtility.DisplayDialog(Game, "Cannot find the game scene at " + Scene, "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string folder = EditorUtility.OpenFolderPanel("Choose where to save the Friends ZIP",
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "");
            if (string.IsNullOrEmpty(folder)) return;
            string assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            if ((Path.GetFullPath(folder) + Path.DirectorySeparatorChar).StartsWith(assets, StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog(Game, "Choose an output folder outside the project's Assets folder.", "OK");
                return;
            }

            // Always build in a fresh directory, so no unrelated files enter the archive.
            string name = "Hollow_Apothecary_Friends_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string output = Path.Combine(folder, name);
            string zip = output + ".zip";
            string temp = zip + ".partial";
            if (Directory.Exists(output) || File.Exists(zip) || File.Exists(temp))
            {
                EditorUtility.DisplayDialog(Game, "Output already exists. Run the command again for a new timestamp.", "OK");
                return;
            }
            try
            {
                Directory.CreateDirectory(output);
                string exe = Path.Combine(output, Game + ".exe");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    target = target,
                    targetGroup = BuildTargetGroup.Standalone,
                    locationPathName = exe,
                    options = BuildOptions.None,
                    extraScriptingDefines = new[] { "HA_FRIENDS_BUILD" }
                });
                if (report == null || report.summary.result != BuildResult.Succeeded)
                {
                    EditorUtility.DisplayDialog(Game, "Build stopped. No ZIP was created. See the Console for details.", "OK");
                    return;
                }
                if (!File.Exists(exe) || !Directory.Exists(Path.Combine(output, Game + "_Data")) ||
                    !File.Exists(Path.Combine(output, "UnityPlayer.dll")))
                    throw new InvalidDataException("The Windows player output is incomplete.");

                EditorUtility.DisplayProgressBar(Game, "Packing the Windows game for friends...", .9f);
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    foreach (string file in Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories))
                    {
                        string relative = file.Substring(output.Length + 1).Replace('\\', '/');
                        if (relative.IndexOf("DoNotShip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            relative.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)) continue;
                        var entry = archive.CreateEntry(Game + "/" + relative, System.IO.Compression.CompressionLevel.Fastest);
                        using (var source = File.OpenRead(file))
                        using (var destination = entry.Open()) source.CopyTo(destination);
                    }
                }
                File.Move(temp, zip);
                Debug.Log("Friends build ready: " + zip);
                EditorUtility.RevealInFinder(zip);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(Game, "Could not finish the Friends ZIP. " + ex.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
