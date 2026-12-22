using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SuperBowling.EditorTools
{
    /// <summary>Menu "SuperBowling" in the Unity editor; also callable with -executeMethod.</summary>
    public static class ProjectTools
    {
        private const string Root = "Assets/SuperBowling";
        private const string ScenePath = Root + "/Scenes/SuperBowling.unity";
        private const string ExePath = "Builds/SuperBowling/SuperBowling.exe";

        [MenuItem("SuperBowling/Set Up Project")]
        public static void Setup()
        {
            Directory.CreateDirectory(Root + "/Resources");
            Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();

            // Asset materials make sure the shader variants are included in builds.
            CreateMaterial("SB_Base", false);
            CreateMaterial("SB_Emissive", true);

            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "SuperBowling";
            PlayerSettings.companyName = "WilBrown Creative";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            AssetDatabase.ImportAsset(Root + "/Icon.png");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("SuperBowling/Build Windows Game")]
        public static void Build()
        {
            Setup();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed: " + report.summary.result);
            Debug.Log("[SuperBowling] Built " + ExePath);
        }

        [MenuItem("SuperBowling/Build Mac Game")]
        public static void BuildMac()
        {
            Setup();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "net.wilbrown.superbowling");
            // One app for both Intel and Apple silicon.
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            Make("Builds/Mac/SuperBowling.app", BuildTarget.StandaloneOSX);
        }

        [MenuItem("SuperBowling/Build Android APK")]
        public static void BuildAndroid()
        {
            Setup();
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "net.wilbrown.superbowling");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.renderOutsideSafeArea = false;
            // Landscape, either way up.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            Make("Builds/Android/SuperBowling.apk", BuildTarget.Android);
        }

        private static void Make(string path, BuildTarget target)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed: " + report.summary.result);
            Debug.Log("[SuperBowling] Built " + path);
        }

        [MenuItem("SuperBowling/Run Scoring Tests")]
        public static void TestScoring()
        {
            Check("perfect game", 300, Fill(12, 10));
            Check("all spares with 5", 150, Fill(21, 5));
            Check("all nines", 90, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0);
            Check("gutter game", 0, Fill(20, 0));
            Check("mixed", 167, 10, 7, 3, 9, 0, 10, 0, 8, 8, 2, 0, 6, 10, 10, 10, 8, 1);
            Check("strike then open in 10th", 20,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 10, 7, 3);
            Debug.Log("[SuperBowling] Scoring tests passed");
        }

        private static void Check(string name, int expected, params int[] rolls)
        {
            var score = new BowlingScore();
            foreach (int r in rolls) score.AddRoll(r);
            var totals = score.RunningTotals();
            if (!score.IsComplete || score.Total != expected || totals[9] != expected)
                throw new Exception($"Scoring test '{name}': expected {expected}, got {score.Total}, complete={score.IsComplete}");
        }

        private static int[] Fill(int count, int pins)
        {
            var rolls = new int[count];
            for (int i = 0; i < count; i++) rolls[i] = pins;
            return rolls;
        }

        private static void CreateMaterial(string name, bool emissive)
        {
            string path = Root + "/Resources/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var material = new Material(Shader.Find("Standard"));
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", Color.white);
            }
            AssetDatabase.CreateAsset(material, path);
        }
    }
}
