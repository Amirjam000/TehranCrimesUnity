using System;
using System.Collections.Generic;
using UnityEngine;
using TehranCrimes.Core;
using TehranCrimes.Vehicles;

namespace TehranCrimes.Player
{
    /// <summary>
    /// LAC Player Controller: On-Foot movement, 3-Hit Punch/Kick Combo, Active Ragdoll flop,
    /// Slow Motion, FPS/TPS/Sniper Scope Camera, 9 Weapons & Vehicle Enter/Exit.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public event Action<string, Color> OnToast;
        public event Action OnDamageFlash;

        public Camera MainCamera;
        public ActiveRagdollRig Rig;
        public IVehicleBase ActiveVehicle;

        public float Hp = 100f;
        public float MaxHp = 100f;
        public float Armor = 50f;
        public float Nitro = 100f;
        public int WeaponIdx = 0;
        public readonly Dictionary<string, int> Ammo = new Dictionary<string, int>();

        public float CamYaw = 180f;
        public float CamPitch = 14f;
        public int CameraMode = 0; // 0=TPS, 1=FPS
        public bool SniperZoom;
        public bool SlowMo;
        public bool IsRagdoll;
        public bool Alive = true;
        public string Team = "azadi";

        // Cheats
        public bool CheatGod;
        public bool CheatMoonGravity;
        public bool CheatInfAmmo;
        public bool CheatSuperJump;

        // Unified Mobile Touch + Keyboard Inputs
        public Vector2 MoveInput;
        public bool BtnFire;
        public bool BtnJump;
        public bool BtnBoost;
        public bool BtnHandbrake;
        public bool BtnAltUp;
        public bool BtnAltDown;

        private CharacterController _cc;
        private Vector3 _vel;
        private Vector3 _ragdollSpin;
        private float _ragdollTimer;
        private float _fireCd;
        private int _comboStep;
        private float _comboReset;
        private float _meleeAnim;
        private int _meleeType;
        private float _walkPhase;
        private float _respawnTimer;
        private bool _fireWasHeld;

        public Action<Vector3, Vector3, float, float, float> OnMeleeAttack;
        public Action<Vector3, Vector3, float, float> OnHitscanFire;
        public Action<Vector3, Vector3, float, float> OnRocketFire;
        public Action<Vector3, Vector3, float, float> OnGrenadeThrow;
        public Action OnRequestRespawn;

        public void Setup(Camera cam)
        {
            MainCamera = cam;
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.radius = 0.45f;
            _cc.height = 1.95f;
            _cc.center = new Vector3(0f, 1.0f, 0f);

            var rigGo = new GameObject("HumanoidRig");
            rigGo.transform.SetParent(transform, false);
            Rig = rigGo.AddComponent<ActiveRagdollRig>();

            RefillAmmo();
            RebuildCharacter(GameCatalog.Profile.CharacterId);
        }

        public void RefillAmmo()
        {
            Ammo.Clear();
            foreach (var w in GameCatalog.Weapons) Ammo[w.Id] = w.StartAmmo;
        }

        public void RebuildCharacter(string charId)
        {
            GameCatalog.Profile.CharacterId = charId;
            GameCatalog.Save();
            var spec = GameCatalog.GetCharacter(charId);
            MaxHp = 100f + spec.BonusHp;
            Hp = Mathf.Min(Hp, MaxHp);
            Rig.Build(spec, false);
            Rig.SetWeapon(GameCatalog.Weapons[WeaponIdx].Id);
        }

        public void SelectWeapon(int idx)
        {
            int len = GameCatalog.Weapons.Length;
            WeaponIdx = ((idx % len) + len) % len;
            var w = GameCatalog.Weapons[WeaponIdx];
            Rig.SetWeapon(w.Id);
            if (!w.HasZoom)
            {
                SniperZoom = false;
                if (MainCamera != null) MainCamera.fieldOfView = 68f;
            }
        }

        public void ToggleSniperZoom()
        {
            var w = GameCatalog.Weapons[WeaponIdx];
            if (!w.HasZoom || ActiveVehicle != null) return;
            SniperZoom = !SniperZoom;
            if (MainCamera != null) MainCamera.fieldOfView = SniperZoom ? 20f : 68f;
        }

        public void ToggleCameraMode()
        {
            CameraMode = (CameraMode + 1) % 2;
            OnToast?.Invoke(CameraMode == 1 ? "First-Person Camera (FPS)" : "Third-Person Camera (TPS)", new Color(0, 0.9f, 1f));
        }

        public void ToggleSlowMo()
        {
            SlowMo = !SlowMo;
            Time.timeScale = SlowMo ? 0.32f : 1.0f;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            OnToast?.Invoke(SlowMo ? "Slow Motion ON" : "Normal Speed", new Color(0.68f, 0.35f, 1f));
        }

        public void TriggerRagdoll(Vector3? impulse = null)
        {
            if (ActiveVehicle != null) ExitVehicle();
            Vector3 imp = impulse ?? new Vector3(0, 7.5f, 0);
            IsRagdoll = !IsRagdoll || imp.magnitude > 8f;
            if (IsRagdoll)
            {
                _ragdollTimer = 1.65f;
                _vel += imp + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0f, UnityEngine.Random.Range(-3f, 3f));
                _ragdollSpin = new Vector3(UnityEngine.Random.Range(-380f, 380f), UnityEngine.Random.Range(-280f, 280f), UnityEngine.Random.Range(-380f, 380f));
                ProceduralAudioManager.Instance.PlayHit();
            }
        }

        public void EnterVehicle(IVehicleBase veh)
        {
            if (veh == null) return;
            ActiveVehicle = veh;
            veh.IsPlayerDriving = true;
            IsRagdoll = false;
            _cc.enabled = false;
            Rig.gameObject.SetActive(veh.Spec.Category == VehicleCategory.Bike);
            CamYaw = veh.TransformRef.eulerAngles.y;
            ProceduralAudioManager.Instance.PlayHorn();
            OnToast?.Invoke("Entered: " + veh.Spec.Name, new Color(0, 0.96f, 0.84f));
        }

        public void ExitVehicle()
        {
            if (ActiveVehicle == null) return;
            var v = ActiveVehicle;
            float spd = v.SpeedKmh / 3.6f;
            v.IsPlayerDriving = false;
            ActiveVehicle = null;
            _cc.enabled = true;
            Rig.gameObject.SetActive(true);
            transform.position = v.TransformRef.position + v.TransformRef.right * 2.8f + Vector3.up * 0.8f;
            _vel = Vector3.zero;
            if (spd > 22f || v.TransformRef.position.y > 8f)
                TriggerRagdoll(v.TransformRef.forward * (spd * 0.35f) + Vector3.up * 6f);
            ProceduralAudioManager.Instance.UpdateEngine(null, 0f, false);
            UltraGraphicsManager.Instance.SetNitroFX(false);
        }

        public void TakeDamage(float dmg)
        {
            if (CheatGod || !Alive) return;
            float rem = dmg;
            if (Armor > 0f)
            {
                float ab = Mathf.Min(Armor, rem * 0.6f);
                Armor -= ab; rem -= ab;
            }
            Hp -= rem;
            OnDamageFlash?.Invoke();
            if (Hp <= 0f)
            {
                Hp = 0f; Alive = false; _respawnTimer = 2.6f;
                if (ActiveVehicle != null) ExitVehicle();
                IsRagdoll = true;
                OnToast?.Invoke("Wasted! Respawning...", new Color(1f, 0.25f, 0.42f));
            }
        }

        public void TickPlayer(float dt)
        {
            if (!Alive)
            {
                _respawnTimer -= dt;
                if (_respawnTimer <= 0f)
                {
                    Alive = true; Hp = MaxHp; IsRagdoll = false;
                    Rig.BodyPivot.localRotation = Quaternion.identity;
                    OnRequestRespawn?.Invoke();
                }
                return;
            }

            if (_fireCd > 0f) _fireCd -= dt;
            if (_comboReset > 0f) { _comboReset -= dt; if (_comboReset <= 0f) _comboStep = 0; }
            if (_meleeAnim > 0f) _meleeAnim -= dt;

            // Merge Keyboard + Android Touch Inputs
            Vector2 kb = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 mv = Vector2.ClampMagnitude(MoveInput + kb, 1f);
            bool jumpNow = BtnJump || Input.GetKey(KeyCode.Space);
            bool boostNow = BtnBoost || Input.GetKey(KeyCode.LeftShift);
            bool hbNow = BtnHandbrake || Input.GetKey(KeyCode.Space);
            float altIn = ((BtnAltUp || Input.GetKey(KeyCode.Space)) ? 1f : 0f) - ((BtnAltDown || Input.GetKey(KeyCode.LeftControl)) ? 1f : 0f);

            var w = GameCatalog.Weapons[WeaponIdx];
            if (BtnFire)
            {
                if (w.IsAuto || !_fireWasHeld) PerformAttack();
                _fireWasHeld = true;
            }
            else _fireWasHeld = false;

            // DRIVING / FLYING
            if (ActiveVehicle != null)
            {
                bool useBoost = boostNow && Nitro > 4f;
                ActiveVehicle.DriveStep(mv.y, mv.x, altIn, hbNow, useBoost, dt);
                var cat = ActiveVehicle.Spec.Category;
                if (useBoost && (Mathf.Abs(mv.y) > 0.1f || cat == VehicleCategory.Helicopter || cat == VehicleCategory.Plane))
                    Nitro = Mathf.Max(0f, Nitro - dt * 26f);
                else
                    Nitro = Mathf.Min(100f, Nitro + dt * (11f + ActiveVehicle.Tuning.Turbo * 2.5f));

                transform.position = ActiveVehicle.TransformRef.position;
                transform.rotation = ActiveVehicle.TransformRef.rotation;
                if (cat == VehicleCategory.Bike) Rig.transform.localPosition = new Vector3(0, 0.35f, -0.25f);

                ProceduralAudioManager.Instance.UpdateEngine(cat, (ActiveVehicle.SpeedKmh / 3.6f) / ActiveVehicle.Spec.MaxSpeed, useBoost);
                UltraGraphicsManager.Instance.SetNitroFX(useBoost && ActiveVehicle.SpeedKmh > 35f);
                UpdateCamera(dt, true, cat);
                return;
            }

            // ON-FOOT & ACTIVE RAGDOLL
            float grav = CheatMoonGravity ? -9.5f : -26f;
            if (IsRagdoll)
            {
                _ragdollTimer -= dt;
                _vel.y += grav * dt;
                _cc.Move(_vel * dt);
                if (_cc.isGrounded) { _vel.x *= 0.88f; _vel.z *= 0.88f; _vel.y = -1f; }
                Rig.BodyPivot.Rotate(_ragdollSpin * dt);
                if (_ragdollTimer <= 0f && new Vector2(_vel.x, _vel.z).magnitude < 3f)
                {
                    IsRagdoll = false;
                    Rig.BodyPivot.localRotation = Quaternion.identity;
                }
                UpdateCamera(dt, false, VehicleCategory.Car);
                return;
            }

            var cspec = GameCatalog.GetCharacter(GameCatalog.Profile.CharacterId);
            float runSpd = (boostNow ? 16.5f : 10.5f) * cspec.SpeedMult;
            if (mv.magnitude > 0.08f)
            {
                float rad = CamYaw * Mathf.Deg2Rad;
                Vector3 fwd = new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
                Vector3 right = new Vector3(Mathf.Cos(rad), 0, -Mathf.Sin(rad));
                Vector3 dir = (fwd * mv.y + right * mv.x).normalized;
                _vel.x = dir.x * runSpd;
                _vel.z = dir.z * runSpd;
                transform.rotation = Quaternion.LookRotation(dir);
                _walkPhase += dt * (boostNow ? 14f : 9.5f);
            }
            else
            {
                _vel.x = Mathf.MoveTowards(_vel.x, 0f, 45f * dt);
                _vel.z = Mathf.MoveTowards(_vel.z, 0f, 45f * dt);
            }

            if (jumpNow && _cc.isGrounded) _vel.y = CheatSuperJump ? 22f : 10.5f;
            _vel.y += grav * dt;
            _cc.Move(_vel * dt);
            if (_cc.isGrounded && _vel.y < 0f) _vel.y = -1f;

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -GameCatalog.WorldHalf + 20f, GameCatalog.WorldHalf - 20f);
            p.z = Mathf.Clamp(p.z, -GameCatalog.WorldHalf + 20f, GameCatalog.WorldHalf - 20f);
            transform.position = p;

            Rig.transform.localPosition = Vector3.zero;
            Rig.Animate(_walkPhase, mv.magnitude > 0.08f, !w.IsMelee, _meleeAnim, _meleeType, false);
            Nitro = Mathf.Min(100f, Nitro + dt * 12f);
            UltraGraphicsManager.Instance.SetNitroFX(false);
            UpdateCamera(dt, false, VehicleCategory.Car);
        }

        public void PerformAttack()
        {
            if (!Alive || IsRagdoll || _fireCd > 0f) return;
            if (ActiveVehicle != null)
            {
                var cat = ActiveVehicle.Spec.Category;
                if (cat == VehicleCategory.Helicopter || cat == VehicleCategory.Plane)
                {
                    _fireCd = 0.55f;
                    ProceduralAudioManager.Instance.PlayWeapon("rpg");
                    Vector3 d = (ActiveVehicle.TransformRef.forward + Vector3.down * 0.16f).normalized;
                    OnRocketFire?.Invoke(ActiveVehicle.TransformRef.position + d * 6f, d, 220f, 22f);
                }
                else
                {
                    _fireCd = 0.45f;
                    ProceduralAudioManager.Instance.PlayHorn();
                }
                return;
            }

            var w = GameCatalog.Weapons[WeaponIdx];
            if (!w.IsMelee && !CheatInfAmmo && Ammo[w.Id] <= 0)
            {
                OnToast?.Invoke("Out of ammo! Enable Infinite Ammo in LAC Phone", new Color(1f, 0.3f, 0.42f));
                _fireCd = 0.35f;
                return;
            }
            if (!w.IsMelee && !CheatInfAmmo) Ammo[w.Id]--;
            _fireCd = w.FireRate;
            transform.rotation = Quaternion.Euler(0, CamYaw, 0);
            ProceduralAudioManager.Instance.PlayWeapon(w.Id);

            if (w.IsMelee)
            {
                _comboStep = (_comboStep + 1) % 3;
                _comboReset = 1.15f;
                _meleeAnim = 0.28f;
                _meleeType = w.Id == "bat" ? 3 : _comboStep;
                bool kick = w.Id == "fist" && _comboStep == 2;
                float dmg = w.Damage * (kick ? 1.55f : 1f);
                float kb = w.Knockback * (kick ? 1.65f : 1f);
                Vector3 fwd = transform.forward;
                _vel += fwd * 6.5f;
                OnMeleeAttack?.Invoke(transform.position + Vector3.up * 1.2f, fwd, w.Range, dmg, kb);
                return;
            }

            Vector3 aim = MainCamera.transform.forward.normalized;
            Vector3 origin = MainCamera.transform.position + aim * 1.6f;

            if (w.IsGrenade) { OnGrenadeThrow?.Invoke(transform.position + Vector3.up * 1.8f, aim * 28f + Vector3.up * 9f, w.Damage, w.BlastRadius); return; }
            if (w.IsExplosive) { OnRocketFire?.Invoke(origin, aim, w.Damage, w.BlastRadius); return; }

            for (int i = 0; i < w.Pellets; i++)
            {
                Vector3 d = (aim + new Vector3(UnityEngine.Random.Range(-w.Spread, w.Spread), UnityEngine.Random.Range(-w.Spread, w.Spread), UnityEngine.Random.Range(-w.Spread, w.Spread))).normalized;
                OnHitscanFire?.Invoke(origin, d, w.Range, w.Damage);
            }
        }

        private void UpdateCamera(float dt, bool inVeh, VehicleCategory cat)
        {
            if (MainCamera == null) return;
            bool isAir = inVeh && (cat == VehicleCategory.Helicopter || cat == VehicleCategory.Plane);
            if (CameraMode == 1 && !SniperZoom)
            {
                float eyeY = inVeh ? (isAir ? 2.2f : 1.45f) : 1.82f;
                float yaw = inVeh ? ActiveVehicle.TransformRef.eulerAngles.y : CamYaw;
                Vector3 pos = transform.position + Quaternion.Euler(0, yaw, 0) * new Vector3(0, eyeY, 0.25f);
                MainCamera.transform.position = pos;
                MainCamera.transform.rotation = Quaternion.Euler(CamPitch, yaw, 0);
                Rig.gameObject.SetActive(false);
                return;
            }

            if (!inVeh) Rig.gameObject.SetActive(true);
            else CamYaw = Mathf.LerpAngle(CamYaw, ActiveVehicle.TransformRef.eulerAngles.y, dt * 2.8f);

            float dist = SniperZoom ? 1.6f : (isAir ? 17.5f : (inVeh ? 8.8f : 5.8f));
            float height = SniperZoom ? 2.0f : (isAir ? 6.5f : (inVeh ? 3.4f : 2.5f));
            Quaternion rot = Quaternion.Euler(CamPitch, CamYaw, 0);
            Vector3 target = transform.position + Vector3.up * (isAir ? 2.2f : 1.65f);
            Vector3 desired = target - (rot * Vector3.forward) * dist + Vector3.up * (height * 0.45f);
            desired.y = Mathf.Max(1.0f, desired.y);

            MainCamera.transform.position = Vector3.Lerp(MainCamera.transform.position, desired, Mathf.Min(1f, dt * 12f));
            MainCamera.transform.LookAt(target + (rot * Vector3.forward) * (SniperZoom ? 40f : 6f));
            UltraGraphicsManager.Instance.FollowCamera(MainCamera.transform.position);
        }
    }
}
