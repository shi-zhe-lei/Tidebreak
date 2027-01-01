using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Tidebreak.Tools
{
    /// <summary>Reproducible entry, render settings and release builds. No dependence on an open editor window.</summary>
    public static class Pipeline
    {
        const string ScenePath = "Assets/Tidebreak/Regatta.unity";

        /// <summary>Keep the same lightweight forward pipeline on Windows and the web.</summary>
        [MenuItem("Tidebreak/Prepare scene and profiles")]
        public static void Prepare()
        {
            PlayerSettings.companyName = "Tideline Team";
            PlayerSettings.productName = "TIDEBREAK";
            PlayerSettings.bundleVersion = "1.7.0";
            PlayerSettings.defaultScreenWidth = 1_440;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.defaultWebScreenWidth = 1_440;
            PlayerSettings.defaultWebScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.allowHDRDisplaySupport = true;
            PlayerSettings.useHDRDisplay = true;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new [] {GraphicsDeviceType.Direct3D12,GraphicsDeviceType.Direct3D11});
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"studio.tideline.tidebreak");
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
            foreach(string guid in AssetDatabase.FindAssets("t:AudioClip", new [] {"Assets/Tidebreak/Resources/Radio"}))
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if(AudioImport.Configure(importer)) importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Tidebreak/Icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new [] { icon }, IconKind.Application);
            foreach (string name in new [] {"PC", "Mobile"})
            {
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{name}_RPAsset.asset");
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>($"Assets/Settings/{name}_Renderer.asset");
                // Disabled template SSAO still calls Create() after its resources are stripped in a player.
                var extras=renderer.rendererFeatures.ToArray();
                renderer.rendererFeatures.Clear();
                foreach (var feature in extras)
                    if(feature!=null && AssetDatabase.IsSubAsset(feature)) UnityEngine.Object.DestroyImmediate(feature,true);
                renderer.renderingMode = RenderingMode.Forward;
                rp.supportsCameraDepthTexture = false;
                rp.supportsCameraOpaqueTexture = false;
                rp.supportsHDR = true;
                rp.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
                var serialized = new SerializedObject(rp);
                var filter = serialized.FindProperty("m_UpscalingFilter");
                if (filter != null) filter.intValue = 1; // Linear, including WebGL without FSR support.
                serialized.ApplyModifiedPropertiesWithoutUndo();
                rp.msaaSampleCount = name == "PC" ? 4 : 2;
                rp.renderScale = 1;
                if (name == "PC") GraphicsSettings.defaultRenderPipeline = rp;
                EditorUtility.SetDirty(renderer);
                EditorUtility.SetDirty(rp);
            }
            // Creating only once keeps the scene and GUID stable across checkouts.
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject("TIDEBREAK", typeof(Regatta));
                var camera = new GameObject("Race camera",typeof(Camera),typeof(AudioListener));
                camera.tag = "MainCamera";
                camera.transform.SetParent(root.transform,false);
                camera.transform.position = new Vector3(0,3,-10);
                camera.GetComponent<Camera>().backgroundColor = new Color(.05f,.45f,.8f);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new BuildFailedException("Cannot save the entry scene.");
            }
            else EditorSceneManager.OpenScene(ScenePath);
            EditorBuildSettings.scenes = new [] {new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("TIDEBREAK_READY " + Application.unityVersion + " " + SceneManager.GetActiveScene().path);
        }

        /// <summary>Emit a portable x64 player. TIDEBREAK_OUTPUT may point outside the project.</summary>
        [MenuItem("Tidebreak/Build Windows x64")]
        public static void Build() => Export(BuildTarget.StandaloneWindows64, "Builds/Windows/Tidebreak.exe");

        /// <summary>Build one native application for both Apple silicon and Intel Macs.</summary>
        [MenuItem("Tidebreak/Build macOS Universal")]
        public static void BuildMac()
        {
            // Unity 6.6 also keeps the selected Mac architecture in the active build profile.
            const string group = "Standalone", platform = "OSXUniversal", key = "Architecture";
            string previous = EditorUserBuildSettings.GetPlatformSettings(group, platform, key);
            int old = PlayerSettings.GetArchitecture(NamedBuildTarget.Standalone);
            try
            {
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 2);
                EditorUserBuildSettings.SetPlatformSettings(group, platform, key, "x64ARM64");
                Export(BuildTarget.StandaloneOSX, "Builds/macOS/Tidebreak.app");
            }
            finally
            {
                EditorUserBuildSettings.SetPlatformSettings(group, platform, key, previous ?? "");
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, old);
            }
        }

        /// <summary>Export the exact same scene and controls for browsers.</summary>
        [MenuItem("Tidebreak/Build Web")]
        public static void BuildWeb() => Export(BuildTarget.WebGL, "Builds/Web");

        static void Export(BuildTarget target, string fallback)
        {
            Prepare();
            string output = Environment.GetEnvironmentVariable("TIDEBREAK_OUTPUT") ?? fallback;
            BuildReport report;
            var renderers = new [] {
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"),
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset")
            };
            var effects = Array.ConvertAll(renderers, r => r.postProcessData);
            try
            {
                // The web renderer cannot use FSR and does not require the native HDR presentation pass.
                if (target == BuildTarget.WebGL)
                {
                    foreach (var renderer in renderers) { renderer.postProcessData = null; EditorUtility.SetDirty(renderer); }
                    AssetDatabase.SaveAssets();
                }
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = target, locationPathName = output,
                    scenes = new [] {ScenePath}, options = BuildOptions.None
                });
            }
            finally
            {
                if (target == BuildTarget.WebGL)
                {
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        renderers[i].postProcessData = effects[i];
                        EditorUtility.SetDirty(renderers[i]);
                    }
                    AssetDatabase.SaveAssets();
                }
            }
            Debug.Log($"TIDEBREAK_BUILD {target} {report.summary.result} bytes={report.summary.totalSize} seconds={report.summary.totalTime.TotalSeconds:F1} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0) throw new BuildFailedException("Tidebreak export did not succeed");
        }
    }
}
