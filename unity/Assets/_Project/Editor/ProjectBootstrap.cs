using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace DaoTriThuc.EditorTools
{
    /// <summary>Creates the initial project assets and builds a Windows Mono smoke player.</summary>
    public static class ProjectBootstrap
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string RendererPath = SettingsFolder + "/UniversalRenderer.asset";
        private const string PipelinePath = SettingsFolder + "/UniversalRenderPipeline.asset";
        private const string PanelPath = "Assets/_Project/UI/PanelSettings/GamePanelSettings.asset";
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";

        public static void Run()
        {
            try
            {
                ConfigureSettings();
                EnsureFolder(SettingsFolder);
                EnsureFolder("Assets/_Project/UI");
                EnsureFolder("Assets/_Project/UI/PanelSettings");
                EnsureFolder("Assets/_Project/Scenes");
                ConfigurePipeline();
                var panel = ConfigurePanel();
                EnsureBootScene(panel);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootPath, true) };
                AssetDatabase.SaveAssets();
                BuildSmoke();
                Debug.Log("Project bootstrap and Windows Mono smoke build succeeded.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void ConfigureSettings()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.lineEndingsForNewScripts = LineEndingsMode.Unix;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.companyName = "Dao Tri Thuc";
            PlayerSettings.productName = "Dao Tri Thuc";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);

            // Unity 6 exposes the input handler through serialized PlayerSettings only.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var inputHandler = settings.FindProperty("activeInputHandler");
            if (inputHandler == null)
            {
                throw new InvalidOperationException("PlayerSettings.activeInputHandler was not found.");
            }
            inputHandler.intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePipeline()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            // Repair a missing renderer even when the pipeline asset already exists.
            var serializedPipeline = new SerializedObject(pipeline);
            var renderers = serializedPipeline.FindProperty("m_RendererDataList");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            serializedPipeline.FindProperty("m_DefaultRendererIndex").intValue = 0;
            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int originalQuality = QualitySettings.GetQualityLevel();
            try
            {
                for (int index = 0; index < QualitySettings.names.Length; index++)
                {
                    QualitySettings.SetQualityLevel(index, false);
                    QualitySettings.renderPipeline = pipeline;
                }
            }
            finally
            {
                QualitySettings.SetQualityLevel(originalQuality, false);
            }
        }

        private static PanelSettings ConfigurePanel()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static void EnsureBootScene(PanelSettings panel)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BootPath) != null)
            {
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.GetComponent<Camera>().GetUniversalAdditionalCameraData();
            var documentObject = new GameObject("UI Document", typeof(UIDocument));
            documentObject.GetComponent<UIDocument>().panelSettings = panel;
            if (!EditorSceneManager.SaveScene(scene, BootPath))
            {
                throw new InvalidOperationException("Failed to save the Boot scene.");
            }
        }

        private static void BuildSmoke()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                throw new InvalidOperationException("Windows Mono build support is not installed.");
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                throw new InvalidOperationException("Failed to select the Windows x64 build target.");
            }
            string outputFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Smoke"));
            Directory.CreateDirectory(outputFolder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BootPath },
                locationPathName = Path.Combine(outputFolder, "DaoTriThuc.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Smoke build failed: {report.summary.result}, {report.summary.totalErrors} errors.");
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
