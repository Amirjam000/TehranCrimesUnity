using UnityEngine;

namespace TehranCrimes.Core
{
    /// <summary>
    /// 100% Offline Procedural Unity Audio Engine for Engine RPM, Helicopter Rotors,
    /// Cessna Prop, Punches, Gunshots, Explosions, Iranian Horn & Upgrade Chimes.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }
        public bool Muted;

        private AudioSource _sfx;
        private AudioSource _engine;
        private float _engineFreq;
        private float _engineVol;
        private VehicleCategory _engineCat = VehicleCategory.Car;
        private double _phase;

        private void Awake()
        {
            Instance = this;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;

            _engine = gameObject.AddComponent<AudioSource>();
            _engine.loop = true;
            _engine.clip = CreateToneLoop();
            _engine.volume = 0f;
            _engine.Play();
        }

        private AudioClip CreateToneLoop()
        {
            int sr = 22050;
            float[] data = new float[sr];
            for (int i = 0; i < sr; i++)
            {
                float t = (float)i / sr;
                float saw = ((t * 60f) % 1f) * 2f - 1f;
                float sin = Mathf.Sin(t * 60f * Mathf.PI * 2f);
                data[i] = saw * 0.45f + sin * 0.55f;
            }
            var clip = AudioClip.Create("EngineLoop", sr, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void UpdateEngine(VehicleCategory? cat, float speedNorm, bool boosting)
        {
            if (Muted || !cat.HasValue)
            {
                _engine.volume = Mathf.Lerp(_engine.volume, 0f, Time.deltaTime * 8f);
                return;
            }
            _engineCat = cat.Value;
            float s = Mathf.Clamp(speedNorm, 0f, 1.4f);
            float pitch = _engineCat == VehicleCategory.Bike ? (1.4f + s * 2.2f)
                        : _engineCat == VehicleCategory.Helicopter ? (0.42f + s * 0.35f)
                        : _engineCat == VehicleCategory.Plane ? (1.1f + s * 1.4f)
                        : (0.85f + s * 1.65f);
            if (boosting) pitch *= 1.28f;
            _engine.pitch = Mathf.Lerp(_engine.pitch, pitch, Time.deltaTime * 6f);
            _engine.volume = Mathf.Lerp(_engine.volume, boosting ? 0.24f : 0.16f, Time.deltaTime * 6f);
        }

        private void PlayBurst(float dur, float f1, float f2, float noiseMix, float vol)
        {
            if (Muted) return;
            int sr = 22050;
            int n = Mathf.Max(256, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            double ph = 0;
            var rng = new System.Random();
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 1.6f);
                float freq = Mathf.Lerp(f1, f2, t);
                ph += freq / sr;
                float tone = Mathf.Sin((float)(ph * System.Math.PI * 2.0));
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (tone * (1f - noiseMix) + nz * noiseMix) * env * vol;
            }
            var clip = AudioClip.Create("SFX", n, 1, sr, false);
            clip.SetData(data, 0);
            _sfx.PlayOneShot(clip, 1f);
        }

        public void PlayWeapon(string wid)
        {
            if (wid == "fist" || wid == "bat") PlayBurst(0.11f, 200f, 70f, 0.45f, 0.45f);
            else if (wid == "pistol") PlayBurst(0.12f, 340f, 70f, 0.65f, 0.55f);
            else if (wid == "smg") PlayBurst(0.08f, 300f, 110f, 0.60f, 0.42f);
            else if (wid == "ak47") PlayBurst(0.14f, 240f, 60f, 0.68f, 0.58f);
            else if (wid == "shotgun") PlayBurst(0.24f, 150f, 38f, 0.80f, 0.72f);
            else if (wid == "sniper") PlayBurst(0.22f, 440f, 55f, 0.72f, 0.68f);
            else if (wid == "rpg") PlayBurst(0.40f, 175f, 62f, 0.75f, 0.65f);
            else PlayBurst(0.12f, 360f, 220f, 0.20f, 0.35f);
        }

        public void PlayExplosion() => PlayBurst(0.65f, 110f, 26f, 0.84f, 0.85f);
        public void PlayHit() => PlayBurst(0.12f, 165f, 48f, 0.55f, 0.60f);
        public void PlayHorn() => PlayBurst(0.26f, 440f, 440f, 0.08f, 0.40f);
        public void PlayUpgrade() => PlayBurst(0.20f, 520f, 1140f, 0.05f, 0.40f);
        public void PlayGoal() => PlayBurst(0.45f, 440f, 880f, 0.08f, 0.55f);
    }
}
