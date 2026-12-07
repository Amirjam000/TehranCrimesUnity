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
    /// preserves required URP Lit variants + Procedural Skybox via scene materials (fast build!),
    /// generates TehranMain.unity, configures IL2CPP + arm64-v8a Android settings, and builds the APK!
    /// </summary>
    public static class AndroidAutoBuild
    {
        [MenuItem("Tehran Crimes/Setup URP Scene & Build ARM64 APK")]
        public static void BuildArm64Apk()
        {
            ConfigureTextureImporters();
            ConfigureUrpUltraPipeline();
            Material[] keepMats = EnsureMaterialsIncluded(out Material skyKeepMat);
            string scenePath = EnsureMainScene(keepMats, skyKeepMat);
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

        private static Material[] EnsureMaterialsIncluded(out Material skyKeepMat)
        {
            Directory.CreateDirectory("Assets/Resources/ShaderKeep");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader skyProc = Shader.Find("Skybox/Procedural");
            var sampleNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/asphalt_tehran_n.png");

            // Reference only the exact 4 URP/Lit keyword combinations used at runtime (never AlwaysIncludedShaders for URP/Lit!)
            Material mSolid = CreateOrLoadMat("Assets/Resources/ShaderKeep/URP_Lit_Solid.mat", urpLit, false, false, null);
            Material mNormal = CreateOrLoadMat("Assets/Resources/ShaderKeep/URP_Lit_Normal.mat", urpLit, true, false, sampleNorm);
            Material mEmis = CreateOrLoadMat("Assets/Resources/ShaderKeep/URP_Lit_Emissive.mat", urpLit, false, true, null);
            Material mNormEmis = CreateOrLoadMat("Assets/Resources/ShaderKeep/URP_Lit_Normal_Emissive.mat", urpLit, true, true, sampleNorm);

            string skyPath = "Assets/Resources/ShaderKeep/Tehran_Skybox_Procedural.mat";
            skyKeepMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyKeepMat == null && skyProc != null)
            {
                skyKeepMat = new Material(skyProc);
                AssetDatabase.CreateAsset(skyKeepMat, skyPath);
            }

            AssetDatabase.SaveAssets();
            return new[] { mSolid, mNormal, mEmis, mNormEmis };
        }

        private static Material CreateOrLoadMat(string path, Shader shader, bool normalMap, bool emission, Texture2D normTex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null || shader == null) return m;
            m = new Material(shader);
            if (normalMap)
            {
                m.EnableKeyword("_NORMALMAP");
                if (normTex != null) m.SetTexture("_BumpMap", normTex);
            }
            if (emission)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static string EnsureMainScene(Material[] keepMats, Material skyKeepMat)
        {
            Directory.CreateDirectory("Assets/Scenes");
            string scenePath = "Assets/Scenes/TehranMain.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (skyKeepMat != null) RenderSettings.skybox = skyKeepMat;

            var gm = new GameObject("TehranGameManager");
            gm.AddComponent<TehranGameManager>();

            // Hidden tiny reference cubes under terrain keep ONLY our 4 URP/Lit shader variants in APK (fast build!)
            if (keepMats != null)
            {
                for (int i = 0; i < keepMats.Length; i++)
                {
                    if (keepMats[i] == null) continue;
                    var keeper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    keeper.name = "ShaderVariantKeeper_" + i;
                    keeper.transform.position = new Vector3(i * 2f, -150f, 0f);
                    keeper.transform.localScale = Vector3.one * 0.1f;
                    UnityEngine.Object.DestroyImmediate(keeper.GetComponent<Collider>());
                    keeper.GetComponent<Renderer>().sharedMaterial = keepMats[i];
                }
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
