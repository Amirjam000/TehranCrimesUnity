using System.Collections.Generic;
using UnityEngine;
using TehranCrimes.Core;
using TehranCrimes.Network;

namespace TehranCrimes.UI
{
    /// <summary>
    /// Authentic Los Angeles Crimes (LAC) Android Multi-Touch HUD:
    /// Virtual Joystick + Right Camera Swipe, Minimap Radar, In-Game LAC Smartphone,
    /// Vehicle Tuning Garage, Port 7000 Wi-Fi Subnet Scanner Lobby & Live LAN Chat.
    /// </summary>
    public class LacMobileHud : MonoBehaviour
    {
        private TehranGameManager _gm;
        private Font _font;
        private Texture2D _whiteTex;

        private bool _showMenu = true;
        private bool _showPhone;
        private bool _showTuning;
        private bool _showLan;
        private int _phoneTab; // 0=Veh, 1=Spawns, 2=Chars, 3=Editor, 4=Cheats, 5=Modes

        private string _selSpawn = "azadi";
        private string _selChar = "arash";
        private string _selMode = "freeroam";
        private string _roomInput = "Tehran Unity LAN";
        private string _manualIp = "192.168.1.1";
        private string _chatInput = "";
        private readonly List<string> _chatLines = new List<string>();

        private string _toastText = "";
        private Color _toastColor = Color.cyan;
        private float _toastTimer;
        private float _damageAlpha;

        private int _scanPercent;
        private string _scanStatus = "Ready to scan connected Wi-Fi subnet on Port 7000";
        private readonly List<LanServerInfo> _foundServers = new List<LanServerInfo>();

        // Multi-touch virtual joystick + camera swipe state (in 1280x720 virtual coordinates)
        private int _joyFinger = -1;
        private int _lookFinger = -1;
        private Vector2 _joyCenter = new Vector2(118f, 600f);
        private Vector2 _joyOffset = Vector2.zero;
        private const float JoyRadius = 64f;
        private Vector2 _scrollPos;

        public void Setup(TehranGameManager gm)
        {
            _gm = gm;
            _selSpawn = GameCatalog.Profile.SpawnId;
            _selChar = GameCatalog.Profile.CharacterId;
            _font = Resources.Load<Font>("Fonts/Vazirmatn-Bold");
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();

            LanPort7000Manager.Instance.OnScanProgress += (pct, sub) =>
            {
                _scanPercent = pct;
                _scanStatus = $"Scanning {sub} on Port 7000... ({pct}%)";
            };
            LanPort7000Manager.Instance.OnServerFound += (srv) =>
            {
                if (!_foundServers.Exists(s => s.ip == srv.ip)) _foundServers.Add(srv);
            };
            LanPort7000Manager.Instance.OnScanFinished += (list) =>
            {
                _scanPercent = 100;
                _scanStatus = $"Scan done — {list.Count} server(s) found on Port 7000";
            };
        }

        public void ShowToast(string msg, Color col) { _toastText = msg; _toastColor = col; _toastTimer = 3.2f; }
        public void FlashDamage() { _damageAlpha = 0.55f; }
        public void AddChatLine(string who, string msg)
        {
            _chatLines.Add($"{who}: {msg}");
            if (_chatLines.Count > 14) _chatLines.RemoveAt(0);
        }

        private void Update()
        {
            if (_toastTimer > 0f) _toastTimer -= Time.unscaledDeltaTime;
            if (_damageAlpha > 0f) _damageAlpha = Mathf.Max(0f, _damageAlpha - Time.unscaledDeltaTime * 1.8f);

            if (_showMenu || _showPhone || _showTuning || _showLan)
            {
                _gm.Player.MoveInput = Vector2.zero;
                _joyFinger = -1; _lookFinger = -1; _joyOffset = Vector2.zero;
                return;
            }
            ProcessMultiTouch();
        }

        private void ProcessMultiTouch()
        {
            float sx = 1280f / Mathf.Max(1f, Screen.width);
            float sy = 720f / Mathf.Max(1f, Screen.height);

            // Desktop mouse drag fallback for camera look
            if (Input.touchCount == 0)
            {
                if (Input.GetMouseButton(0) && Input.mousePosition.x > Screen.width * 0.28f && Input.mousePosition.x < Screen.width * 0.78f)
                {
                    _gm.Player.CamYaw += Input.GetAxis("Mouse X") * 3.8f;
                    _gm.Player.CamPitch = Mathf.Clamp(_gm.Player.CamPitch - Input.GetAxis("Mouse Y") * 3.2f, -32f, 48f);
                }
                if (Input.GetMouseButtonDown(1)) _gm.Player.PerformAttack();
                return;
            }

            foreach (var t in Input.touches)
            {
                Vector2 vp = new Vector2(t.position.x * sx, 720f - t.position.y * sy);
                if (t.phase == TouchPhase.Began)
                {
                    if (_joyFinger == -1 && Vector2.Distance(vp, _joyCenter) < JoyRadius * 1.65f)
                    {
                        _joyFinger = t.fingerId;
                        UpdateJoy(vp);
                    }
                    else if (_lookFinger == -1 && vp.x > 310f && vp.x < 980f && vp.y > 70f && vp.y < 640f)
                    {
                        _lookFinger = t.fingerId;
                    }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == _joyFinger) UpdateJoy(vp);
                    else if (t.fingerId == _lookFinger)
                    {
                        _gm.Player.CamYaw += t.deltaPosition.x * 0.28f;
                        _gm.Player.CamPitch = Mathf.Clamp(_gm.Player.CamPitch - t.deltaPosition.y * 0.24f, -32f, 48f);
                    }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == _joyFinger) { _joyFinger = -1; _joyOffset = Vector2.zero; _gm.Player.MoveInput = Vector2.zero; }
                    else if (t.fingerId == _lookFinger) _lookFinger = -1;
                }
            }
        }

        private void UpdateJoy(Vector2 vp)
        {
            Vector2 d = vp - _joyCenter;
            if (d.magnitude > JoyRadius) d = d.normalized * JoyRadius;
            _joyOffset = d;
            _gm.Player.MoveInput = new Vector2(d.x / JoyRadius, -d.y / JoyRadius);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }

        private void OnGUI()
        {
            if (_font != null) GUI.skin.font = _font;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1280f, Screen.height / 720f, 1f));

            if (_damageAlpha > 0.01f) DrawRect(new Rect(0, 0, 1280, 720), new Color(0.95f, 0.08f, 0.16f, _damageAlpha));
            if (_gm.Player.SniperZoom)
            {
                DrawRect(new Rect(0, 0, 1280, 720), new Color(0, 0, 0, 0.38f));
                DrawRect(new Rect(639, 100, 2, 520), Color.cyan);
                DrawRect(new Rect(240, 359, 800, 2), Color.cyan);
            }

            if (_showMenu) DrawMainMenu();
            else DrawInGameHud();

            if (_showPhone) DrawPhoneModal();
            if (_showTuning) DrawTuningModal();
            if (_showLan) DrawLanModal();

            if (_toastTimer > 0f)
            {
                DrawRect(new Rect(390, 56, 500, 34), new Color(0.04f, 0.07f, 0.16f, 0.90f));
                var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold };
                st.normal.textColor = _toastColor;
                GUI.Label(new Rect(390, 56, 500, 34), _toastText, st);
            }
        }

        private void DrawMainMenu()
        {
            DrawRect(new Rect(0, 0, 1280, 720), new Color(0.03f, 0.05f, 0.12f, 0.72f));
            DrawRect(new Rect(170, 52, 940, 616), new Color(0.05f, 0.08f, 0.18f, 0.95f));

            var title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0, 0.96f, 0.84f);
            GUI.Label(new Rect(195, 68, 640, 36), "TEHRAN CRIMES UNITY URP — LAC 3D OPEN WORLD", title);

            GUI.Label(new Rect(860, 72, 60, 26), "Name:");
            GameCatalog.Profile.PlayerName = GUI.TextField(new Rect(920, 70, 165, 30), GameCatalog.Profile.PlayerName, 18);

            // 2 Primary Spawns
            GUI.Label(new Rect(195, 118, 400, 24), "Select Spawn Point (2 Distinct Tehran Spawns):");
            for (int i = 0; i < 2; i++)
            {
                var sp = GameCatalog.Spawns[i];
                GUI.backgroundColor = _selSpawn == sp.Id ? new Color(0, 0.9f, 0.8f) : new Color(0.22f, 0.28f, 0.42f);
                if (GUI.Button(new Rect(195 + i * 450, 146, 440, 64), $"{sp.Name}\n{sp.Desc}"))
                    _selSpawn = sp.Id;
            }

            // 6 Playable Characters
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(195, 224, 400, 24), "Select Playable Character (6 Characters):");
            for (int i = 0; i < GameCatalog.Characters.Length; i++)
            {
                var ch = GameCatalog.Characters[i];
                int col = i % 3, row = i / 3;
                GUI.backgroundColor = _selChar == ch.Id ? new Color(0, 0.9f, 0.8f) : new Color(0.22f, 0.28f, 0.42f);
                if (GUI.Button(new Rect(195 + col * 300, 252 + row * 56, 290, 48), $"{ch.Name} ({ch.Role})"))
                {
                    _selChar = ch.Id;
                    _gm.Player.RebuildCharacter(ch.Id);
                }
            }

            // 5 LAC Game Modes
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(195, 378, 400, 24), "Select LAC Game Mode (5 Modes):");
            for (int i = 0; i < GameCatalog.GameModes.Length; i++)
            {
                string mid = GameCatalog.GameModes[i];
                GUI.backgroundColor = _selMode == mid ? new Color(0, 0.9f, 0.8f) : new Color(0.22f, 0.28f, 0.42f);
                if (GUI.Button(new Rect(195 + i * 179, 406, 172, 52), GameCatalog.GameModeNames[i]))
                    _selMode = mid;
            }

            // Action Buttons
            GUI.backgroundColor = new Color(0f, 0.86f, 0.78f);
            if (GUI.Button(new Rect(195, 500, 440, 66), "PLAY TEHRAN OPEN WORLD (SINGLEPLAYER)"))
            {
                GameCatalog.Profile.SpawnId = _selSpawn;
                GameCatalog.Profile.CharacterId = _selChar;
                GameCatalog.Save();
                _showMenu = false;
                _gm.StartMode(_selMode, _selSpawn);
            }

            GUI.backgroundColor = new Color(0.86f, 0.16f, 0.56f);
            if (GUI.Button(new Rect(650, 500, 440, 66), "WI-FI LAN MULTIPLAYER • SCAN PORT 7000"))
            {
                _showLan = true;
                _foundServers.Clear();
                LanPort7000Manager.Instance.StartWifiScan();
            }

            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(195, 588, 890, 60),
                "Features: Milad Tower, Azadi Square, Mehrabad Airport, 8 Iranian Cars (Pride, Peykan, Samand, Pars ELX, Dena+ Turbo, Nissan Blue, Taxi, Police), 3 Bikes, Bell-412 Helicopter, Cessna Plane, Parts Tuning, Active Ragdoll, 9 Weapons & Port 7000 Wi-Fi Scanner.");
        }

        private void DrawInGameHud()
        {
            // Crosshair
            DrawRect(new Rect(637, 357, 6, 6), new Color(0, 0.96f, 0.84f));

            // Top-Left Minimap Radar
            DrawMinimap(new Rect(14, 14, 132, 132));
            DrawRect(new Rect(154, 14, 210, 96), new Color(0.04f, 0.07f, 0.16f, 0.82f));
            var w = GameCatalog.Weapons[_gm.Player.WeaponIdx];
            string ammoTxt = (w.IsMelee || _gm.Player.CheatInfAmmo) ? "INF" : _gm.Player.Ammo[w.Id].ToString();
            GUI.Label(new Rect(162, 18, 198, 22), "District: " + _gm.GetDistrict());
            GUI.Label(new Rect(162, 40, 198, 22), $"Weapon: {w.Name} ({ammoTxt})");
            GUI.Label(new Rect(162, 62, 198, 22), LanPort7000Manager.Instance.Mode == "offline" ? "LAN: Offline" : $"LAN :7000 ({LanPort7000Manager.Instance.PlayerCount}P)");
            if (_gm.CurrentMode == "zombie") GUI.Label(new Rect(162, 84, 198, 22), $"Wave {_gm.ZombieWave} | Kills: {_gm.ZombieKills}");
            else if (_gm.CurrentMode == "tdm") GUI.Label(new Rect(162, 84, 198, 22), $"Azadi {_gm.TdmAzadi} - {_gm.TdmMilad} Milad");
            else if (_gm.CurrentMode == "soccer") GUI.Label(new Rect(162, 84, 198, 22), $"Soccer {_gm.SoccerBlue} - {_gm.SoccerRed}");

            // Top-Right LAC Toolbar
            GUI.backgroundColor = new Color(0.10f, 0.16f, 0.30f, 0.9f);
            if (GUI.Button(new Rect(640, 12, 86, 36), "Phone")) { CloseModals(); _showPhone = true; }
            if (GUI.Button(new Rect(730, 12, 84, 36), "Tuning")) { CloseModals(); _showTuning = true; }
            if (GUI.Button(new Rect(818, 12, 74, 36), "Cam")) _gm.Player.ToggleCameraMode();
            if (GUI.Button(new Rect(896, 12, 74, 36), "SlowMo")) _gm.Player.ToggleSlowMo();
            if (GUI.Button(new Rect(974, 12, 80, 36), "Ragdoll")) _gm.Player.TriggerRagdoll();
            if (GUI.Button(new Rect(1058, 12, 82, 36), "LAN 7000")) { CloseModals(); _showLan = true; }
            if (GUI.Button(new Rect(1144, 12, 56, 36), ProceduralAudioManager.Instance.Muted ? "Mute" : "SFX")) ProceduralAudioManager.Instance.Muted = !ProceduralAudioManager.Instance.Muted;
            if (GUI.Button(new Rect(1204, 12, 64, 36), "Menu")) _showMenu = true;

            // Stats Box (Cash, Wanted, HP, Armor, Nitro)
            DrawRect(new Rect(1024, 56, 242, 82), new Color(0.04f, 0.07f, 0.16f, 0.84f));
            GUI.Label(new Rect(1034, 60, 225, 22), $"Cash: {GameCatalog.Profile.Cash:N0} T | Stars: {_gm.WantedLevel}");
            DrawBar(new Rect(1034, 86, 222, 12), _gm.Player.Hp / Mathf.Max(1f, _gm.Player.MaxHp), new Color(0.16f, 0.82f, 0.36f));
            DrawBar(new Rect(1034, 102, 222, 12), _gm.Player.Armor / 100f, new Color(0.22f, 0.72f, 0.98f));
            DrawBar(new Rect(1034, 118, 222, 12), _gm.Player.Nitro / 100f, new Color(0.68f, 0.32f, 0.98f));

            // Speedometer & Altimeter when inside Vehicle
            bool inVeh = _gm.Player.ActiveVehicle != null;
            bool isAir = inVeh && (_gm.Player.ActiveVehicle.Spec.Category == VehicleCategory.Helicopter || _gm.Player.ActiveVehicle.Spec.Category == VehicleCategory.Plane);
            if (inVeh)
            {
                DrawRect(new Rect(490, 590, 300, 44), new Color(0.04f, 0.08f, 0.18f, 0.88f));
                string altTxt = isAir ? $" | ALT {(int)_gm.Player.transform.position.y}m" : "";
                var spSt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold };
                spSt.normal.textColor = new Color(0, 0.96f, 0.84f);
                GUI.Label(new Rect(490, 590, 300, 44), $"{_gm.Player.ActiveVehicle.Spec.Name} • {(int)_gm.Player.ActiveVehicle.SpeedKmh} KM/H{altTxt}", spSt);
            }

            // Virtual Left Joystick Visual
            DrawRect(new Rect(_joyCenter.x - JoyRadius, _joyCenter.y - JoyRadius, JoyRadius * 2f, JoyRadius * 2f), new Color(1, 1, 1, 0.12f));
            DrawRect(new Rect(_joyCenter.x + _joyOffset.x - 24f, _joyCenter.y + _joyOffset.y - 24f, 48f, 48f), new Color(0, 0.92f, 0.88f, 0.85f));

            // Bottom Weapon Strip (9 Weapons)
            for (int i = 0; i < GameCatalog.Weapons.Length; i++)
            {
                GUI.backgroundColor = i == _gm.Player.WeaponIdx ? new Color(0, 0.9f, 0.8f) : new Color(0.12f, 0.16f, 0.28f, 0.86f);
                if (GUI.Button(new Rect(275 + i * 74, 666, 70, 40), GameCatalog.Weapons[i].Icon))
                    _gm.Player.SelectWeapon(i);
            }

            // Right Touch Action Cluster (Multi-Touch Compatible!)
            GUI.backgroundColor = new Color(0.08f, 0.26f, 0.38f, 0.92f);
            if (GUI.Button(new Rect(1192, 480, 74, 62), inVeh ? "EXIT" : "ENTER")) _gm.ToggleEnterExitVehicle();

            GUI.backgroundColor = new Color(0.46f, 0.16f, 0.72f, 0.92f);
            _gm.Player.BtnBoost = GUI.RepeatButton(new Rect(1110, 552, 74, 62), "NITRO");

            GUI.backgroundColor = new Color(0.14f, 0.22f, 0.36f, 0.92f);
            bool jp = GUI.RepeatButton(new Rect(1192, 552, 74, 62), inVeh ? (isAir ? "UP" : "DRIFT") : "JUMP");
            _gm.Player.BtnJump = jp; _gm.Player.BtnHandbrake = jp;

            if (isAir)
            {
                GUI.backgroundColor = new Color(0.06f, 0.45f, 0.65f, 0.92f);
                _gm.Player.BtnAltUp = GUI.RepeatButton(new Rect(1028, 480, 74, 62), "ALT +");
                _gm.Player.BtnAltDown = GUI.RepeatButton(new Rect(1028, 552, 74, 62), "ALT -");
            }
            else { _gm.Player.BtnAltUp = false; _gm.Player.BtnAltDown = false; }

            if (!inVeh && w.HasZoom)
            {
                GUI.backgroundColor = new Color(0.06f, 0.55f, 0.50f, 0.92f);
                if (GUI.Button(new Rect(1110, 480, 74, 62), "ZOOM")) _gm.Player.ToggleSniperZoom();
            }

            GUI.backgroundColor = new Color(0.86f, 0.12f, 0.28f, 0.95f);
            string fireLbl = inVeh ? (isAir ? "ROCKET" : "HORN") : (w.IsMelee ? "PUNCH" : "FIRE");
            _gm.Player.BtnFire = GUI.RepeatButton(new Rect(1182, 624, 86, 80), fireLbl);

            // LAN Chat overlay when online
            if (LanPort7000Manager.Instance.Mode != "offline")
            {
                DrawRect(new Rect(14, 380, 260, 140), new Color(0.04f, 0.06f, 0.14f, 0.80f));
                string joined = string.Join("\n", _chatLines);
                GUI.Label(new Rect(20, 384, 248, 96), joined);
                _chatInput = GUI.TextField(new Rect(20, 486, 185, 28), _chatInput, 80);
                if (GUI.Button(new Rect(210, 486, 58, 28), "Send") && !string.IsNullOrWhiteSpace(_chatInput))
                {
                    AddChatLine(GameCatalog.Profile.PlayerName, _chatInput);
                    LanPort7000Manager.Instance.SendPacket(new LanPacket { type = "CHAT", name = GameCatalog.Profile.PlayerName, text = _chatInput });
                    _chatInput = "";
                }
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawMinimap(Rect r)
        {
            DrawRect(r, new Color(0.04f, 0.06f, 0.14f, 0.90f));
            Vector2 c = r.center;
            float sc = 0.06f;
            Vector3 p = _gm.Player.transform.position;
            void Dot(float wx, float wz, Color col, float sz)
            {
                float x = c.x + (wx - p.x) * sc;
                float y = c.y + (wz - p.z) * sc;
                if (x >= r.x && x <= r.xMax - sz && y >= r.y && y <= r.yMax - sz)
                    DrawRect(new Rect(x - sz * 0.5f, y - sz * 0.5f, sz, sz), col);
            }
            Dot(0, 0, Color.cyan, 8);
            Dot(GameCatalog.MiladPos.x, GameCatalog.MiladPos.z, new Color(1, 0.2f, 0.6f), 8);
            Dot(GameCatalog.AirportPos.x, GameCatalog.AirportPos.z, Color.green, 7);
            Dot(GameCatalog.StadiumPos.x, GameCatalog.StadiumPos.z, Color.yellow, 7);
            foreach (var g in GameCatalog.GaragePositions) Dot(g.x, g.z, new Color(1, 0.6f, 0), 6);
            DrawRect(new Rect(c.x - 4, c.y - 4, 8, 8), Color.white);
        }

        private void DrawBar(Rect r, float frac, Color col)
        {
            DrawRect(r, new Color(1, 1, 1, 0.14f));
            DrawRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), col);
        }

        private void DrawPhoneModal()
        {
            DrawRect(new Rect(330, 84, 620, 550), new Color(0.05f, 0.08f, 0.18f, 0.96f));
            GUI.Label(new Rect(350, 96, 400, 28), "LAC SMARTPHONE — TEHRAN CRIMES");
            if (GUI.Button(new Rect(860, 94, 75, 30), "Close")) _showPhone = false;

            string[] tabs = { "Vehicles", "Spawns", "Chars", "Editor", "Cheats", "Modes" };
            for (int i = 0; i < tabs.Length; i++)
            {
                GUI.backgroundColor = _phoneTab == i ? Color.cyan : Color.gray;
                if (GUI.Button(new Rect(345 + i * 98, 134, 94, 34), tabs[i])) _phoneTab = i;
            }
            GUI.backgroundColor = Color.white;

            _scrollPos = GUI.BeginScrollView(new Rect(345, 178, 590, 440), _scrollPos, new Rect(0, 0, 565, 580));
            if (_phoneTab == 0)
            {
                for (int i = 0; i < GameCatalog.Vehicles.Length; i++)
                {
                    var v = GameCatalog.Vehicles[i];
                    if (GUI.Button(new Rect((i % 2) * 282, (i / 2) * 48, 274, 42), $"{v.Name} ({v.Category})"))
                    { _gm.SpawnVehicleInFront(v.Id); _showPhone = false; }
                }
            }
            else if (_phoneTab == 1)
            {
                for (int i = 0; i < GameCatalog.Spawns.Length; i++)
                {
                    var s = GameCatalog.Spawns[i];
                    if (GUI.Button(new Rect(0, i * 52, 560, 44), s.Name + " — " + s.Desc))
                    { _gm.TeleportToSpawn(s.Id); _showPhone = false; }
                }
            }
            else if (_phoneTab == 2)
            {
                for (int i = 0; i < GameCatalog.Characters.Length; i++)
                {
                    var c = GameCatalog.Characters[i];
                    if (GUI.Button(new Rect((i % 2) * 282, (i / 2) * 52, 274, 44), $"{c.Name} ({c.Role})"))
                    { _gm.Player.RebuildCharacter(c.Id); ShowToast("Character: " + c.Name, Color.cyan); _showPhone = false; }
                }
            }
            else if (_phoneTab == 3)
            {
                if (GUI.Button(new Rect(0, 0, 560, 48), "Place Stunt Ramp Ahead")) { _gm.SpawnSandboxProp("ramp"); _showPhone = false; }
                if (GUI.Button(new Rect(0, 56, 560, 48), "Place Explosive Barrel Ahead")) { _gm.SpawnSandboxProp("barrel"); _showPhone = false; }
                if (GUI.Button(new Rect(0, 112, 560, 48), "Summon Giant Soccer Ball")) { _gm.SpawnSandboxProp("ball"); _showPhone = false; }
            }
            else if (_phoneTab == 4)
            {
                if (GUI.Button(new Rect(0, 0, 274, 44), "+100,000 Free Cash")) { GameCatalog.Profile.Cash += 100000; GameCatalog.Save(); ShowToast("+100,000 Cash!", Color.yellow); }
                if (GUI.Button(new Rect(282, 0, 274, 44), "Full Heal + Refill Ammo")) { _gm.Player.Hp = _gm.Player.MaxHp; _gm.Player.Armor = 100f; _gm.Player.RefillAmmo(); ShowToast("Restored!", Color.green); }
                if (GUI.Button(new Rect(0, 52, 274, 44), "God Mode: " + _gm.Player.CheatGod)) _gm.Player.CheatGod = !_gm.Player.CheatGod;
                if (GUI.Button(new Rect(282, 52, 274, 44), "Inf Ammo: " + _gm.Player.CheatInfAmmo)) _gm.Player.CheatInfAmmo = !_gm.Player.CheatInfAmmo;
                if (GUI.Button(new Rect(0, 104, 274, 44), "Moon Gravity: " + _gm.Player.CheatMoonGravity)) _gm.Player.CheatMoonGravity = !_gm.Player.CheatMoonGravity;
                if (GUI.Button(new Rect(282, 104, 274, 44), "Super Jump: " + _gm.Player.CheatSuperJump)) _gm.Player.CheatSuperJump = !_gm.Player.CheatSuperJump;
                if (GUI.Button(new Rect(0, 160, 180, 44), "Time: Day")) UltraGraphicsManager.Instance.SetTimeOfDay("day");
                if (GUI.Button(new Rect(188, 160, 180, 44), "Time: Sunset")) UltraGraphicsManager.Instance.SetTimeOfDay("sunset");
                if (GUI.Button(new Rect(376, 160, 180, 44), "Time: Night")) UltraGraphicsManager.Instance.SetTimeOfDay("night");
                if (GUI.Button(new Rect(0, 212, 274, 44), "Rain ON")) UltraGraphicsManager.Instance.SetRain(true);
                if (GUI.Button(new Rect(282, 212, 274, 44), "Rain OFF")) UltraGraphicsManager.Instance.SetRain(false);
                if (GUI.Button(new Rect(0, 264, 556, 44), "Clear Wanted Stars")) { _gm.WantedLevel = 0; ShowToast("Wanted Cleared!", Color.green); }
            }
            else if (_phoneTab == 5)
            {
                for (int i = 0; i < GameCatalog.GameModes.Length; i++)
                {
                    if (GUI.Button(new Rect(0, i * 52, 560, 44), GameCatalog.GameModeNames[i]))
                    { _gm.StartMode(GameCatalog.GameModes[i], _selSpawn); _showPhone = false; }
                }
            }
            GUI.EndScrollView();
        }

        private void DrawTuningModal()
        {
            DrawRect(new Rect(300, 84, 680, 560), new Color(0.05f, 0.08f, 0.18f, 0.96f));
            GUI.Label(new Rect(320, 96, 460, 28), "TEHRAN TUNING & PARTS UPGRADE GARAGE");
            if (GUI.Button(new Rect(890, 94, 75, 30), "Close")) _showTuning = false;

            var veh = _gm.GetActiveOrNearbyVehicle();
            if (veh == null) { GUI.Label(new Rect(320, 150, 620, 40), "Enter or stand near any Iranian Car, Bike, Helicopter or Airplane first!"); return; }

            var t = GameCatalog.GetTuning(veh.Spec.Id);
            GUI.Label(new Rect(320, 134, 620, 26), $"Vehicle: {veh.Spec.Name}   |   Cash: {GameCatalog.Profile.Cash:N0}");

            string[] keys = { "engine", "turbo", "brakes", "armor", "suspension" };
            string[] names = { "Engine Power & Top Speed", "Turbo & Nitro NOS", "Brakes & Drift Handling", "Chassis Armor HP", "Sport Suspension Height" };
            int[] lvls = { t.Engine, t.Turbo, t.Brakes, t.Armor, t.Suspension };
            for (int i = 0; i < keys.Length; i++)
            {
                GUI.Label(new Rect(320, 174 + i * 44, 340, 32), $"{names[i]} — Lv.{lvls[i]}/5");
                if (GUI.Button(new Rect(690, 170 + i * 44, 270, 36), lvls[i] >= 5 ? "MAX LEVEL" : $"Upgrade ({lvls[i] * 15000:N0})"))
                    _gm.UpgradeVehiclePart(veh, keys[i]);
            }

            GUI.Label(new Rect(320, 402, 200, 24), "Metallic Clearcoat Paint:");
            for (int i = 0; i < GameCatalog.PaintPalette.Length; i++)
            {
                GUI.backgroundColor = GameCatalog.Hex(GameCatalog.PaintPalette[i]);
                if (GUI.Button(new Rect(320 + i * 64, 428, 56, 36), ""))
                { t.PaintHex = GameCatalog.PaintPalette[i]; GameCatalog.Save(); veh.ApplyTuning(t); }
            }

            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(320, 474, 200, 24), "Underbody Neon Glow:");
            for (int i = 0; i < GameCatalog.NeonPalette.Length; i++)
            {
                string nh = GameCatalog.NeonPalette[i];
                GUI.backgroundColor = nh == "none" ? Color.gray : GameCatalog.Hex(nh);
                if (GUI.Button(new Rect(320 + i * 96, 500, 88, 36), nh == "none" ? "OFF" : "NEON"))
                { t.NeonHex = nh; GameCatalog.Save(); veh.ApplyTuning(t); }
            }

            GUI.backgroundColor = Color.cyan;
            if (GUI.Button(new Rect(320, 558, 310, 52), t.Spoiler ? "Remove Carbon GT Spoiler" : "Install Carbon GT Spoiler"))
            { t.Spoiler = !t.Spoiler; GameCatalog.Save(); veh.ApplyTuning(t); }
            if (GUI.Button(new Rect(650, 558, 310, 52), "Full Free Repair"))
            { veh.Hp = veh.MaxHp; ShowToast("Fully Repaired!", Color.green); }
            GUI.backgroundColor = Color.white;
        }

        private void DrawLanModal()
        {
            DrawRect(new Rect(280, 76, 720, 570), new Color(0.05f, 0.08f, 0.18f, 0.96f));
            GUI.Label(new Rect(300, 88, 500, 28), "WI-FI LAN MULTIPLAYER & SUBNET SCANNER (PORT 7000)");
            if (GUI.Button(new Rect(910, 86, 75, 30), "Close")) _showLan = false;

            string ip = LanPort7000Manager.Instance.GetLocalIPv4();
            string sub = LanPort7000Manager.Instance.GetSubnetBase(ip) + ".0/24";
            GUI.Label(new Rect(300, 124, 680, 44), $"Local IP: {ip}  |  Wi-Fi Range: {sub}  |  Port: 7000  |  Mode: {LanPort7000Manager.Instance.Mode}\nREST API: http://{ip}:7000/api/info");

            GUI.backgroundColor = new Color(0, 0.85f, 0.78f);
            if (GUI.Button(new Rect(300, 176, 680, 44), "SCAN CONNECTED WI-FI RANGE ON PORT 7000"))
            {
                _foundServers.Clear();
                LanPort7000Manager.Instance.StartWifiScan();
            }
            GUI.backgroundColor = Color.white;
            DrawBar(new Rect(300, 228, 680, 12), _scanPercent / 100f, Color.cyan);
            GUI.Label(new Rect(300, 244, 680, 24), _scanStatus);

            for (int i = 0; i < Mathf.Min(4, _foundServers.Count); i++)
            {
                var s = _foundServers[i];
                GUI.Label(new Rect(300, 276 + i * 42, 490, 34), $"{s.room} — {s.ip}:7000 ({s.players}/{s.maxPlayers}) {s.pingMs}ms");
                if (GUI.Button(new Rect(810, 274 + i * 42, 170, 34), "JOIN :7000"))
                {
                    LanPort7000Manager.Instance.ConnectToHost(s.ip, 7000);
                    _showLan = false; _showMenu = false; _gm.StartMode(_selMode, _selSpawn);
                }
            }

            GUI.Label(new Rect(300, 456, 300, 24), "Host Server on Port 7000:");
            _roomInput = GUI.TextField(new Rect(300, 484, 420, 36), _roomInput);
            GUI.backgroundColor = new Color(0.86f, 0.16f, 0.56f);
            if (GUI.Button(new Rect(730, 484, 250, 36), "START HOST (:7000)"))
            {
                if (LanPort7000Manager.Instance.StartHost(_roomInput, _selMode))
                { _showLan = false; _showMenu = false; _gm.StartMode(_selMode, _selSpawn); }
                else ShowToast("Port 7000 already busy!", Color.red);
            }

            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(300, 532, 300, 24), "Manual IP Connect (Port 7000):");
            _manualIp = GUI.TextField(new Rect(300, 560, 420, 36), _manualIp);
            if (GUI.Button(new Rect(730, 560, 250, 36), "CONNECT :7000"))
            {
                LanPort7000Manager.Instance.ConnectToHost(_manualIp, 7000);
                _showLan = false; _showMenu = false; _gm.StartMode(_selMode, _selSpawn);
            }

            if (LanPort7000Manager.Instance.Mode != "offline" && GUI.Button(new Rect(300, 604, 680, 32), "Disconnect / Stop Port 7000 Server"))
                LanPort7000Manager.Instance.StopAll();
        }

        private void CloseModals() { _showPhone = false; _showTuning = false; _showLan = false; }
    }
}
