using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TehranCrimes.Core;
using TehranCrimes.World;
using TehranCrimes.Vehicles;
using TehranCrimes.Player;
using TehranCrimes.AI;
using TehranCrimes.Network;
using TehranCrimes.UI;

namespace TehranCrimes
{
    /// <summary>
    /// Master Scene Orchestrator for Tehran Crimes Unity URP (LAC Open-World).
    /// Wires Ultra Graphics, Tehran City, 13 Vehicles, Player Combat/Ragdoll,
    /// 5 LAC Modes, Rockets/Grenades/Explosions, Port 7000 LAN & Touch HUD.
    /// </summary>
    public class TehranGameManager : MonoBehaviour
    {
        public static TehranGameManager Instance { get; private set; }

        public Camera MainCam;
        public TehranCityBuilder City;
        public PlayerController Player;
        public LacMobileHud Hud;

        public readonly List<IVehicleBase> Vehicles = new List<IVehicleBase>();
        public readonly List<NpcAgent> Npcs = new List<NpcAgent>();

        private class RocketItem { public GameObject Go; public Vector3 Vel; public float Life, Dmg, Blast; }
        private class GrenadeItem { public Rigidbody Rb; public float Fuse, Dmg, Blast; }
        private class FxItem { public GameObject Go; public float T, MaxT, MaxScale; }

        private readonly List<RocketItem> _rockets = new List<RocketItem>();
        private readonly List<GrenadeItem> _grenades = new List<GrenadeItem>();
        private readonly List<FxItem> _fx = new List<FxItem>();
        private readonly Dictionary<string, ActiveRagdollRig> _remotePlayers = new Dictionary<string, ActiveRagdollRig>();
        private readonly Dictionary<string, Vector3> _remotePos = new Dictionary<string, Vector3>();
        private readonly Dictionary<string, float> _remoteYaw = new Dictionary<string, float>();

        public bool IsRunning;
        public string CurrentMode = "freeroam";
        public int WantedLevel;
        public int ZombieWave = 1;
        public int ZombieKills;
        public int TdmAzadi, TdmMilad;
        public int RaceIdx, RaceLap = 1;
        public float RaceTime;
        public int SoccerBlue, SoccerRed;

        private float _wantedTimer;
        private float _zombieWait;
        private float _netSyncAcc;

        private void Awake()
        {
            Instance = this;
            GameCatalog.LoadSave();

            if (UltraGraphicsManager.Instance == null)
                new GameObject("UltraGraphicsManager").AddComponent<UltraGraphicsManager>();
            if (ProceduralAudioManager.Instance == null)
                new GameObject("ProceduralAudioManager").AddComponent<ProceduralAudioManager>();
            if (LanPort7000Manager.Instance == null)
                new GameObject("LanPort7000Manager").AddComponent<LanPort7000Manager>();

            // Main URP Camera with Post-Processing enabled!
            MainCam = Camera.main;
            if (MainCam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                MainCam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            MainCam.fieldOfView = 68f;
            MainCam.farClipPlane = 2400f;
            var urpCam = MainCam.GetComponent<UniversalAdditionalCameraData>() ?? MainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            City = new GameObject("TehranCity").AddComponent<TehranCityBuilder>();
            City.BuildCity();

            Player = new GameObject("LocalPlayer").AddComponent<PlayerController>();
            Player.Setup(MainCam);
            Player.OnMeleeAttack = HandleMelee;
            Player.OnHitscanFire = HandleHitscan;
            Player.OnRocketFire = SpawnRocket;
            Player.OnGrenadeThrow = ThrowGrenade;
            Player.OnRequestRespawn = () => TeleportToSpawn(CurrentMode == "tdm" ? Player.Team : GameCatalog.Profile.SpawnId);

            SpawnInitialVehicles();
            SpawnInitialCivilians();

            Hud = new GameObject("LacMobileHud").AddComponent<LacMobileHud>();
            Hud.Setup(this);

            Player.OnToast += (m, c) => Hud.ShowToast(m, c);
            Player.OnDamageFlash += () => Hud.FlashDamage();
            LanPort7000Manager.Instance.OnPacketReceived += HandleLanPacket;
        }

        private IVehicleBase SpawnVehicle(string vehId, Vector3 pos, float yaw, bool useSaved = true)
        {
            var spec = GameCatalog.GetVehicle(vehId);
            var go = new GameObject("Veh_" + spec.Id);
            IVehicleBase v;
            if (spec.Category == VehicleCategory.Car)
            {
                var c = go.AddComponent<IranianCarController>();
                c.Setup(spec, pos, yaw, useSaved);
                v = c;
            }
            else
            {
                var s = go.AddComponent<SpecialVehicleController>();
                s.Setup(spec, pos, yaw);
                v = s;
            }
            Vehicles.Add(v);
            return v;
        }

        public IVehicleBase SpawnVehicleInFront(string vehId)
        {
            float dist = (vehId == "helicopter" || vehId == "airplane") ? 18f : 9f;
            float rad = Player.CamYaw * Mathf.Deg2Rad;
            Vector3 pos = Player.transform.position + new Vector3(Mathf.Sin(rad) * dist, 0.5f, Mathf.Cos(rad) * dist);
            var v = SpawnVehicle(vehId, pos, Player.CamYaw, true);
            ProceduralAudioManager.Instance.PlayUpgrade();
            Hud.ShowToast("Spawned: " + v.Spec.Name, new Color(0, 0.96f, 0.84f));
            return v;
        }

        private void SpawnInitialVehicles()
        {
            // Spawn 1: Azadi Square
            SpawnVehicle("pars_elx", new Vector3(22, 0, 140), 90f);
            SpawnVehicle("pride131", new Vector3(-24, 0, 140), -90f);
            SpawnVehicle("nissan_blue", new Vector3(52, 0, 122), 25f);
            SpawnVehicle("honda125", new Vector3(-12, 0, 128), 0f);
            SpawnVehicle("taxi", new Vector3(122, 0, 18), 0f);
            SpawnVehicle("peykan", new Vector3(-126, 0, -22), 180f);
            SpawnVehicle("police", new Vector3(116, 0, -70), -30f);

            // Spawn 2: Milad Tower
            SpawnVehicle("dena_turbo", new Vector3(-496, 0, -636), -90f);
            SpawnVehicle("superbike", new Vector3(-542, 0, -640), 90f);
            SpawnVehicle("samand", new Vector3(-488, 0, -668), 18f);
            SpawnVehicle("dirtbike", new Vector3(-552, 0, -668), -22f);
            SpawnVehicle("helicopter", GameCatalog.MiladPos + new Vector3(54, 0.7f, 36), 0f);

            // Mehrabad Airport
            SpawnVehicle("airplane", GameCatalog.AirportPos + new Vector3(0, 0.4f, 175), 180f);
            SpawnVehicle("airplane", GameCatalog.AirportPos + new Vector3(0, 0.4f, -155), 0f);
            SpawnVehicle("helicopter", GameCatalog.AirportPos + new Vector3(-62, 0.5f, 118), 90f);

            // Azadi Stadium
            SpawnVehicle("pride131", GameCatalog.StadiumPos + new Vector3(0, 0, 62), 180f);
            SpawnVehicle("peykan", GameCatalog.StadiumPos + new Vector3(0, 0, -62), 0f);

            // Tuning Garages
            SpawnVehicle("samand", new Vector3(235, 0, 92), 180f);
            SpawnVehicle("nissan_blue", new Vector3(-280, 0, -520), 0f);

            // 8 AI Traffic Iranian Cars on Tehran Highways
            string[] traffic = { "pride131", "peykan", "samand", "pars_elx", "taxi", "nissan_blue", "dena_turbo", "police" };
            for (int i = 0; i < traffic.Length; i++)
            {
                bool onX = i % 2 == 0;
                float lane = onX ? GameCatalog.RoadZ[i % GameCatalog.RoadZ.Length] : GameCatalog.RoadX[i % GameCatalog.RoadX.Length];
                float along = -860f + i * 240f;
                Vector3 p = onX ? new Vector3(along, 0, lane + 7.5f) : new Vector3(lane + 7.5f, 0, along);
                var c = SpawnVehicle(traffic[i], p, onX ? 90f : 0f, false) as IranianCarController;
                if (c != null) c.IsAiTraffic = true;
            }
        }

        private void SpawnInitialCivilians()
        {
            for (int i = 0; i < 14; i++)
            {
                Vector3 ctr = i >= 8 ? (GameCatalog.MiladPos + new Vector3(0, 0, 118)) : (GameCatalog.AzadiPos + new Vector3(0, 0, 128));
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(18f, 68f);
                SpawnNpc(ctr + new Vector3(Mathf.Cos(a) * r, 0.3f, Mathf.Sin(a) * r), "civilian", "");
            }
        }

        private void SpawnNpc(Vector3 pos, string role, string team)
        {
            var go = new GameObject("NPC_" + role);
            go.transform.position = pos;
            var npc = go.AddComponent<NpcAgent>();
            npc.Init(role, team, ZombieWave);
            Npcs.Add(npc);
        }

        public void TeleportToSpawn(string spawnId)
        {
            var sp = GameCatalog.GetSpawn(spawnId);
            if (Player.ActiveVehicle != null) Player.ExitVehicle();
            var cc = Player.GetComponent<CharacterController>();
            cc.enabled = false;
            Player.transform.position = sp.Position;
            Player.transform.rotation = Quaternion.Euler(0, sp.Yaw, 0);
            cc.enabled = true;
            Player.CamYaw = sp.Yaw;
            Player.IsRagdoll = false;
            Hud.ShowToast("Spawned: " + sp.ShortName, new Color(0.22f, 0.96f, 0.54f));
        }

        public void StartMode(string modeId, string spawnId)
        {
            CurrentMode = modeId;
            IsRunning = true;
            WantedLevel = 0;
            City.RaceCheckpointRing.SetActive(false);
            LanPort7000Manager.Instance.RoomMode = modeId;

            for (int i = Npcs.Count - 1; i >= 0; i--)
                if (Npcs[i] != null && Npcs[i].Role != "civilian") { Destroy(Npcs[i].gameObject); Npcs.RemoveAt(i); }

            if (modeId == "freeroam")
            {
                TeleportToSpawn(spawnId);
                Hud.ShowToast("Free Roam — Greater Tehran", new Color(0, 0.96f, 0.84f));
            }
            else if (modeId == "tdm")
            {
                Player.Team = spawnId == "milad" ? "milad" : "azadi";
                TdmAzadi = 0; TdmMilad = 0;
                TeleportToSpawn(Player.Team);
                Player.SelectWeapon(4);
                for (int i = 0; i < 5; i++)
                {
                    SpawnNpc(new Vector3(-32 + i * 16, 0.4f, 148), "tdm_bot", "azadi");
                    SpawnNpc(new Vector3(-552 + i * 16, 0.4f, -620), "tdm_bot", "milad");
                }
                Hud.ShowToast("Team Deathmatch: Azadi vs Milad!", new Color(1f, 0.3f, 0.42f));
            }
            else if (modeId == "zombie")
            {
                ZombieWave = 1; ZombieKills = 0; _zombieWait = 0f;
                TeleportToSpawn(spawnId);
                Player.SelectWeapon(5);
                UltraGraphicsManager.Instance.SetTimeOfDay("night");
                SpawnZombieWave(6);
                Hud.ShowToast("Zombie Survival — Wave 1!", new Color(0.2f, 0.92f, 0.4f));
            }
            else if (modeId == "race")
            {
                RaceIdx = 0; RaceLap = 1; RaceTime = 0f;
                TeleportToSpawn("azadi");
                var car = SpawnVehicle("pars_elx", new Vector3(0, 0.5f, 138), 0f, true);
                Player.EnterVehicle(car);
                PositionRaceRing();
                Hud.ShowToast("Tehran Street Race! Pass the Golden Checkpoints", new Color(1f, 0.84f, 0.1f));
            }
            else if (modeId == "soccer")
            {
                SoccerBlue = 0; SoccerRed = 0;
                ResetSoccerBall();
                TeleportToSpawn("stadium");
                Hud.ShowToast("LAC Soccer! Score with Car or Foot!", new Color(0.22f, 0.96f, 0.54f));
            }
        }

        private void SpawnZombieWave(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float d = Random.Range(34f, 58f);
                SpawnNpc(Player.transform.position + new Vector3(Mathf.Cos(a) * d, 0.4f, Mathf.Sin(a) * d), "zombie", "");
            }
        }

        private void PositionRaceRing()
        {
            var cp = GameCatalog.RaceCheckpoints[RaceIdx % GameCatalog.RaceCheckpoints.Length];
            City.RaceCheckpointRing.transform.position = cp + Vector3.up * 5f;
            City.RaceCheckpointRing.SetActive(true);
        }

        private void ResetSoccerBall()
        {
            if (City.SoccerBall == null) return;
            City.SoccerBall.position = GameCatalog.StadiumPos + Vector3.up * 4f;
            City.SoccerBall.velocity = Vector3.zero;
            City.SoccerBall.angularVelocity = Vector3.zero;
        }

        public void ToggleEnterExitVehicle()
        {
            if (Player.ActiveVehicle != null) { Player.ExitVehicle(); return; }
            IVehicleBase best = null;
            float bestD = 9.5f;
            foreach (var v in Vehicles)
            {
                if (v == null || v.TransformRef == null) continue;
                float d = Vector3.Distance(v.TransformRef.position, Player.transform.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            if (best != null) Player.EnterVehicle(best);
            else Hud.ShowToast("No vehicle nearby!", new Color(1f, 0.78f, 0.2f));
        }

        public IVehicleBase GetActiveOrNearbyVehicle()
        {
            if (Player.ActiveVehicle != null) return Player.ActiveVehicle;
            IVehicleBase best = null; float bd = 14f;
            foreach (var v in Vehicles)
            {
                if (v == null || v.TransformRef == null) continue;
                float d = Vector3.Distance(v.TransformRef.position, Player.transform.position);
                if (d < bd) { bd = d; best = v; }
            }
            return best;
        }

        public void UpgradeVehiclePart(IVehicleBase veh, string partKey)
        {
            var t = GameCatalog.GetTuning(veh.Spec.Id);
            int cur = partKey == "engine" ? t.Engine : partKey == "turbo" ? t.Turbo : partKey == "brakes" ? t.Brakes : partKey == "armor" ? t.Armor : t.Suspension;
            if (cur >= 5) return;
            int cost = cur * 15000;
            if (GameCatalog.Profile.Cash < cost) { Hud.ShowToast("Not enough cash! Use +100K in LAC Phone", new Color(1f, 0.3f, 0.42f)); return; }
            GameCatalog.Profile.Cash -= cost;
            if (partKey == "engine") t.Engine++;
            else if (partKey == "turbo") t.Turbo++;
            else if (partKey == "brakes") t.Brakes++;
            else if (partKey == "armor") t.Armor++;
            else t.Suspension++;
            GameCatalog.Save();
            veh.ApplyTuning(t);
            ProceduralAudioManager.Instance.PlayUpgrade();
            Hud.ShowToast($"Upgraded {partKey} to Lv.{cur + 1}!", new Color(0.22f, 0.96f, 0.54f));
        }

        public void SpawnSandboxProp(string propType)
        {
            float rad = Player.CamYaw * Mathf.Deg2Rad;
            Vector3 pos = Player.transform.position + new Vector3(Mathf.Sin(rad) * 14f, 0f, Mathf.Cos(rad) * 14f);
            PlaceProp(propType, pos, Player.CamYaw, true);
        }

        private void PlaceProp(string prop, Vector3 pos, float yaw, bool broadcast)
        {
            if (prop == "ramp") City.SpawnRamp(pos, yaw, new Color(0f, 0.96f, 0.84f));
            else if (prop == "barrel") City.SpawnExplosiveBarrel(pos);
            else if (prop == "ball" && City.SoccerBall != null) { City.SoccerBall.position = pos + Vector3.up * 4f; City.SoccerBall.velocity = Vector3.zero; }
            ProceduralAudioManager.Instance.PlayUpgrade();
            Hud.ShowToast("Placed prop: " + prop, new Color(0, 0.96f, 0.84f));
            if (broadcast) LanPort7000Manager.Instance.SendPacket(new LanPacket { type = "ACTION", action = "prop", prop = prop, x = pos.x, z = pos.z, yaw = yaw });
        }

        // COMBAT HANDLERS
        private void HandleMelee(Vector3 origin, Vector3 fwd, float range, float dmg, float kb)
        {
            bool landed = false;
            foreach (var n in Npcs)
            {
                if (n == null || !n.Alive) continue;
                Vector3 to = n.transform.position - origin; to.y = 0;
                if (to.magnitude < range && Vector3.Dot(to.normalized, fwd) > 0.15f)
                {
                    n.ApplyHit(dmg, fwd * kb + Vector3.up * 8f, OnNpcKilled);
                    landed = true;
                }
            }
            if (City.SoccerBall != null && Vector3.Distance(City.SoccerBall.position, origin) < 6f)
            {
                City.SoccerBall.AddForce(fwd * 420f + Vector3.up * 180f, ForceMode.Impulse);
                landed = true;
            }
            for (int i = City.ExplosiveBarrels.Count - 1; i >= 0; i--)
            {
                var br = City.ExplosiveBarrels[i];
                if (br != null && Vector3.Distance(br.position, origin) < range)
                {
                    ExplodeAt(br.position, 18f, 160f);
                    Destroy(br.gameObject);
                    City.ExplosiveBarrels.RemoveAt(i);
                    landed = true;
                }
            }
            if (landed) ProceduralAudioManager.Instance.PlayHit();
        }

        private void HandleHitscan(Vector3 origin, Vector3 dir, float range, float dmg)
        {
            Vector3 end = origin + dir * range;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, range))
            {
                end = hit.point;
                var npc = hit.collider.GetComponentInParent<NpcAgent>();
                if (npc != null) npc.ApplyHit(dmg, dir * 10f + Vector3.up * 4f, OnNpcKilled);
                else if (hit.collider.gameObject.name == "ExplosiveBarrel")
                {
                    ExplodeAt(hit.point, 18f, 160f);
                    Destroy(hit.collider.gameObject);
                }
                else if (City.SoccerBall != null && hit.rigidbody == City.SoccerBall)
                    City.SoccerBall.AddForce(dir * 260f, ForceMode.Impulse);
            }
            SpawnTracer(origin, end);
        }

        public void SpawnTracer(Vector3 a, Vector3 b)
        {
            float d = Vector3.Distance(a, b);
            if (d < 0.2f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = (a + b) * 0.5f;
            go.transform.LookAt(b);
            go.transform.localScale = new Vector3(0.06f, 0.06f, Mathf.Min(d, 150f));
            go.GetComponent<Renderer>().sharedMaterial = UltraGraphicsManager.Instance.CreateEmissiveMat(new Color(1f, 0.88f, 0.35f), 4.5f);
            _fx.Add(new FxItem { Go = go, T = 0f, MaxT = 0.07f, MaxScale = 0f });
        }

        private void SpawnRocket(Vector3 origin, Vector3 dir, float dmg, float blast)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90, 0, 0);
            go.transform.localScale = new Vector3(0.2f, 0.55f, 0.2f);
            go.GetComponent<Renderer>().sharedMaterial = UltraGraphicsManager.Instance.CreateEmissiveMat(new Color(1f, 0.45f, 0.05f), 5.0f);
            _rockets.Add(new RocketItem { Go = go, Vel = dir * 72f, Life = 3.5f, Dmg = dmg, Blast = blast });
        }

        private void ThrowGrenade(Vector3 origin, Vector3 vel, float dmg, float blast)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.42f;
            go.GetComponent<Renderer>().sharedMaterial = UltraGraphicsManager.Instance.CreateEmissiveMat(new Color(0.25f, 0.72f, 0.14f), 1.4f);
            var rb = go.AddComponent<Rigidbody>();
            rb.velocity = vel;
            _grenades.Add(new GrenadeItem { Rb = rb, Fuse = 1.85f, Dmg = dmg, Blast = blast });
        }

        private void ExplodeAt(Vector3 pos, float radius, float maxDmg)
        {
            ProceduralAudioManager.Instance.PlayExplosion();
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(orb.GetComponent<Collider>());
            orb.transform.position = pos;
            orb.GetComponent<Renderer>().sharedMaterial = UltraGraphicsManager.Instance.CreateEmissiveMat(new Color(1f, 0.42f, 0.04f), 6.5f);
            var lt = orb.AddComponent<Light>(); lt.color = new Color(1f, 0.55f, 0.12f); lt.intensity = 45f; lt.range = radius * 2.5f;
            _fx.Add(new FxItem { Go = orb, T = 0f, MaxT = 0.55f, MaxScale = radius * 0.65f });

            foreach (var n in Npcs)
            {
                if (n == null || !n.Alive) continue;
                float d = Vector3.Distance(n.transform.position, pos);
                if (d < radius)
                {
                    float f = 1f - d / radius;
                    n.ApplyHit(maxDmg * f, ((n.transform.position - pos).normalized + Vector3.up * 0.5f) * (28f * f), OnNpcKilled);
                }
            }
            foreach (var v in Vehicles)
            {
                if (v == null || v.TransformRef == null) continue;
                float d = Vector3.Distance(v.TransformRef.position, pos);
                var rb = v.TransformRef.GetComponent<Rigidbody>();
                if (d < radius && rb != null) rb.AddExplosionForce(42000f, pos, radius, 1.5f);
            }
            float pd = Vector3.Distance(Player.transform.position, pos);
            if (pd < radius && !Player.CheatGod) Player.TakeDamage(maxDmg * 0.4f * (1f - pd / radius));
            if (CurrentMode == "freeroam") { WantedLevel = Mathf.Min(5, WantedLevel + 1); _wantedTimer = 26f; }
        }

        private void OnNpcKilled(NpcAgent npc)
        {
            GameCatalog.Profile.Cash += npc.Role == "zombie" ? 4500 : 3000;
            GameCatalog.Save();
            if (npc.Role == "zombie") ZombieKills++;
            else if (npc.Role == "tdm_bot") { if (npc.Team == "milad") TdmAzadi++; else TdmMilad++; }
            else if (npc.Role == "civilian" && CurrentMode == "freeroam") { WantedLevel = Mathf.Min(5, WantedLevel + 1); _wantedTimer = 26f; }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!IsRunning)
            {
                float a = Time.time * 0.18f;
                MainCam.transform.position = new Vector3(Mathf.Sin(a) * 165f, 62f, Mathf.Cos(a) * 165f);
                MainCam.transform.LookAt(new Vector3(0, 26f, 0));
                return;
            }

            if (Input.GetKeyDown(KeyCode.F)) ToggleEnterExitVehicle();
            if (Input.GetKeyDown(KeyCode.R)) Player.TriggerRagdoll();
            if (Input.GetKeyDown(KeyCode.T)) Player.ToggleSlowMo();
            if (Input.GetKeyDown(KeyCode.V)) Player.ToggleCameraMode();
            if (Input.GetKeyDown(KeyCode.Q)) Player.ToggleSniperZoom();
            for (int k = 0; k < 9; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) Player.SelectWeapon(k);

            Player.TickPlayer(dt);
            for (int i = Npcs.Count - 1; i >= 0; i--)
                if (Npcs[i] == null || !Npcs[i].TickNpc(dt, Player, SpawnTracer)) Npcs.RemoveAt(i);

            TickProjectiles(dt);
            TickModes(dt);
            TickLanSync(dt);
        }

        private void TickProjectiles(float dt)
        {
            for (int i = _rockets.Count - 1; i >= 0; i--)
            {
                var r = _rockets[i];
                r.Life -= dt;
                Vector3 cur = r.Go.transform.position;
                Vector3 nxt = cur + r.Vel * dt;
                bool hit = Physics.Linecast(cur, nxt, out RaycastHit rh);
                r.Go.transform.position = nxt;
                if (hit || r.Life <= 0f || nxt.y <= 0.2f)
                {
                    ExplodeAt(hit ? rh.point : nxt, r.Blast, r.Dmg);
                    Destroy(r.Go);
                    _rockets.RemoveAt(i);
                }
            }
            for (int i = _grenades.Count - 1; i >= 0; i--)
            {
                var g = _grenades[i];
                g.Fuse -= dt;
                if (g.Fuse <= 0f)
                {
                    if (g.Rb != null) { ExplodeAt(g.Rb.position, g.Blast, g.Dmg); Destroy(g.Rb.gameObject); }
                    _grenades.RemoveAt(i);
                }
            }
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var f = _fx[i];
                f.T += dt;
                if (f.T >= f.MaxT) { Destroy(f.Go); _fx.RemoveAt(i); }
                else if (f.MaxScale > 0f) f.Go.transform.localScale = Vector3.one * (1f + (f.T / f.MaxT) * f.MaxScale);
            }
        }

        private void TickModes(float dt)
        {
            if (WantedLevel > 0) { _wantedTimer -= dt; if (_wantedTimer <= 0f) { WantedLevel = Mathf.Max(0, WantedLevel - 1); _wantedTimer = 18f; } }

            if (CurrentMode == "zombie")
            {
                int aliveZ = 0;
                foreach (var n in Npcs) if (n != null && n.Role == "zombie" && n.Alive) aliveZ++;
                if (aliveZ == 0)
                {
                    _zombieWait += dt;
                    if (_zombieWait >= 2.8f)
                    {
                        _zombieWait = 0f; ZombieWave++;
                        GameCatalog.Profile.Cash += ZombieWave * 8000;
                        SpawnZombieWave(5 + ZombieWave * 2);
                        Hud.ShowToast($"Zombie Wave {ZombieWave}!", new Color(0.2f, 0.92f, 0.4f));
                    }
                }
            }
            else if (CurrentMode == "race")
            {
                RaceTime += dt;
                var cp = GameCatalog.RaceCheckpoints[RaceIdx % GameCatalog.RaceCheckpoints.Length];
                if (Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(cp.x, cp.z)) < 22f)
                {
                    RaceIdx++;
                    ProceduralAudioManager.Instance.PlayUpgrade();
                    if (RaceIdx >= GameCatalog.RaceCheckpoints.Length)
                    {
                        RaceIdx = 0; RaceLap++;
                        GameCatalog.Profile.Cash += 35000;
                        ProceduralAudioManager.Instance.PlayGoal();
                        Hud.ShowToast("Lap Complete! +35,000", new Color(1f, 0.84f, 0.1f));
                    }
                    PositionRaceRing();
                }
            }

            if (City.SoccerBall != null)
            {
                Vector3 bp = City.SoccerBall.position - GameCatalog.StadiumPos;
                if (Mathf.Abs(bp.x) < 16f)
                {
                    if (bp.z < -86f && bp.z > -104f) { SoccerBlue++; GameCatalog.Profile.Cash += 10000; ProceduralAudioManager.Instance.PlayGoal(); Hud.ShowToast($"GOAL Blue! {SoccerBlue}-{SoccerRed}", Color.cyan); ResetSoccerBall(); }
                    else if (bp.z > 86f && bp.z < 104f) { SoccerRed++; GameCatalog.Profile.Cash += 10000; ProceduralAudioManager.Instance.PlayGoal(); Hud.ShowToast($"GOAL Red! {SoccerBlue}-{SoccerRed}", new Color(1, 0.3f, 0.4f)); ResetSoccerBall(); }
                }
            }
        }

        private void TickLanSync(float dt)
        {
            foreach (var kv in _remotePlayers)
            {
                if (kv.Value == null) continue;
                kv.Value.transform.position = Vector3.Lerp(kv.Value.transform.position, _remotePos[kv.Key], Mathf.Min(1f, dt * 14f));
                kv.Value.transform.rotation = Quaternion.Slerp(kv.Value.transform.rotation, Quaternion.Euler(0, _remoteYaw[kv.Key], 0), Mathf.Min(1f, dt * 14f));
            }

            if (LanPort7000Manager.Instance.Mode == "offline") return;
            _netSyncAcc += dt;
            if (_netSyncAcc < 0.065f) return;
            _netSyncAcc = 0f;
            LanPort7000Manager.Instance.SendPacket(new LanPacket
            {
                type = "STATE",
                name = GameCatalog.Profile.PlayerName,
                character = GameCatalog.Profile.CharacterId,
                x = Player.transform.position.x,
                y = Player.transform.position.y,
                z = Player.transform.position.z,
                yaw = Player.transform.eulerAngles.y,
                weapon = GameCatalog.Weapons[Player.WeaponIdx].Id,
                veh = Player.ActiveVehicle != null ? Player.ActiveVehicle.Spec.Id : ""
            });
        }

        private void HandleLanPacket(LanPacket pkt)
        {
            if (pkt.type == "PLAYER_JOIN") Hud.ShowToast($"{pkt.name} joined Port 7000!", Color.cyan);
            else if (pkt.type == "PLAYER_LEAVE")
            {
                if (_remotePlayers.TryGetValue(pkt.id, out var r) && r != null) Destroy(r.gameObject);
                _remotePlayers.Remove(pkt.id);
            }
            else if (pkt.type == "STATE" && !string.IsNullOrEmpty(pkt.from) && pkt.from != LanPort7000Manager.Instance.MyId)
            {
                if (!_remotePlayers.ContainsKey(pkt.from))
                {
                    var go = new GameObject("Remote_" + pkt.from);
                    var rig = go.AddComponent<ActiveRagdollRig>();
                    rig.Build(GameCatalog.GetCharacter(pkt.character), false);
                    _remotePlayers[pkt.from] = rig;
                }
                _remotePos[pkt.from] = new Vector3(pkt.x, pkt.y, pkt.z);
                _remoteYaw[pkt.from] = pkt.yaw;
                _remotePlayers[pkt.from].SetWeapon(pkt.weapon);
            }
            else if (pkt.type == "ACTION" && pkt.action == "prop") PlaceProp(pkt.prop, new Vector3(pkt.x, 0, pkt.z), pkt.yaw, false);
            else if (pkt.type == "CHAT") Hud.AddChatLine(pkt.name, pkt.text);
        }

        public string GetDistrict()
        {
            Vector3 p = Player.transform.position;
            if (Vector2.Distance(new Vector2(p.x, p.z), Vector2.zero) < 180f) return "Azadi Square";
            if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(GameCatalog.MiladPos.x, GameCatalog.MiladPos.z)) < 200f) return "Milad Tower";
            if (Mathf.Abs(p.x - GameCatalog.AirportPos.x) < 150f && Mathf.Abs(p.z - GameCatalog.AirportPos.z) < 300f) return "Mehrabad Airport";
            if (Mathf.Abs(p.x - GameCatalog.StadiumPos.x) < 120f && Mathf.Abs(p.z - GameCatalog.StadiumPos.z) < 140f) return "Azadi Stadium";
            return "Greater Tehran";
        }
    }
}
