using System;
using System.Collections.Generic;
using UnityEngine;

namespace TehranCrimes.Core
{
    public enum VehicleCategory { Car, Bike, Helicopter, Plane }

    [Serializable]
    public class SpawnSpec
    {
        public string Id;
        public string Name;
        public string ShortName;
        public string Desc;
        public Vector3 Position;
        public float Yaw;
        public bool IsPrimary;
    }

    [Serializable]
    public class CharacterSpec
    {
        public string Id;
        public string Name;
        public string Role;
        public Color Jacket;
        public Color Pants;
        public Color Skin;
        public Color Hair;
        public Color Accent;
        public bool HasVisor;
        public float SpeedMult;
        public float BonusHp;
    }

    [Serializable]
    public class VehicleSpec
    {
        public string Id;
        public string Name;
        public VehicleCategory Category;
        public string ModelResource;
        public string DefaultColorHex;
        public float MotorTorque;
        public float MaxSpeed;
        public float BaseHp;
        public float WheelX = 0.92f;
        public float WheelFrontZ = 1.40f;
        public float WheelRearZ = -1.38f;
        public bool IsPolice;
    }

    [Serializable]
    public class WeaponSpec
    {
        public string Id;
        public string Name;
        public string Icon;
        public bool IsMelee;
        public bool IsAuto;
        public bool HasZoom;
        public bool IsExplosive;
        public bool IsGrenade;
        public float FireRate;
        public float Damage;
        public float Range;
        public float Knockback;
        public int Pellets = 1;
        public float Spread;
        public float BlastRadius;
        public int StartAmmo;
    }

    [Serializable]
    public class VehicleTuningData
    {
        public string VehicleId;
        public int Engine = 1;
        public int Turbo = 1;
        public int Brakes = 1;
        public int Armor = 1;
        public int Suspension = 2;
        public string PaintHex = "#FFFFFF";
        public string NeonHex = "none";
        public bool Spoiler;
    }

    [Serializable]
    public class SaveProfile
    {
        public string PlayerName = "TehranPlayer";
        public int Cash = 350000;
        public string CharacterId = "arash";
        public string SpawnId = "azadi";
        public List<VehicleTuningData> Tunings = new List<VehicleTuningData>();
    }

    public static class GameCatalog
    {
        public const int GamePort = 7000;
        public const float WorldHalf = 1500f;
        public const float RoadWidth = 36f;
        public static readonly float[] RoadX = { -1040f, -520f, 0f, 520f, 1040f };
        public static readonly float[] RoadZ = { -1040f, -520f, 0f, 520f, 1040f };

        public static readonly Vector3 AzadiPos = new Vector3(0f, 0f, 0f);
        public static readonly Vector3 MiladPos = new Vector3(-520f, 0f, -760f);
        public static readonly Vector3 AirportPos = new Vector3(-980f, 0f, 520f);
        public static readonly Vector3 StadiumPos = new Vector3(520f, 0f, 260f);

        public static readonly Vector3[] GaragePositions =
        {
            new Vector3(235f, 0f, 55f),
            new Vector3(-280f, 0f, -560f)
        };
        public static readonly string[] GarageNames = { "Azadi Tuning Garage", "Milad Tuning Garage" };

        public static readonly Vector3[] RaceCheckpoints =
        {
            new Vector3(0, 4, 155), new Vector3(0, 4, 520), new Vector3(520, 4, 520),
            new Vector3(520, 4, 0), new Vector3(520, 4, -520), new Vector3(0, 4, -520),
            new Vector3(-520, 4, -520), new Vector3(-1040, 4, -520), new Vector3(-1040, 4, 0),
            new Vector3(-520, 4, 0), new Vector3(-210, 4, 0), new Vector3(0, 4, 155)
        };

        public static readonly SpawnSpec[] Spawns =
        {
            new SpawnSpec { Id = "azadi", Name = "Spawn 1: Azadi Square", ShortName = "Azadi Square", Desc = "Central Tehran, Iranian Cars, Tuning & Stadium", Position = new Vector3(0f, 1.2f, 128f), Yaw = 180f, IsPrimary = true },
            new SpawnSpec { Id = "milad", Name = "Spawn 2: Milad Tower", ShortName = "Milad Tower", Desc = "North Tehran Skyline, Helipad & Sport Cars", Position = new Vector3(-520f, 1.2f, -642f), Yaw = 180f, IsPrimary = true },
            new SpawnSpec { Id = "airport", Name = "Mehrabad Airport (Plane & Heli)", ShortName = "Mehrabad Airport", Desc = "Cessna Runway & Helipad", Position = new Vector3(-930f, 1.2f, 620f), Yaw = 180f, IsPrimary = false },
            new SpawnSpec { Id = "stadium", Name = "Azadi Soccer Stadium (LAC)", ShortName = "Azadi Stadium", Desc = "Car & Foot Soccer Arena", Position = new Vector3(520f, 1.2f, 368f), Yaw = 180f, IsPrimary = false },
            new SpawnSpec { Id = "garage", Name = "Tehran Tuning Garage", ShortName = "Tuning Garage", Desc = "Upgrade Parts & Paint", Position = new Vector3(235f, 1.2f, 84f), Yaw = 180f, IsPrimary = false }
        };

        public static readonly CharacterSpec[] Characters =
        {
            new CharacterSpec { Id = "arash", Name = "Arash (Racer)", Role = "Street Racer", Jacket = Hex("#d90429"), Pants = Hex("#1e293b"), Skin = Hex("#e7b999"), Hair = Hex("#111111"), Accent = Color.white, SpeedMult = 1.06f, BonusHp = 0f },
            new CharacterSpec { Id = "sara", Name = "Sara (Agent)", Role = "Tactical Ops", Jacket = Hex("#18181b"), Pants = Hex("#27272a"), Skin = Hex("#f1c7a6"), Hair = Hex("#3b1f14"), Accent = Hex("#00e5ff"), HasVisor = true, SpeedMult = 1.09f, BonusHp = 15f },
            new CharacterSpec { Id = "mamad", Name = "Mamad Shoti", Role = "Tehran Mechanic", Jacket = Hex("#1d4ed8"), Pants = Hex("#1e3a8a"), Skin = Hex("#dca580"), Hair = Hex("#1f1f1f"), Accent = Hex("#facc15"), SpeedMult = 1.02f, BonusHp = 25f },
            new CharacterSpec { Id = "kazemi", Name = "Officer Kazemi", Role = "Tehran Police", Jacket = Hex("#0f766e"), Pants = Hex("#134e4a"), Skin = Hex("#e2b08d"), Hair = Hex("#1e293b"), Accent = Hex("#fbbf24"), HasVisor = true, SpeedMult = 1.04f, BonusHp = 30f },
            new CharacterSpec { Id = "rad", Name = "Captain Rad", Role = "Ace Pilot", Jacket = Hex("#7c2d12"), Pants = Hex("#334155"), Skin = Hex("#e7bc98"), Hair = Hex("#0f172a"), Accent = Hex("#f97316"), HasVisor = true, SpeedMult = 1.05f, BonusHp = 20f },
            new CharacterSpec { Id = "cyber", Name = "Cyber Ghost", Role = "Future Spec-Ops", Jacket = Hex("#111827"), Pants = Hex("#0f172a"), Skin = Hex("#d6b4a1"), Hair = Hex("#00f5d4"), Accent = Hex("#ff2e93"), HasVisor = true, SpeedMult = 1.12f, BonusHp = 25f }
        };

        public static readonly VehicleSpec[] Vehicles =
        {
            new VehicleSpec { Id = "pride131", Name = "Pride 131", Category = VehicleCategory.Car, ModelResource = "Models/car_pride131", DefaultColorHex = "#f8fafc", MotorTorque = 1550f, MaxSpeed = 44f, BaseHp = 145f, WheelX = 0.86f, WheelFrontZ = 1.28f, WheelRearZ = -1.26f },
            new VehicleSpec { Id = "peykan", Name = "Peykan Javanan", Category = VehicleCategory.Car, ModelResource = "Models/car_peykan", DefaultColorHex = "#f59e0b", MotorTorque = 1500f, MaxSpeed = 42f, BaseHp = 180f, WheelX = 0.88f, WheelFrontZ = 1.34f, WheelRearZ = -1.32f },
            new VehicleSpec { Id = "samand", Name = "Samand LX", Category = VehicleCategory.Car, ModelResource = "Models/car_samand", DefaultColorHex = "#cbd5e1", MotorTorque = 1850f, MaxSpeed = 50f, BaseHp = 210f },
            new VehicleSpec { Id = "pars_elx", Name = "Peugeot Pars ELX Shoti", Category = VehicleCategory.Car, ModelResource = "Models/car_pars_elx", DefaultColorHex = "#ffffff", MotorTorque = 2450f, MaxSpeed = 66f, BaseHp = 200f, WheelFrontZ = 1.42f, WheelRearZ = -1.40f },
            new VehicleSpec { Id = "dena_turbo", Name = "Dena+ Turbo", Category = VehicleCategory.Car, ModelResource = "Models/car_dena_turbo", DefaultColorHex = "#dc2626", MotorTorque = 2650f, MaxSpeed = 70f, BaseHp = 225f, WheelX = 0.94f, WheelFrontZ = 1.44f, WheelRearZ = -1.40f },
            new VehicleSpec { Id = "nissan_blue", Name = "Nissan Blue Zamyad", Category = VehicleCategory.Car, ModelResource = "Models/car_nissan_blue", DefaultColorHex = "#1d4ed8", MotorTorque = 2350f, MaxSpeed = 52f, BaseHp = 400f, WheelX = 0.98f, WheelFrontZ = 1.46f, WheelRearZ = -1.45f },
            new VehicleSpec { Id = "taxi", Name = "Tehran Yellow Taxi", Category = VehicleCategory.Car, ModelResource = "Models/car_taxi", DefaultColorHex = "#facc15", MotorTorque = 1900f, MaxSpeed = 52f, BaseHp = 190f },
            new VehicleSpec { Id = "police", Name = "Tehran Police 110", Category = VehicleCategory.Car, ModelResource = "Models/car_police", DefaultColorHex = "#f8fafc", MotorTorque = 2600f, MaxSpeed = 68f, BaseHp = 270f, IsPolice = true },
            new VehicleSpec { Id = "honda125", Name = "Honda CG 125", Category = VehicleCategory.Bike, ModelResource = "Models/bike_honda125", DefaultColorHex = "#e11d48", MotorTorque = 42f, MaxSpeed = 50f, BaseHp = 110f },
            new VehicleSpec { Id = "superbike", Name = "Superbike R1000", Category = VehicleCategory.Bike, ModelResource = "Models/bike_superbike", DefaultColorHex = "#06b6d4", MotorTorque = 62f, MaxSpeed = 76f, BaseHp = 125f },
            new VehicleSpec { Id = "dirtbike", Name = "Dirt Cross 250", Category = VehicleCategory.Bike, ModelResource = "Models/bike_dirtbike", DefaultColorHex = "#22c55e", MotorTorque = 48f, MaxSpeed = 56f, BaseHp = 130f },
            new VehicleSpec { Id = "helicopter", Name = "Tehran Bell-412 Heli", Category = VehicleCategory.Helicopter, ModelResource = "Models/helicopter_bell412", DefaultColorHex = "#1e293b", MotorTorque = 40f, MaxSpeed = 64f, BaseHp = 360f },
            new VehicleSpec { Id = "airplane", Name = "Cessna 172 Airplane", Category = VehicleCategory.Plane, ModelResource = "Models/plane_cessna", DefaultColorHex = "#f8fafc", MotorTorque = 48f, MaxSpeed = 90f, BaseHp = 320f }
        };

        public static readonly WeaponSpec[] Weapons =
        {
            new WeaponSpec { Id = "fist", Name = "Fists & Kicks", Icon = "PUNCH", IsMelee = true, FireRate = 0.28f, Damage = 32f, Range = 4.2f, Knockback = 18f, StartAmmo = -1 },
            new WeaponSpec { Id = "bat", Name = "Baseball Bat", Icon = "BAT", IsMelee = true, FireRate = 0.42f, Damage = 50f, Range = 5.0f, Knockback = 28f, StartAmmo = -1 },
            new WeaponSpec { Id = "pistol", Name = "9mm Pistol", Icon = "9MM", FireRate = 0.22f, Damage = 34f, Range = 150f, Spread = 0.015f, StartAmmo = 96 },
            new WeaponSpec { Id = "smg", Name = "Micro SMG", Icon = "SMG", IsAuto = true, FireRate = 0.085f, Damage = 21f, Range = 130f, Spread = 0.042f, StartAmmo = 220 },
            new WeaponSpec { Id = "ak47", Name = "AK-47 Rifle", Icon = "AK47", IsAuto = true, FireRate = 0.11f, Damage = 36f, Range = 190f, Spread = 0.024f, StartAmmo = 180 },
            new WeaponSpec { Id = "shotgun", Name = "Pump Shotgun", Icon = "SHG", FireRate = 0.62f, Damage = 22f, Range = 75f, Pellets = 6, Spread = 0.09f, Knockback = 16f, StartAmmo = 42 },
            new WeaponSpec { Id = "sniper", Name = "Dragunov Sniper", Icon = "SNP", HasZoom = true, FireRate = 0.88f, Damage = 125f, Range = 380f, Spread = 0.002f, StartAmmo = 30 },
            new WeaponSpec { Id = "rpg", Name = "RPG-7 Launcher", Icon = "RPG", IsExplosive = true, FireRate = 1.2f, Damage = 230f, Range = 260f, BlastRadius = 22f, StartAmmo = 12 },
            new WeaponSpec { Id = "grenade", Name = "Frag Grenade", Icon = "GRN", IsGrenade = true, FireRate = 0.85f, Damage = 195f, Range = 75f, BlastRadius = 18f, StartAmmo = 14 }
        };

        public static readonly string[] PaintPalette =
        {
            "#f8fafc", "#18181b", "#dc2626", "#1d4ed8", "#f59e0b",
            "#16a34a", "#06b6d4", "#7c3aed", "#ec4899", "#94a3b8"
        };

        public static readonly string[] NeonPalette =
        {
            "none", "#00f5d4", "#ff2244", "#a855f7", "#facc15", "#22ff66"
        };

        public static readonly string[] GameModes = { "freeroam", "tdm", "zombie", "race", "soccer" };
        public static readonly string[] GameModeNames = { "Free Roam", "Team Deathmatch", "Zombie Survival", "Tehran Race", "LAC Soccer" };

        private const string PrefKey = "TehranCrimesUnity_Save_v1";
        private static SaveProfile _profile;

        public static SaveProfile Profile
        {
            get
            {
                if (_profile == null) LoadSave();
                return _profile;
            }
        }

        public static void LoadSave()
        {
            string raw = PlayerPrefs.GetString(PrefKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try { _profile = JsonUtility.FromJson<SaveProfile>(raw); }
                catch { _profile = new SaveProfile(); }
            }
            if (_profile == null) _profile = new SaveProfile();
            if (_profile.Tunings == null) _profile.Tunings = new List<VehicleTuningData>();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(Profile));
            PlayerPrefs.Save();
        }

        public static VehicleTuningData GetTuning(string vehId)
        {
            var p = Profile;
            for (int i = 0; i < p.Tunings.Count; i++)
                if (p.Tunings[i].VehicleId == vehId) return p.Tunings[i];
            var spec = GetVehicle(vehId);
            var t = new VehicleTuningData { VehicleId = vehId, PaintHex = spec.DefaultColorHex };
            p.Tunings.Add(t);
            return t;
        }

        public static VehicleSpec GetVehicle(string id)
        {
            foreach (var v in Vehicles) if (v.Id == id) return v;
            return Vehicles[0];
        }

        public static CharacterSpec GetCharacter(string id)
        {
            foreach (var c in Characters) if (c.Id == id) return c;
            return Characters[0];
        }

        public static SpawnSpec GetSpawn(string id)
        {
            foreach (var s in Spawns) if (s.Id == id) return s;
            return Spawns[0];
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }
    }
}
