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
    /// Configures Normal Maps & Icon importers, creates URP Ultra-Graphics Pipeline Asset,
    /// preserves URP Lit + Procedural Skybox shaders from stripping, generates TehranMain.unity,
    /// configures IL2CPP + arm64-v8a Android settings, and builds the signed APK!
    /// </summary>
    public static class AndroidAutoBuild
    {
        [MenuItem("Tehran Crimes/Setup URP Scene & Build ARM64 APK")]
        public static void BuildArm64Apk()
        {
            ConfigureTextureImporters();
            ConfigureUrpUltraPipeline();
            EnsureShadersIncluded(out Material litKeepMat, out Material skyKeepMat);
            string scenePath = EnsureMainScene(litKeepMat, skyKeepMat);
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

            Debug.Log("Successfully built Unity URP ARM64 APK at: " + apkPath + " (" + report.summary.totalSize + " bytes)");
        }

        private static void ConfigureTextureImporters()
        {
            string texDir = "Assets/Resources/Textures";
            if (!Directory.Exists(texDir)) return;

            foreach (string file in Directory.GetFiles(texDir, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (assetPath.EndsWith("_n.png", StringComparison.OrdinalIgnoreCase))
                {
                    if (importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.wrapMode = TextureWrapMode.Repeat;
                        changed = true;
                    }
                }
                else if (assetPath.EndsWith("app_icon.png", StringComparison.OrdinalIgnoreCase))
                {
                    if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                    {
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.mipmapEnabled = false;
                        changed = true;
                    }
                }
                else if (importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }

                if (changed) importer.SaveAndReimport();
            }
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

        private static void EnsureShadersIncluded(out Material litKeepMat, out Material skyKeepMat)
        {
            Directory.CreateDirectory("Assets/Resources/ShaderKeep");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader skyProc = Shader.Find("Skybox/Procedural");

            // Add critical runtime shaders to AlwaysIncludedShaders so IL2CPP/URP never strips them
            var graphicsSettingsObj = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettingsObj != null && graphicsSettingsObj.Length > 0)
            {
                var so = new SerializedObject(graphicsSettingsObj[0]);
                var arrayProp = so.FindProperty("m_AlwaysIncludedShaders");
                if (arrayProp != null && arrayProp.isArray)
                {
                    AddAlwaysIncludedShader(arrayProp, urpLit);
                    AddAlwaysIncludedShader(arrayProp, skyProc);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            string litPath = "Assets/Resources/ShaderKeep/URP_Lit_Normal_Emissive.mat";
            litKeepMat = AssetDatabase.LoadAssetAtPath<Material>(litPath);
            if (litKeepMat == null && urpLit != null)
            {
                litKeepMat = new Material(urpLit);
                litKeepMat.EnableKeyword("_NORMALMAP");
                litKeepMat.EnableKeyword("_EMISSION");
                litKeepMat.SetColor("_EmissionColor", Color.black);
                var sampleNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/asphalt_tehran_n.png");
                if (sampleNorm != null) litKeepMat.SetTexture("_BumpMap", sampleNorm);
                AssetDatabase.CreateAsset(litKeepMat, litPath);
            }

            string skyPath = "Assets/Resources/ShaderKeep/Tehran_Skybox_Procedural.mat";
            skyKeepMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyKeepMat == null && skyProc != null)
            {
                skyKeepMat = new Material(skyProc);
                AssetDatabase.CreateAsset(skyKeepMat, skyPath);
            }

            AssetDatabase.SaveAssets();
        }

        private static void AddAlwaysIncludedShader(SerializedProperty arrayProp, Shader shader)
        {
            if (shader == null) return;
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return;
            }
            int idx = arrayProp.arraySize;
            arrayProp.InsertArrayElementAtIndex(idx);
            arrayProp.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
        }

        private static string EnsureMainScene(Material litKeepMat, Material skyKeepMat)
        {
            Directory.CreateDirectory("Assets/Scenes");
            string scenePath = "Assets/Scenes/TehranMain.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (skyKeepMat != null) RenderSettings.skybox = skyKeepMat;

            var gm = new GameObject("TehranGameManager");
            gm.AddComponent<TehranGameManager>();

            // Hidden shader reference cube under terrain guarantees URP Lit + Normal + Emission variants compile into APK
            if (litKeepMat != null)
            {
                var keeper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                keeper.name = "ShaderVariantKeeper";
                keeper.transform.position = new Vector3(0f, -150f, 0f);
                keeper.transform.localScale = Vector3.one * 0.1f;
                UnityEngine.Object.DestroyImmediate(keeper.GetComponent<Collider>());
                keeper.GetComponent<Renderer>().sharedMaterial = litKeepMat;
            }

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
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel33;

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
