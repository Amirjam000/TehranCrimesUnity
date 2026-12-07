using System.Collections.Generic;
using UnityEngine;
using TehranCrimes.Core;

namespace TehranCrimes.Vehicles
{
    public interface IVehicleBase
    {
        VehicleSpec Spec { get; }
        VehicleTuningData Tuning { get; }
        Transform TransformRef { get; }
        bool IsPlayerDriving { get; set; }
        float Hp { get; set; }
        float MaxHp { get; }
        float SpeedKmh { get; }
        void ApplyTuning(VehicleTuningData t);
        void DriveStep(float throttle, float steer, float altInput, bool handbrake, bool boost, float dt);
    }

    /// <summary>
    /// Real Unity WheelCollider + Rigidbody Suspension Physics for all 8 Sculpted Iranian Cars!
    /// Features Pacejka drifting, nitro thrust + flames, headlight spotlights, underbody neon & tuning.
    /// </summary>
    public class IranianCarController : MonoBehaviour, IVehicleBase
    {
        public VehicleSpec Spec { get; private set; }
        public VehicleTuningData Tuning { get; private set; }
        public Transform TransformRef => transform;
        public bool IsPlayerDriving { get; set; }
        public bool IsAiTraffic;
        public float Hp { get; set; }
        public float MaxHp { get; private set; }
        public float SpeedKmh => _rb != null ? _rb.velocity.magnitude * 3.6f : 0f;

        private Rigidbody _rb;
        private GameObject _modelRoot;
        private GameObject _spoilerObj;
        private Light _neonLight;
        private GameObject _neonStrip;
        private readonly List<GameObject> _nitroFlames = new List<GameObject>();
        private readonly WheelCollider[] _wheels = new WheelCollider[4];
        private readonly Transform[] _wheelVisuals = new Transform[4];
        private ParticleSystem _driftSmoke;

        public void Setup(VehicleSpec spec, Vector3 pos, float yawDeg, bool useSavedTuning = true)
        {
            Spec = spec;
            Tuning = useSavedTuning ? GameCatalog.GetTuning(spec.Id) : new VehicleTuningData { VehicleId = spec.Id, PaintHex = spec.DefaultColorHex };

            transform.position = pos + new Vector3(0f, 0.85f, 0f);
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = spec.Id == "nissan_blue" ? 1950f : 1380f;
            _rb.drag = 0.08f;
            _rb.angularDrag = 0.6f;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0f);

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(1.88f, 1.12f, 4.25f);

            var G = UltraGraphicsManager.Instance;
            var modelPrefab = Resources.Load<GameObject>(spec.ModelResource);
            if (modelPrefab != null)
            {
                _modelRoot = Instantiate(modelPrefab, transform);
                _modelRoot.transform.localPosition = Vector3.zero;
                _modelRoot.transform.localRotation = Quaternion.identity;
            }

            // 4 Real Unity WheelColliders + High-Poly Alloy Wheels!
            var wheelPrefab = Resources.Load<GameObject>("Models/wheel_sport");
            Vector3[] wPos =
            {
                new Vector3(-spec.WheelX, 0.42f, spec.WheelFrontZ),
                new Vector3( spec.WheelX, 0.42f, spec.WheelFrontZ),
                new Vector3(-spec.WheelX, 0.42f, spec.WheelRearZ),
                new Vector3( spec.WheelX, 0.42f, spec.WheelRearZ)
            };

            for (int i = 0; i < 4; i++)
            {
                var wcGo = new GameObject("WheelCol_" + i);
                wcGo.transform.SetParent(transform, false);
                wcGo.transform.localPosition = wPos[i];
                var wc = wcGo.AddComponent<WheelCollider>();
                wc.radius = 0.40f;
                wc.suspensionDistance = 0.28f;
                wc.suspensionSpring = new JointSpring { spring = 32000f, damper = 4200f, targetPosition = 0.45f };
                wc.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.4f, extremumValue = 1.4f, asymptoteSlip = 0.8f, asymptoteValue = 0.9f, stiffness = 1.6f };
                wc.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.25f, extremumValue = 1.35f, asymptoteSlip = 0.5f, asymptoteValue = 0.85f, stiffness = 1.85f };
                _wheels[i] = wc;

                var vis = new GameObject("WheelVis_" + i).transform;
                vis.SetParent(transform, false);
                vis.localPosition = wPos[i];
                if (wheelPrefab != null)
                {
                    var wMesh = Instantiate(wheelPrefab, vis);
                    wMesh.transform.localPosition = Vector3.zero;
                    if (wPos[i].x < 0) wMesh.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                    G.UpgradeImportedMaterials(wMesh);
                }
                _wheelVisuals[i] = vis;
            }

            // Real SpotLight Headlights
            foreach (float sx in new[] { -0.62f, 0.62f })
            {
                var hl = new GameObject("Headlight").AddComponent<Light>();
                hl.transform.SetParent(transform, false);
                hl.transform.localPosition = new Vector3(sx, 0.78f, 2.28f);
                hl.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                hl.type = LightType.Spot;
                hl.color = new Color(1.0f, 0.96f, 0.84f);
                hl.intensity = 28f;
                hl.range = 42f;
                hl.spotAngle = 44f;
            }

            // Underbody Neon Glow + PointLight
            _neonLight = new GameObject("UnderbodyNeon").AddComponent<Light>();
            _neonLight.transform.SetParent(transform, false);
            _neonLight.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            _neonLight.type = LightType.Point;
            _neonLight.range = 7.5f;
            _neonLight.intensity = 10f;
            _neonLight.enabled = false;

            _neonStrip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(_neonStrip.GetComponent<Collider>());
            _neonStrip.transform.SetParent(transform, false);
            _neonStrip.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            _neonStrip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _neonStrip.transform.localScale = new Vector3(1.85f, 3.7f, 1f);
            _neonStrip.SetActive(false);

            // Carbon GT Spoiler
            var spPrefab = Resources.Load<GameObject>("Models/tuning_spoiler");
            if (spPrefab != null)
            {
                _spoilerObj = Instantiate(spPrefab, transform);
                _spoilerObj.transform.localPosition = new Vector3(0f, 0.96f, -1.94f);
                G.UpgradeImportedMaterials(_spoilerObj);
                _spoilerObj.SetActive(false);
            }

            // Dual Nitro Exhaust Flames
            var flameMat = G.CreateEmissiveMat(new Color(0f, 0.88f, 1f), 5.0f);
            foreach (float sx in new[] { -0.45f, 0.45f })
            {
                var fl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(fl.GetComponent<Collider>());
                fl.transform.SetParent(transform, false);
                fl.transform.localPosition = new Vector3(sx, 0.36f, -2.75f);
                fl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                fl.transform.localScale = new Vector3(0.24f, 0.65f, 0.24f);
                fl.GetComponent<Renderer>().sharedMaterial = flameMat;
                fl.SetActive(false);
                _nitroFlames.Add(fl);
            }

            // Drift Tire Smoke Particles
            var smGo = new GameObject("DriftSmoke");
            smGo.transform.SetParent(transform, false);
            smGo.transform.localPosition = new Vector3(0f, 0.25f, spec.WheelRearZ);
            _driftSmoke = smGo.AddComponent<ParticleSystem>();
            var main = _driftSmoke.main;
            main.startLifetime = 0.65f;
            main.startSpeed = 1.5f;
            main.startSize = 0.9f;
            main.startColor = new Color(0.82f, 0.84f, 0.88f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = _driftSmoke.emission;
            em.rateOverTime = 0f;
            smGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = G.CreateSolidMat(new Color(0.85f, 0.85f, 0.88f), 0f, 0.1f);

            ApplyTuning(Tuning);
            Hp = MaxHp;
        }

        public void ApplyTuning(VehicleTuningData t)
        {
            Tuning = t;
            MaxHp = Spec.BaseHp * (1f + (t.Armor - 1) * 0.28f);
            Hp = Mathf.Clamp(Hp <= 0 ? MaxHp : Hp, 1f, MaxHp);

            var G = UltraGraphicsManager.Instance;
            if (_modelRoot != null)
                G.UpgradeImportedMaterials(_modelRoot, GameCatalog.Hex(t.PaintHex));

            bool hasNeon = !string.IsNullOrEmpty(t.NeonHex) && t.NeonHex != "none";
            _neonLight.enabled = hasNeon;
            _neonStrip.SetActive(hasNeon);
            if (hasNeon)
            {
                Color nc = GameCatalog.Hex(t.NeonHex);
                _neonLight.color = nc;
                _neonStrip.GetComponent<Renderer>().sharedMaterial = G.CreateEmissiveMat(nc, 3.0f);
            }

            if (_spoilerObj != null) _spoilerObj.SetActive(t.Spoiler);

            for (int i = 0; i < 4; i++)
            {
                _wheels[i].suspensionDistance = 0.18f + t.Suspension * 0.045f;
                var sf = _wheels[i].sidewaysFriction;
                sf.stiffness = 1.6f + t.Brakes * 0.25f;
                _wheels[i].sidewaysFriction = sf;
            }
        }

        public void DriveStep(float throttle, float steer, float altInput, bool handbrake, bool boost, float dt)
        {
            float engMult = 1f + (Tuning.Engine - 1) * 0.16f;
            float maxSpd = Spec.MaxSpeed * engMult * (boost ? 1.35f : 1f);
            float spd = _rb.velocity.magnitude;

            float maxSteer = Mathf.Lerp(34f, 15f, Mathf.Clamp01(spd / 55f));
            _wheels[0].steerAngle = Mathf.Lerp(_wheels[0].steerAngle, steer * maxSteer, dt * 8f);
            _wheels[1].steerAngle = _wheels[0].steerAngle;

            float torque = spd < maxSpd ? throttle * Spec.MotorTorque * engMult * (boost ? 1.55f : 1f) : 0f;
            _wheels[2].motorTorque = torque;
            _wheels[3].motorTorque = torque;

            float brakeTorque = handbrake ? (3200f * (1f + (Tuning.Brakes - 1) * 0.2f)) : (Mathf.Abs(throttle) < 0.05f ? 320f : 0f);
            for (int i = 0; i < 4; i++) _wheels[i].brakeTorque = (handbrake && i < 2) ? 0f : brakeTorque;

            // Dynamic Rear Drift Grip & Tire Smoke!
            for (int i = 2; i < 4; i++)
            {
                var sf = _wheels[i].sidewaysFriction;
                sf.stiffness = handbrake ? 0.65f : (1.6f + Tuning.Brakes * 0.25f);
                _wheels[i].sidewaysFriction = sf;
            }
            var em = _driftSmoke.emission;
            em.rateOverTime = (handbrake && spd > 10f) ? 35f : 0f;

            // Nitro Boost Force + Exhaust Flames
            bool flameOn = boost && throttle > 0.1f;
            if (flameOn)
                _rb.AddForce(transform.forward * (_rb.mass * (11f + Tuning.Turbo * 2.8f)), ForceMode.Force);
            foreach (var fl in _nitroFlames)
            {
                fl.SetActive(flameOn);
                if (flameOn) fl.transform.localScale = new Vector3(0.24f, Random.Range(0.55f, 1.05f), 0.24f);
            }

            // Auto-upright if car rolls over
            if (transform.up.y < 0.25f && spd < 3f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, transform.eulerAngles.y, 0), dt * 3f);

            SyncWheelVisuals();
        }

        private void FixedUpdate()
        {
            if (IsPlayerDriving) return;
            if (IsAiTraffic)
            {
                float spd = _rb.velocity.magnitude;
                _wheels[0].steerAngle = 0f; _wheels[1].steerAngle = 0f;
                _wheels[2].motorTorque = spd < 18f ? 900f : 0f;
                _wheels[3].motorTorque = _wheels[2].motorTorque;
                for (int i = 0; i < 4; i++) _wheels[i].brakeTorque = 0f;
                if (Mathf.Abs(transform.position.x) > GameCatalog.WorldHalf - 80f)
                    transform.position = new Vector3(-Mathf.Sign(transform.position.x) * (GameCatalog.WorldHalf - 120f), transform.position.y, transform.position.z);
                if (Mathf.Abs(transform.position.z) > GameCatalog.WorldHalf - 80f)
                    transform.position = new Vector3(transform.position.x, transform.position.y, -Mathf.Sign(transform.position.z) * (GameCatalog.WorldHalf - 120f));
            }
            else
            {
                for (int i = 0; i < 4; i++) { _wheels[i].motorTorque = 0f; _wheels[i].brakeTorque = 600f; }
                foreach (var fl in _nitroFlames) fl.SetActive(false);
            }
            SyncWheelVisuals();
        }

        private void SyncWheelVisuals()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_wheels[i] == null || _wheelVisuals[i] == null) continue;
                _wheels[i].GetWorldPose(out Vector3 p, out Quaternion q);
                _wheelVisuals[i].position = p;
                _wheelVisuals[i].rotation = q;
            }
        }
    }
}
