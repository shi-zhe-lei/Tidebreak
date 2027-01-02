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
    public static partial class Pipeline
    {
        const string ScenePath = "Assets/Tidebreak/Regatta.unity";

        /// <summary>Keep the same lightweight forward pipeline on Windows and the web.</summary>
        [MenuItem("Tidebreak/Prepare scene and profiles")]
        public static void Prepare()
        {
            PlayerSettings.companyName = "Tideline Team";
            PlayerSettings.productName = "TIDEBREAK";
            PlayerSettings.bundleVersion = Net.Wire.Release;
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
#if ENABLE_UPSCALER_FRAMEWORK
                // Recover the linear project default if a previous export serialized its temporary STP choice.
                if (rp.isStpUsed) rp.upscalerName = "Bilinear";
#endif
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

        // Load at graphics initialization so UnityPluginLoad receives the Metal interfaces before the first probe.
        static void ConfigureMetal()
        {
            const string path="Assets/Plugins/macOS/TideMetal.dylib";
            if(!File.Exists(path))
            {
                Debug.LogWarning("TideMetal absent. Building with standard upscalers only.");
                return;
            }
            if(AssetImporter.GetAtPath(path) is not PluginImporter plugin)
                throw new BuildFailedException("TideMetal.dylib was not imported as a native plug-in.");
            plugin.SetCompatibleWithAnyPlatform(false);
            plugin.SetCompatibleWithEditor(false);
            plugin.SetCompatibleWithPlatform(BuildTarget.StandaloneOSX,true);
            plugin.SetPlatformData(BuildTarget.StandaloneOSX,"CPU","AnyCPU");
            plugin.isPreloaded=true;
            plugin.SaveAndReimport();
        }

        /// <summary>Build one native application for both Apple silicon and Intel Macs.</summary>
        [MenuItem("Tidebreak/Build macOS Universal")]
        public static void BuildMac()
        {
            ConfigureMetal();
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
            if(target==BuildTarget.Android) ConfigureAndroid();
            string output = Environment.GetEnvironmentVariable("TIDEBREAK_OUTPUT") ?? fallback;
            BuildReport report;
            var renderers = new [] {
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"),
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset")
            };
            var effects = Array.ConvertAll(renderers, r => r.postProcessData);
            // Core's STPResourceStripper only checks isStpUsed on the assets included in the build.
            // Our real selection happens at Regatta.Awake, after build-time stripping has already run.
            var profiles = new [] {"PC", "Mobile"};
            var nativePipelines = target is BuildTarget.WebGL or BuildTarget.Android ? Array.Empty<UniversalRenderPipelineAsset>() :
                Array.ConvertAll(profiles, name =>
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{name}_RPAsset.asset"));
#if ENABLE_UPSCALER_FRAMEWORK
            var selected = Array.ConvertAll(nativePipelines, rp => rp.upscalerName);
#else
            var selected = Array.ConvertAll(nativePipelines, rp => rp.upscalingFilter);
#endif
            try
            {
                // The web renderer cannot use FSR and does not require the native HDR presentation pass.
                if (target == BuildTarget.WebGL)
                {
                    foreach (var renderer in renderers) { renderer.postProcessData = null; EditorUtility.SetDirty(renderer); }
                    AssetDatabase.SaveAssets();
                }
                // Unity can serialize active pipeline assets during a build. Restore them explicitly below.
                foreach (var rp in nativePipelines)
                {
#if ENABLE_UPSCALER_FRAMEWORK
                    rp.upscalerName = STPIUpscaler.upscalerName;
#else
                    rp.upscalingFilter = UpscalingFilterSelection.STP;
#endif
                    if (!rp.isStpUsed) throw new BuildFailedException($"Cannot retain STP resources for {rp.name}.");
                    Debug.Log($"TIDEBREAK_KEEP_STP {rp.name}");
                }
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = target, locationPathName = output,
                    scenes = new [] {ScenePath},
                    options = target==BuildTarget.Android?BuildOptions.CompressWithLz4HC:BuildOptions.None
                });
            }
            finally
            {
                for (int i = 0; i < nativePipelines.Length; i++)
                {
                    // The build can unload unused assets. Reacquire the live project asset by path.
                    nativePipelines[i] = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                        $"Assets/Settings/{profiles[i]}_RPAsset.asset");
#if ENABLE_UPSCALER_FRAMEWORK
                    nativePipelines[i].upscalerName = selected[i];
#else
                    nativePipelines[i].upscalingFilter = selected[i];
#endif
                    EditorUtility.SetDirty(nativePipelines[i]);
                }
                if (target == BuildTarget.WebGL)
                {
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        renderers[i] = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                            $"Assets/Settings/{profiles[i]}_Renderer.asset");
                        renderers[i].postProcessData = effects[i];
                        EditorUtility.SetDirty(renderers[i]);
                    }
                }
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"TIDEBREAK_BUILD {target} {report.summary.result} bytes={report.summary.totalSize} seconds={report.summary.totalTime.TotalSeconds:F1} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0) throw new BuildFailedException("Tidebreak export did not succeed");
        }
    }
}
