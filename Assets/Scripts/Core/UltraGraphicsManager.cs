using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TehranCrimes.Core
{
    /// <summary>
    /// Configures AAA-style Unity URP Ultra Graphics:
    /// ACES Filmic Tonemapping, HDR Bloom, Procedural Atmospheric Skybox,
    /// Real-Time Reflection Probes, Soft Cascaded Shadows, Wet/Clearcoat PBR Materials,
    /// Dynamic Day/Sunset/Night Cycle, Nitro Chromatic Aberration & Rain Particles.
    /// </summary>
    public class UltraGraphicsManager : MonoBehaviour
    {
        public static UltraGraphicsManager Instance { get; private set; }

        public Light SunLight;
        public Volume PostVolume;
        public ReflectionProbe DynamicProbe;
        public ParticleSystem RainSystem;
        public string CurrentTimeOfDay = "sunset";

        private Bloom _bloom;
        private ColorAdjustments _colorAdj;
        private ChromaticAberration _chroma;
        private Material _skyMat;
        private readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();
        private Shader _litShader;

        private void Awake()
        {
            Instance = this;
            var keepMat = Resources.Load<Material>("ShaderKeep/URP_Lit_Normal_Emissive");
            if (keepMat != null && keepMat.shader != null)
                _litShader = keepMat.shader;
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            SetupGraphicsPipeline();
        }

        private void SetupGraphicsPipeline()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 240f;
            QualitySettings.shadowCascades = 4;

            // Directional Sun with Soft Shadows
            var sunGo = new GameObject("Tehran_Sun_DirectionalLight");
            SunLight = sunGo.AddComponent<Light>();
            SunLight.type = LightType.Directional;
            SunLight.shadows = LightShadows.Soft;
            SunLight.shadowStrength = 0.85f;
            SunLight.shadowBias = 0.05f;
            SunLight.shadowNormalBias = 0.4f;

            // Procedural Atmospheric Skybox
            var keepSky = Resources.Load<Material>("ShaderKeep/Tehran_Skybox_Procedural");
            if (keepSky != null)
            {
                _skyMat = new Material(keepSky);
                RenderSettings.skybox = _skyMat;
            }
            else
            {
                var skyShader = Shader.Find("Skybox/Procedural");
                if (skyShader != null)
                {
                    _skyMat = new Material(skyShader);
                    RenderSettings.skybox = _skyMat;
                }
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            // URP Post-Processing Volume (ACES + Bloom + Vignette + Color Grading + Nitro Chroma)
            var volGo = new GameObject("URP_UltraPostProcess_Volume");
            PostVolume = volGo.AddComponent<Volume>();
            PostVolume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.overrideState = true;
            tonemap.mode.value = TonemappingMode.ACES;

            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.overrideState = true;
            _bloom.threshold.value = 1.15f;
            _bloom.intensity.overrideState = true;
            _bloom.intensity.value = 0.58f;
            _bloom.scatter.overrideState = true;
            _bloom.scatter.value = 0.65f;

            _colorAdj = profile.Add<ColorAdjustments>(true);
            _colorAdj.postExposure.overrideState = true;
            _colorAdj.postExposure.value = 0.12f;
            _colorAdj.contrast.overrideState = true;
            _colorAdj.contrast.value = 15f;
            _colorAdj.saturation.overrideState = true;
            _colorAdj.saturation.value = 16f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.22f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.36f;

            _chroma = profile.Add<ChromaticAberration>(true);
            _chroma.intensity.overrideState = true;
            _chroma.intensity.value = 0f;

            PostVolume.profile = profile;

            // Real-Time Sky/City Reflection Probe for Mirror-Glossy Car Paint!
            var probeGo = new GameObject("Tehran_Realtime_ReflectionProbe");
            probeGo.transform.position = new Vector3(0f, 12f, 120f);
            DynamicProbe = probeGo.AddComponent<ReflectionProbe>();
            DynamicProbe.mode = ReflectionProbeMode.Realtime;
            DynamicProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            DynamicProbe.size = new Vector3(3600f, 900f, 3600f);
            DynamicProbe.resolution = 256;
            DynamicProbe.intensity = 1.15f;

            BuildRainParticles();
            SetTimeOfDay("sunset");
        }

        private void BuildRainParticles()
        {
            var rGo = new GameObject("Tehran_Rain_FX");
            RainSystem = rGo.AddComponent<ParticleSystem>();
            var main = RainSystem.main;
            main.startLifetime = 1.3f;
            main.startSpeed = 48f;
            main.startSize = 0.14f;
            main.maxParticles = 1400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.72f, 0.86f, 1f, 0.55f);

            var em = RainSystem.emission;
            em.rateOverTime = 750f;
            var shape = RainSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(95f, 1f, 95f);
            rGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var rend = rGo.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 6.5f;
            rend.material = CreateEmissiveMat(new Color(0.7f, 0.85f, 1f), 0.6f);
            RainSystem.Stop();
            rGo.SetActive(false);
        }

        public void SetRain(bool active)
        {
            if (RainSystem == null) return;
            RainSystem.gameObject.SetActive(active);
            if (active) RainSystem.Play(); else RainSystem.Stop();
        }

        public void SetNitroFX(bool boosting)
        {
            if (_chroma != null)
                _chroma.intensity.value = Mathf.Lerp(_chroma.intensity.value, boosting ? 0.35f : 0f, Time.deltaTime * 8f);
        }

        public void FollowCamera(Vector3 camPos)
        {
            if (RainSystem != null && RainSystem.gameObject.activeSelf)
                RainSystem.transform.position = camPos + new Vector3(0f, 38f, 0f);
        }

        public void SetTimeOfDay(string tod)
        {
            CurrentTimeOfDay = tod;
            if (tod == "day")
            {
                SunLight.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
                SunLight.color = new Color(1.0f, 0.97f, 0.91f);
                SunLight.intensity = 1.45f;
                RenderSettings.ambientLight = new Color(0.45f, 0.54f, 0.68f);
                RenderSettings.fogColor = new Color(0.64f, 0.80f, 0.96f);
                RenderSettings.fogDensity = 0.00042f;
                if (_skyMat != null)
                {
                    _skyMat.SetFloat("_AtmosphereThickness", 0.95f);
                    _skyMat.SetColor("_SkyTint", new Color(0.38f, 0.64f, 0.96f));
                    _skyMat.SetColor("_GroundColor", new Color(0.32f, 0.34f, 0.38f));
                    _skyMat.SetFloat("_Exposure", 1.25f);
                }
            }
            else if (tod == "night")
            {
                SunLight.transform.rotation = Quaternion.Euler(35f, -45f, 0f);
                SunLight.color = new Color(0.42f, 0.58f, 1.0f);
                SunLight.intensity = 0.55f;
                RenderSettings.ambientLight = new Color(0.14f, 0.18f, 0.32f);
                RenderSettings.fogColor = new Color(0.05f, 0.08f, 0.17f);
                RenderSettings.fogDensity = 0.00072f;
                if (_skyMat != null)
                {
                    _skyMat.SetFloat("_AtmosphereThickness", 0.35f);
                    _skyMat.SetColor("_SkyTint", new Color(0.05f, 0.08f, 0.20f));
                    _skyMat.SetColor("_GroundColor", new Color(0.03f, 0.04f, 0.08f));
                    _skyMat.SetFloat("_Exposure", 0.42f);
                }
            }
            else
            {
                // Iconic Golden-Magenta Tehran Sunset!
                SunLight.transform.rotation = Quaternion.Euler(19f, 42f, 0f);
                SunLight.color = new Color(1.0f, 0.72f, 0.44f);
                SunLight.intensity = 1.32f;
                RenderSettings.ambientLight = new Color(0.42f, 0.34f, 0.48f);
                RenderSettings.fogColor = new Color(0.56f, 0.34f, 0.38f);
                RenderSettings.fogDensity = 0.00048f;
                if (_skyMat != null)
                {
                    _skyMat.SetFloat("_AtmosphereThickness", 1.55f);
                    _skyMat.SetColor("_SkyTint", new Color(0.86f, 0.42f, 0.34f));
                    _skyMat.SetColor("_GroundColor", new Color(0.18f, 0.16f, 0.22f));
                    _skyMat.SetFloat("_Exposure", 1.15f);
                }
            }
            DynamicGI.UpdateEnvironment();
            if (DynamicProbe != null) DynamicProbe.RenderProbe();
        }

        public Material CreatePbrMat(string texRes, string normRes = null, string emisRes = null, Vector2? tiling = null, float metallic = 0.05f, float smoothness = 0.28f, float bumpScale = 0.45f)
        {
            string key = $"{texRes}|{normRes}|{emisRes}|{tiling}|{metallic}|{smoothness}";
            if (_matCache.TryGetValue(key, out Material cached)) return cached;

            var m = new Material(_litShader);
            var tex = Resources.Load<Texture2D>("Textures/" + texRes);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 8;
                m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
            }
            if (!string.IsNullOrEmpty(normRes))
            {
                var nt = Resources.Load<Texture2D>("Textures/" + normRes);
                if (nt != null)
                {
                    nt.wrapMode = TextureWrapMode.Repeat;
                    m.EnableKeyword("_NORMALMAP");
                    m.SetTexture("_BumpMap", nt);
                    m.SetFloat("_BumpScale", bumpScale);
                }
            }
            if (!string.IsNullOrEmpty(emisRes))
            {
                var et = Resources.Load<Texture2D>("Textures/" + emisRes);
                if (et != null)
                {
                    et.wrapMode = TextureWrapMode.Repeat;
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", et);
                    m.SetColor("_EmissionColor", Color.white * 1.45f);
                }
            }
            if (tiling.HasValue)
            {
                m.SetTextureScale("_BaseMap", tiling.Value);
                m.mainTextureScale = tiling.Value;
                if (!string.IsNullOrEmpty(normRes)) m.SetTextureScale("_BumpMap", tiling.Value);
                if (!string.IsNullOrEmpty(emisRes)) m.SetTextureScale("_EmissionMap", tiling.Value);
            }
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            _matCache[key] = m;
            return m;
        }

        public Material CreateCarPaintMat(Color col)
        {
            var m = new Material(_litShader);
            m.SetColor("_BaseColor", col);
            m.color = col;
            m.SetFloat("_Metallic", 0.72f);
            m.SetFloat("_Smoothness", 0.88f); // Mirror clearcoat glossy reflections!
            return m;
        }

        public Material CreateSolidMat(Color col, float metallic = 0.1f, float smoothness = 0.35f)
        {
            var m = new Material(_litShader);
            m.SetColor("_BaseColor", col);
            m.color = col;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        public Material CreateEmissiveMat(Color col, float hdrIntensity = 2.6f)
        {
            var m = new Material(_litShader);
            m.SetColor("_BaseColor", col);
            m.color = col;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * hdrIntensity);
            m.SetFloat("_Smoothness", 0.6f);
            return m;
        }

        public void UpgradeImportedMaterials(GameObject root, Color? overridePaint = null)
        {
            var rends = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                var mats = r.sharedMaterials;
                var next = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var old = mats[i];
                    string n = old != null ? old.name.ToLowerInvariant() : "";
                    if (n.Contains("paint"))
                        next[i] = CreateCarPaintMat(overridePaint ?? (old != null ? old.color : Color.white));
                    else if (n.Contains("glass"))
                        next[i] = CreateSolidMat(new Color(0.05f, 0.10f, 0.16f), 0.90f, 0.96f);
                    else if (n.Contains("chrome") || n.Contains("alloy"))
                        next[i] = CreateSolidMat(new Color(0.88f, 0.90f, 0.94f), 0.95f, 0.92f);
                    else if (n.Contains("headlight"))
                        next[i] = CreateEmissiveMat(new Color(1.0f, 0.96f, 0.82f), 3.4f);
                    else if (n.Contains("taillight"))
                        next[i] = CreateEmissiveMat(new Color(1.0f, 0.08f, 0.12f), 3.2f);
                    else if (n.Contains("sirenred"))
                        next[i] = CreateEmissiveMat(new Color(1.0f, 0.08f, 0.16f), 4.0f);
                    else if (n.Contains("sirenblue"))
                        next[i] = CreateEmissiveMat(new Color(0.08f, 0.50f, 1.0f), 4.0f);
                    else if (n.Contains("neoncyan") || n.Contains("stripe") || n.Contains("turquoise"))
                        next[i] = CreateEmissiveMat(new Color(0.02f, 0.88f, 0.98f), 2.4f);
                    else if (n.Contains("neongold") || n.Contains("taxisign"))
                        next[i] = CreateEmissiveMat(new Color(1.0f, 0.80f, 0.20f), 2.6f);
                    else if (n.Contains("neonpink"))
                        next[i] = CreateEmissiveMat(new Color(1.0f, 0.16f, 0.56f), 2.8f);
                    else if (n.Contains("marble"))
                        next[i] = CreatePbrMat("azadi_marble", "azadi_marble_n", null, new Vector2(4, 4), 0.06f, 0.42f, 0.5f);
                    else if (n.Contains("tire"))
                        next[i] = CreateSolidMat(new Color(0.09f, 0.10f, 0.11f), 0.05f, 0.15f);
                    else
                        next[i] = CreateSolidMat(old != null ? old.color : Color.gray, 0.2f, 0.4f);
                }
                r.sharedMaterials = next;
            }
        }
    }
}
