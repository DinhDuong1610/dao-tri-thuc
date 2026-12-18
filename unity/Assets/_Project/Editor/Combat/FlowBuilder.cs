using System;
using System.IO;
using System.Linq;
using DaoTriThuc.Presentation.App;
using DaoTriThuc.Presentation.Combat;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace DaoTriThuc.EditorTools.Combat
{
    public static class FlowBuilder
    {
        public static void BuildPlayer()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-flowExe");
            if (index < 0) throw new ArgumentException("Missing -flowExe");
            string exe = args[index + 1];
            if (PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone)
                != ScriptingImplementation.Mono2x) throw new InvalidOperationException("Select Mono for Standalone.");
            string output = PrepareScene();
            var report = BuildPipeline.BuildPlayer(new[] { output }, exe, BuildTarget.StandaloneWindows64, BuildOptions.Development);
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException(report.summary.result.ToString());
            CopyContent(exe, true);
        }

        public static string PrepareScene()
        {
            const string root = "Assets/_Project/";
            const string output = root + "Scenes/Dev/Boot.unity";
            CombatBuilder.Build();
            var arena = SceneManager.GetActiveScene();
            var stage = UnityEngine.Object.FindFirstObjectByType<CombatPlayground>();
            stage.enabled = false;
            stage.Vectors = null;
            UnityEngine.Object.DestroyImmediate(stage.GetComponent<UIDocument>());
            var boot = EditorSceneManager.OpenScene(root + "Scenes/Boot.unity", OpenSceneMode.Additive);
            var objects = boot.GetRootGameObjects();
            var app = objects.Select(x => x.GetComponent<GameApp>()).Single(x => x);
            UnityEngine.Object.DestroyImmediate(objects.Single(x => x.GetComponent<Camera>()));
            SceneManager.MergeScenes(arena, boot);
            app.Stage = stage;
            app.LoadEditorAssets();
            if (!EditorSceneManager.SaveScene(boot, output, true)) throw new IOException(output);
            return output;
        }

        public static void CopyContent(string exe, bool development)
        {
            // Keep the answer key out of Assets and all release builds.
            string folder = Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + "_Data", "StreamingAssets", development ? "mock" : "");
            foreach (var file in development ? new[] { "examples/sets/demo-python-operators.json","config/island.json","config/combat.json",
                "config/economy.json","config/contest.json","config/learning.json","config/region.json","config/name-blocklist.txt" }
                : new[] { "config/island.json", "config/combat.json" })
            {
                string target = Path.Combine(folder, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(Path.Combine(UnityEngine.Application.dataPath, "../../content", file), target, true);
            }
        }
    }
}
