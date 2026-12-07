#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TehranCrimes.Editor
{
    /// <summary>
    /// Headless Unity 2022.3 LTS Editor Builder for GitHub Actions (game-ci/unity-builder):
    /// Creates URP Ultra-Graphics Pipeline Asset, generates TehranMain.unity scene,
    /// configures IL2CPP + arm64-v8a Android settings, and builds the APK!
    /// </summary>
    public static class AndroidAutoBuild
    {
        [MenuItem("Tehran Crimes/Setup URP Scene & Build ARM64 APK")]
        public static void BuildArm64Apk()
        {
            ConfigureUrpUltraPipeline();
            string scenePath = EnsureMainScene();
            ConfigureAndroidArm64Settings();

            string outDir = Path.Combine("build", "Android");
            Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "TehranCrimesUnity-v1.0.0-arm64-v8a.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Unity Android ARM64 APK build failed: " + report.summary.result);

            Debug.Log("Successfully built Unity URP ARM64 APK at: " + apkPath);
        }

        private static void ConfigureUrpUltraPipeline()
        {
            Directory.CreateDirectory("Assets/Settings");
            string rendererPath = "Assets/Settings/TehranURP_Renderer.asset";
            string pipelinePath = "Assets/Settings/TehranURP_UltraAsset.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.supportsHDR = true;
                urpAsset.msaaSampleCount = 2;
                urpAsset.shadowDistance = 240f;
                var so = new SerializedObject(urpAsset);
                var casc = so.FindProperty("m_ShadowCascadeCount");
                if (casc != null) casc.intValue = 4;
                var mainShadow = so.FindProperty("m_MainLightShadowmapResolution");
                if (mainShadow != null) mainShadow.intValue = 2048;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(urpAsset, pipelinePath);
            }
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
        }

        private static string EnsureMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            string scenePath = "Assets/Scenes/TehranMain.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var gm = new GameObject("TehranGameManager");
            gm.AddComponent<TehranGameManager>();
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            return scenePath;
        }

        private static void ConfigureAndroidArm64Settings()
        {
            PlayerSettings.companyName = "TehranCrimes";
            PlayerSettings.productName = "Tehran Crimes Unity LAC";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.tehrancrimes.unitylac");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;

            // IL2CPP + 64-bit arm64-v8a!
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/app_icon.png");
            if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        }
    }
}
#endif
