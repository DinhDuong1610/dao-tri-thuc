using System;
using System.IO;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.EditorTools.Combat;
using DaoTriThuc.Presentation.App;
using DaoTriThuc.Sandbox.Perf.Editor;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DaoTriThuc.EditorTools
{
    public sealed class GameAssemblyFilter : IFilterBuildAssemblies
    {
        public int callbackOrder => 0;

        public string[] OnFilterAssemblies(BuildOptions options, string[] assemblies)
        {
            if ((options & BuildOptions.Development) != 0) return assemblies;
            return assemblies.Where(path => Path.GetFileName(path) is not
                ("DaoTriThuc.Infrastructure.Mock.dll" or "DaoTriThuc.Sandbox.Perf.dll")).ToArray();
        }
    }

    public static class GameBuild
    {
        public static BuildOptions Options(string config) => config switch
        {
            "Development" => BuildOptions.StrictMode | BuildOptions.Development,
            "Release" => BuildOptions.StrictMode,
            _ => throw new ArgumentException("Invalid build configuration.")
        };

        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            string Read(string key)
            {
                int i = Array.IndexOf(args, key);
                if (i < 0 || i + 1 >= args.Length) throw new ArgumentException(key);
                return args[i + 1];
            }

            var options = Options(Read("-gameConfig"));
            bool development = (options & BuildOptions.Development) != 0;
            string output = Path.GetFullPath(Read("-gameOut"));
            string commit = Read("-gameCommit");
            string exe = Path.Combine(output, "DaoTriThuc.exe");
            if (!PerfBuild.SupportsWindowsMono())
                throw new InvalidOperationException("Windows x64 with Mono required.");

            if (File.Exists("Assets/StreamingAssets/supabase.local.json") || File.Exists("Assets/StreamingAssets/supabase.json"))
                throw new InvalidOperationException("Move local Supabase settings outside Assets before building.");
            string boot = FlowBuilder.PrepareScene();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { boot },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = exe,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(report.summary.result.ToString());

            FlowBuilder.CopyContent(exe, development);
            var config = CombatConfig.Parse(File.ReadAllText(Path.Combine(output, "DaoTriThuc_Data",
                "StreamingAssets", development ? "mock" : "", "config/combat.json")));
            File.WriteAllText(Path.Combine(output, "version.json"), JsonConvert.SerializeObject(new
            {
                version = GameApp.ClientVersion, bundleVersion = PlayerSettings.bundleVersion,
                commit, configVersion = config.ConfigVersion
            }));
            Debug.Log("GAME_BUILD_SUCCEEDED");
        }
    }
}
