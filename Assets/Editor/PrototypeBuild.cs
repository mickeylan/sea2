using System;
using System.IO;
using Sea2.Prototype;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sea2.Prototype.Editor
{
    public static class PrototypeBuild
    {
        private const string ScenePath = "Assets/Scenes/Prototype.unity";

        [MenuItem("Sea2/Prepare Windows Prototype")]
        public static void Prepare()
        {
            if (Application.unityVersion != "2022.3.62t19")
                throw new InvalidOperationException("Use Tuanjie 2022.3.62t19 only, found " + Application.unityVersion);
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new OperationCanceledException("Scene setup cancelled.");
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(ScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Sea2Prototype").AddComponent<SeaPrototype>();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("Could not save prototype scene.");
            }
            else EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            PlayerSettings.companyName = "Sea2";
            PlayerSettings.productName = "Sea2 Prototype";
            // Physical presentation only; original UI/art coordinates stay unchanged.
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, ApiCompatibilityLevel.NET_Unity_4_8);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PASS Sea2 Prepare: Tuanjie " + Application.unityVersion + "; 2D scene " + ScenePath);
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("FAIL Sea2 editor validation: " + name);
        }

        [MenuItem("Sea2/Validate Model")]
        public static void ValidateModel()
        {
            UiText text = new UiText();
            Check(text.Get(TextIds.Harbor) == "港口", "Chinese text");
            text.Language = "unregistered";
            Check(text.Get(TextIds.Harbor) == "港口", "language fallback");
            Check(text.Get("unknown") == "[unknown]", "missing marker");
            VoyageModel model = new VoyageModel();
            Check(!model.RequestTransition(), "empty departure blocked");
            Check(model.FillSupply() && model.Supply == 100, "fill");
            Check(model.RequestTransition() && !model.Move(1, 0), "modal freeze");
            Check(!model.ResolveTransition(false) && model.Supply == 100 && model.Y == 69, "cancel");
            Check(model.RequestTransition() && model.ResolveTransition(true), "depart");
            Check(model.CurrentArea == Area.Sea && model.Supply == 99, "departure charge");
            Check(!model.ResolveTransition(true) && model.Supply == 99, "duplicate guard");
            for (int i = 0; i < 6; i++)
            {
                Check(model.Move(1, 0), "east");
                Check(model.Move(-1, 0), "west");
            }
            Check(model.Day == 2 && model.Supply == 98, "daily maintenance");
            Check(model.Move(0, -1) && model.RequestTransition(), "return prompt");
            Check(model.ResolveTransition(true) && model.CurrentArea == Area.Harbor && model.Y == 69, "return");
            Check(model.Supply == 98 && model.Day == 2, "return preserves state");
            Check(model.IsBlocked(14, 14) && model.IsBlocked(44, 64) && model.IsBlocked(-1, 0), "collision layers");
            Debug.Log("PASS Sea2 editor validation: 27 assertions; localization, transitions, daily supply, collision");
        }

        [MenuItem("Sea2/Build Windows x64")]
        public static void BuildWindows()
        {
            Prepare();
            ValidateModel();
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Windows x64 build module unavailable.");
            Directory.CreateDirectory("Builds/Windows");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/Sea2.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            Debug.Log("PASS Sea2 Windows build: " + report.summary.result + "; bytes=" + report.summary.totalSize);
        }
    }
}
