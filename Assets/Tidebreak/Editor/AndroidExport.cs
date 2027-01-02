using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tidebreak.Tools
{
    public static partial class Pipeline
    {
        /// <summary>Build an installable ARM64 APK in a dedicated Android project copy.</summary>
        [MenuItem("Tidebreak/Build Android ARM64")]
        public static void BuildAndroid()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new BuildFailedException("Select Android as the active build target first.");
            Export(BuildTarget.Android,"Builds/Android/Tidebreak.apk");
        }

        /// <summary>Use one mobile render asset even when the project was originally cloned on Windows.</summary>
        static void ConfigureAndroid()
        {
            var android=NamedBuildTarget.Android;
            var version=Version.Parse(PlayerSettings.bundleVersion);
            PlayerSettings.SetApplicationIdentifier(android,"studio.tideline.tidebreak");
            // A display-only APK revision can update in place without splitting the LAN release.
            const int apkRevision=2;
            int release=checked(version.Major*1_000_000+version.Minor*1_000+Math.Max(0,version.Build));
            PlayerSettings.Android.bundleVersionCode=checked(release*10+apkRevision);
            PlayerSettings.SetScriptingBackend(android,ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android,ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode=true;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
            PlayerSettings.Android.forceInternetPermission=true;
            PlayerSettings.Android.startInFullscreen=true;
            PlayerSettings.Android.renderOutsideSafeArea=true;
            PlayerSettings.Android.optimizedFramePacing=true;
            PlayerSettings.runInBackground=false;
            // Keep the final HUD, the scene and touch in the same landscape coordinates.
            // Let the compositor handle physical panel rotation instead of rotating just the camera.
            PlayerSettings.vulkanEnablePreTransform=false;
            PlayerSettings.Android.autoRotationBehavior=AndroidAutoRotationBehavior.Sensor;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;
            PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.allowedAutorotateToPortrait=false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.useHDRDisplay=false;
            PlayerSettings.allowHDRDisplaySupport=false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3});
            EditorUserBuildSettings.buildAppBundle=false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            var rp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if(!rp) throw new BuildFailedException("Missing mobile render profile.");
            GraphicsSettings.defaultRenderPipeline=rp;
            QualitySettings.renderPipeline=rp;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Tidebreak/Icon.png");
            if(icon) PlayerSettings.SetIcons(android,new[]{icon},IconKind.Application);
            Debug.Log($"TIDEBREAK_ANDROID {PlayerSettings.bundleVersion} apk={PlayerSettings.Android.bundleVersionCode} ARM64 API 26..36 Vulkan/GLES3 {rp.name} orientation={PlayerSettings.Android.autoRotationBehavior} preTransform={PlayerSettings.vulkanEnablePreTransform}");
        }
    }
}
