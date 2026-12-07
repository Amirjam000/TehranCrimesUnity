using System.Collections.Generic;
using UnityEngine;
using TehranCrimes.Core;

namespace TehranCrimes.Vehicles
{
    /// <summary>
    /// Handles Motorcycles (Honda 125, R1000, Dirt Cross with banking & wheelies),
    /// Bell-412 Helicopter (VTOL rotors + searchlight + rockets) and
    /// Cessna 172 Small Airplane (runway takeoff + aerodynamic banking flight).
    /// </summary>
    public class SpecialVehicleController : MonoBehaviour, IVehicleBase
    {
        public VehicleSpec Spec { get; private set; }
        public VehicleTuningData Tuning { get; private set; }
        public Transform TransformRef => transform;
        public bool IsPlayerDriving { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; private set; }
        public float SpeedKmh => Mathf.Abs(_speed) * 3.6f;

        private CharacterController _cc;
        private Transform _visualPivot;
        private GameObject _modelRoot;
        private Transform _mainRotor;
        private Transform _tailRotor;
        private Transform _propeller;
        private Light _neonLight;
        private GameObject _nitroFlame;
        private readonly List<Transform> _wheels = new List<Transform>();

        private float _speed;
        private float _vy;
        private float _rotorRpm;
        private float _pitch;
        private float _roll;

        public void Setup(VehicleSpec spec, Vector3 pos, float yawDeg)
        {
            Spec = spec;
            Tuning = GameCatalog.GetTuning(spec.Id);
            transform.position = pos + new Vector3(0f, 0.25f, 0f);
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            _cc = gameObject.AddComponent<CharacterController>();
            if (spec.Category == VehicleCategory.Bike) { _cc.radius = 0.65f; _cc.height = 1.4f; _cc.center = new Vector3(0, 0.72f, 0); }
            else if (spec.Category == VehicleCategory.Helicopter) { _cc.radius = 2.0f; _cc.height = 2.8f; _cc.center = new Vector3(0, 1.45f, 0); }
            else { _cc.radius = 2.6f; _cc.height = 2.4f; _cc.center = new Vector3(0, 1.25f, 0); }

            _visualPivot = new GameObject("VisualPivot").transform;
            _visualPivot.SetParent(transform, false);

            var G = UltraGraphicsManager.Instance;
            var prefab = Resources.Load<GameObject>(spec.ModelResource);
            if (prefab != null)
            {
                _modelRoot = Instantiate(prefab, _visualPivot);
                _modelRoot.transform.localPosition = Vector3.zero;
            }

            if (spec.Category == VehicleCategory.Bike)
            {
                var wp = Resources.Load<GameObject>("Models/wheel_sport");
                foreach (float wz in new[] { 0.96f, -0.94f })
                {
                    var w = new GameObject("BikeWheel").transform;
                    w.SetParent(_visualPivot, false);
                    w.localPosition = new Vector3(0f, 0.42f, wz);
                    if (wp != null)
                    {
                        var wm = Instantiate(wp, w);
                        wm.transform.localScale = new Vector3(0.55f, 1.05f, 1.05f);
                        G.UpgradeImportedMaterials(wm);
                    }
                    _wheels.Add(w);
                }
            }
            else if (spec.Category == VehicleCategory.Helicopter)
            {
                var dark = G.CreateSolidMat(new Color(0.12f, 0.13f, 0.16f), 0.7f, 0.55f);
                _mainRotor = new GameObject("MainRotor").transform;
                _mainRotor.SetParent(_visualPivot, false);
                _mainRotor.localPosition = new Vector3(0f, 2.85f, 0.45f);
                for (int i = 0; i < 4; i++)
                {
                    var bl = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(bl.GetComponent<Collider>());
                    bl.transform.SetParent(_mainRotor, false);
                    bl.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
                    bl.transform.localScale = new Vector3(0.32f, 0.06f, 9.8f);
                    bl.GetComponent<Renderer>().sharedMaterial = dark;
                }
                _tailRotor = new GameObject("TailRotor").transform;
                _tailRotor.SetParent(_visualPivot, false);
                _tailRotor.localPosition = new Vector3(0.36f, 2.72f, -6.5f);
                var yMat = G.CreateEmissiveMat(new Color(1f, 0.85f, 0.15f), 1.8f);
                for (int i = 0; i < 2; i++)
                {
                    var tb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(tb.GetComponent<Collider>());
                    tb.transform.SetParent(_tailRotor, false);
                    tb.transform.localRotation = Quaternion.Euler(i * 90f, 0, 0);
                    tb.transform.localScale = new Vector3(0.08f, 1.85f, 0.22f);
                    tb.GetComponent<Renderer>().sharedMaterial = yMat;
                }
            }
            else if (spec.Category == VehicleCategory.Plane)
            {
                _propeller = new GameObject("Propeller").transform;
                _propeller.SetParent(_visualPivot, false);
                _propeller.localPosition = new Vector3(0f, 1.24f, 4.0f);
                var pb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(pb.GetComponent<Collider>());
                pb.transform.SetParent(_propeller, false);
                pb.transform.localScale = new Vector3(0.18f, 2.4f, 0.07f);
                pb.GetComponent<Renderer>().sharedMaterial = G.CreateSolidMat(new Color(0.14f, 0.15f, 0.18f), 0.7f, 0.6f);
            }

            _neonLight = new GameObject("Neon").AddComponent<Light>();
            _neonLight.transform.SetParent(_visualPivot, false);
            _neonLight.transform.localPosition = new Vector3(0, 0.35f, 0);
            _neonLight.type = LightType.Point;
            _neonLight.range = 6.5f;
            _neonLight.intensity = 9f;
            _neonLight.enabled = false;

            _nitroFlame = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(_nitroFlame.GetComponent<Collider>());
            _nitroFlame.transform.SetParent(_visualPivot, false);
            _nitroFlame.transform.localPosition = new Vector3(0, 0.55f, spec.Category == VehicleCategory.Bike ? -1.65f : -3.8f);
            _nitroFlame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _nitroFlame.transform.localScale = new Vector3(0.28f, 0.7f, 0.28f);
            _nitroFlame.GetComponent<Renderer>().sharedMaterial = G.CreateEmissiveMat(new Color(0f, 0.9f, 1f), 5.0f);
            _nitroFlame.SetActive(false);

            ApplyTuning(Tuning);
            Hp = MaxHp;
        }

        public void ApplyTuning(VehicleTuningData t)
        {
            Tuning = t;
            MaxHp = Spec.BaseHp * (1f + (t.Armor - 1) * 0.28f);
            Hp = Mathf.Clamp(Hp <= 0 ? MaxHp : Hp, 1f, MaxHp);
            if (_modelRoot != null)
                UltraGraphicsManager.Instance.UpgradeImportedMaterials(_modelRoot, GameCatalog.Hex(t.PaintHex));
            bool hasNeon = !string.IsNullOrEmpty(t.NeonHex) && t.NeonHex != "none";
            _neonLight.enabled = hasNeon;
            if (hasNeon) _neonLight.color = GameCatalog.Hex(t.NeonHex);
        }

        public void DriveStep(float throttle, float steer, float altInput, bool handbrake, bool boost, float dt)
        {
            float engMult = 1f + (Tuning.Engine - 1) * 0.16f;
            float maxSpd = Spec.MaxSpeed * engMult * (boost ? 1.35f : 1f);
            bool flame = boost && (Mathf.Abs(throttle) > 0.1f || Spec.Category != VehicleCategory.Bike);

            if (Spec.Category == VehicleCategory.Bike)
            {
                float accel = Spec.MotorTorque * engMult * (boost ? 1.6f : 1f);
                if (Mathf.Abs(throttle) > 0.05f) _speed = Mathf.Clamp(_speed + throttle * accel * dt, -maxSpd * 0.35f, maxSpd);
                else _speed = Mathf.MoveTowards(_speed, 0f, 22f * dt);
                if (handbrake) _speed = Mathf.MoveTowards(_speed, 0f, 52f * dt);

                float sf = Mathf.Clamp01(Mathf.Abs(_speed) / 8f) * (_speed >= -0.2f ? 1f : -1f);
                transform.Rotate(0f, steer * 155f * sf * dt, 0f);
                _vy = _cc.isGrounded ? -1f : (_vy - 26f * dt);
                _cc.Move((transform.forward * _speed + Vector3.up * _vy) * dt);

                _roll = Mathf.Lerp(_roll, -steer * sf * 28f, dt * 9f);
                _pitch = Mathf.Lerp(_pitch, (flame && _speed > 14f) ? -16f : 0f, dt * 8f);
                _visualPivot.localRotation = Quaternion.Euler(_pitch, 0f, _roll);
                foreach (var w in _wheels) w.Rotate(_speed * dt * 130f, 0f, 0f);
            }
            else if (Spec.Category == VehicleCategory.Helicopter)
            {
                _rotorRpm = Mathf.Min(1400f, _rotorRpm + dt * 900f);
                if (_mainRotor != null) _mainRotor.Rotate(0f, _rotorRpm * dt, 0f);
                if (_tailRotor != null) _tailRotor.Rotate(_rotorRpm * 1.6f * dt, 0f, 0f);

                transform.Rotate(0f, steer * 115f * dt, 0f);
                _speed = Mathf.Lerp(_speed, throttle * maxSpd, dt * 3f);
                _vy = Mathf.Lerp(_vy, altInput * 26f * engMult, dt * 4.5f);
                _cc.Move((transform.forward * _speed + Vector3.up * _vy) * dt);
                Vector3 p = transform.position; p.y = Mathf.Clamp(p.y, 0.1f, 390f); transform.position = p;

                _pitch = Mathf.Lerp(_pitch, throttle * 16f, dt * 5f);
                _roll = Mathf.Lerp(_roll, -steer * 18f, dt * 5f);
                _visualPivot.localRotation = Quaternion.Euler(_pitch, 0f, _roll);
            }
            else if (Spec.Category == VehicleCategory.Plane)
            {
                if (throttle > 0.05f) _speed = Mathf.Min(maxSpd, _speed + 38f * engMult * throttle * dt);
                else if (throttle < -0.05f) _speed = Mathf.Max(transform.position.y > 2f ? 22f : -10f, _speed + 44f * throttle * dt);
                else _speed = transform.position.y <= 0.6f ? Mathf.MoveTowards(_speed, 0f, 12f * dt) : Mathf.Max(24f, _speed - 4f * dt);

                if (_propeller != null) _propeller.Rotate(0f, 0f, (420f + Mathf.Abs(_speed) * 35f) * dt);
                bool air = transform.position.y > 0.7f || _speed > 26f;
                transform.Rotate(0f, steer * (air ? 92f : 52f) * dt, 0f);
                if (air)
                {
                    _pitch = Mathf.Lerp(_pitch, altInput * 26f, dt * 4f);
                    _roll = Mathf.Lerp(_roll, -steer * 34f, dt * 4.5f);
                    float lift = Mathf.Sin(_pitch * Mathf.Deg2Rad) * _speed + (_speed > 28f ? 2.4f : -12f);
                    _vy = Mathf.Lerp(_vy, lift, dt * 3.8f);
                }
                else { _pitch = Mathf.Lerp(_pitch, 0f, dt * 5f); _roll = Mathf.Lerp(_roll, 0f, dt * 5f); _vy = -2f; }

                _cc.Move((transform.forward * _speed + Vector3.up * _vy) * dt);
                Vector3 p = transform.position; p.y = Mathf.Clamp(p.y, 0.1f, 440f); transform.position = p;
                _visualPivot.localRotation = Quaternion.Euler(-_pitch, 0f, _roll);
            }

            _nitroFlame.SetActive(flame);
            if (flame) _nitroFlame.transform.localScale = new Vector3(0.28f, Random.Range(0.55f, 1.05f), 0.28f);
        }

        private void Update()
        {
            if (IsPlayerDriving) return;
            if (_rotorRpm > 0f)
            {
                _rotorRpm = Mathf.Max(0f, _rotorRpm - Time.deltaTime * 360f);
                if (_mainRotor != null) _mainRotor.Rotate(0f, _rotorRpm * Time.deltaTime, 0f);
                if (_tailRotor != null) _tailRotor.Rotate(_rotorRpm * 1.5f * Time.deltaTime, 0f, 0f);
            }
            if (!_cc.isGrounded)
            {
                _vy -= 24f * Time.deltaTime;
                _cc.Move(Vector3.up * (_vy * Time.deltaTime));
            }
            else _vy = 0f;
            _nitroFlame.SetActive(false);
        }
    }
}
