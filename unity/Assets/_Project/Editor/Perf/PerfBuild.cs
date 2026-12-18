using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DaoTriThuc.Sandbox.Perf.Editor
{
    public static class PerfBuild
    {
        public static bool SupportsWindowsMono() =>
            BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)
            && PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) == ScriptingImplementation.Mono2x;

        public static void Build()
        {
            int exit = 1;
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, "-perfBuildOut");
                if (index < 0 || index == args.Length - 1 || string.IsNullOrWhiteSpace(args[index + 1]))
                    throw new ArgumentException("Set -perfBuildOut to the Windows output directory.");
                string output = Path.GetFullPath(args[index + 1]);

                if (!SupportsWindowsMono()
                    || PlayerSettings.meshDeformation != MeshDeformation.CPU)
                {
                    exit = 2;
                    throw new InvalidOperationException("Install Windows x64 build support and use Mono and CPU skinning.");
                }

                bool crowd = Array.IndexOf(args, "-perfBuildCrowd") >= 0;
                if (crowd)
                    CrowdSceneBuilder.Build();
                else
                    PerfSceneBuilder.Build();
                string executable = crowd ? "PerfCrowd.exe" : "PerfIsland.exe";
                Directory.CreateDirectory(output);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { crowd ? CrowdSceneBuilder.ScenePath : PerfSceneBuilder.ScenePath },
                    locationPathName = Path.Combine(output, executable),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development | BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"{executable} build returned {report.summary.result}.");
                Debug.Log("PERF_BUILD_SUCCEEDED");
                exit = 0;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            EditorApplication.Exit(exit);
        }
    }
}
