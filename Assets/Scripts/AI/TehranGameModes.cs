using System.Collections.Generic;
using UnityEngine;
using TehranCrimes.Core;
using TehranCrimes.Player;

namespace TehranCrimes.AI
{
    public class NpcAgent : MonoBehaviour
    {
        public string Role;
        public string Team;
        public float Hp;
        public float Speed;
        public bool Alive = true;
        public bool Ragdoll;
        public float RagdollTimer;
        public ActiveRagdollRig Rig;

        private CharacterController _cc;
        private Vector3 _vel;
        private float _yaw;
        private float _walk;
        private float _wander;
        private float _atkCd;

        public void Init(string role, string team, int wave)
        {
            Role = role;
            Team = team;
            bool isZ = role == "zombie";
            Hp = isZ ? (70f + wave * 16f) : (role == "tdm_bot" ? 110f : 65f);
            Speed = isZ ? (8.5f + Mathf.Min(5.5f, wave * 0.6f)) : (role == "tdm_bot" ? 10f : 5.2f);
            _yaw = Random.Range(0f, 360f);

            _cc = gameObject.AddComponent<CharacterController>();
            _cc.radius = 0.44f; _cc.height = 1.9f; _cc.center = new Vector3(0, 0.95f, 0);

            var rigGo = new GameObject("NpcRig");
            rigGo.transform.SetParent(transform, false);
            Rig = rigGo.AddComponent<ActiveRagdollRig>();
            var cspec = GameCatalog.Characters[Random.Range(0, GameCatalog.Characters.Length)];
            Rig.Build(cspec, isZ);
            if (role == "tdm_bot") Rig.SetWeapon("ak47");
        }

        public void ApplyHit(float dmg, Vector3 impulse, System.Action<NpcAgent> onKilled)
        {
            if (!Alive) return;
            Hp -= dmg;
            _vel += impulse;
            if (impulse.magnitude > 8f || Hp <= 0f)
            {
                Ragdoll = true;
                RagdollTimer = Hp <= 0f ? 3.2f : 1.4f;
            }
            if (Hp <= 0f)
            {
                Alive = false;
                onKilled?.Invoke(this);
            }
        }

        public bool TickNpc(float dt, PlayerController player, System.Action<Vector3, Vector3> spawnTracer)
        {
            if (Ragdoll)
            {
                RagdollTimer -= dt;
                _vel.y -= 24f * dt;
                _cc.Move(_vel * dt);
                if (_cc.isGrounded) { _vel.x *= 0.84f; _vel.z *= 0.84f; _vel.y = -1f; }
                Rig.BodyPivot.localRotation = Quaternion.Euler(90f, 0, 0);
                if (!Alive && RagdollTimer <= 0f) { Destroy(gameObject); return false; }
                if (Alive && RagdollTimer <= 0f) { Ragdoll = false; Rig.BodyPivot.localRotation = Quaternion.identity; }
                return true;
            }
            if (!Alive) return true;
            if (_atkCd > 0f) _atkCd -= dt;

            bool moving = false;
            if (Role == "zombie")
            {
                Vector3 to = player.transform.position - transform.position; to.y = 0;
                float d = to.magnitude;
                if (d > 0.1f) transform.rotation = Quaternion.LookRotation(to);
                if (d > 2.4f) { Vector3 dir = to.normalized; _vel.x = dir.x * Speed; _vel.z = dir.z * Speed; moving = true; }
                else
                {
                    _vel.x = 0; _vel.z = 0;
                    if (_atkCd <= 0f) { _atkCd = 1.05f; player.TakeDamage(12f); }
                }
            }
            else if (Role == "tdm_bot")
            {
                bool enemy = Team != player.Team;
                Vector3 to = player.transform.position - transform.position; to.y = 0;
                float d = to.magnitude;
                if (enemy && d < 240f)
                {
                    if (d > 0.1f) transform.rotation = Quaternion.LookRotation(to);
                    if (d > 28f) { Vector3 dir = to.normalized; _vel.x = dir.x * Speed; _vel.z = dir.z * Speed; moving = true; }
                    else
                    {
                        _vel.x = 0; _vel.z = 0;
                        if (_atkCd <= 0f)
                        {
                            _atkCd = Random.Range(0.75f, 1.35f);
                            if (Random.value < 0.35f) player.TakeDamage(9f);
                            spawnTracer?.Invoke(transform.position + Vector3.up * 1.5f, player.transform.position + Vector3.up * 1.3f);
                        }
                    }
                }
            }
            else
            {
                _wander -= dt;
                if (_wander <= 0f) { _wander = Random.Range(2.5f, 5f); _yaw += Random.Range(-110f, 110f); }
                transform.rotation = Quaternion.Euler(0, _yaw, 0);
                Vector3 f = transform.forward;
                _vel.x = f.x * Speed; _vel.z = f.z * Speed; moving = true;
            }

            _vel.y = _cc.isGrounded ? -1f : (_vel.y - 24f * dt);
            _cc.Move(_vel * dt);
            if (moving) _walk += dt * 8f;
            Rig.Animate(_walk, moving, Role == "tdm_bot", 0f, 0, Role == "zombie");
            return true;
        }
    }
}
