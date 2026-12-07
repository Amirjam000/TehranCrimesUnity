using System.Collections.Generic;
using UnityEngine;
using TehranCrimes.Core;

namespace TehranCrimes.World
{
    /// <summary>
    /// Builds the 3000x3000 Greater Tehran Open-World City in Unity URP:
    /// Azadi Square & Marble Arch, Milad Tower (336m), Mehrabad Airport,
    /// Azadi Soccer Stadium + Physics Ball, 2 Neon Tuning Garages,
    /// Snow-Capped Alborz Mountains, Glowing Skyscrapers, Valiasr Trees & Stunt Ramps.
    /// </summary>
    public class TehranCityBuilder : MonoBehaviour
    {
        public Light MiladBeaconLight;
        public Rigidbody SoccerBall;
        public GameObject RaceCheckpointRing;
        public readonly List<Transform> GarageRings = new List<Transform>();
        public readonly List<Rigidbody> ExplosiveBarrels = new List<Rigidbody>();

        private UltraGraphicsManager G => UltraGraphicsManager.Instance;

        public void BuildCity()
        {
            BuildGroundAndHighways();
            BuildAzadiSquare();
            BuildMiladTower();
            BuildMehrabadAirport();
            BuildSoccerStadium();
            BuildTuningGarages();
            BuildAlborzMountains();
            BuildSkylineAndTrees();
            BuildStuntRamps();
            BuildExplosiveBarrels();
            BuildRaceRing();
            BuildCloudDeck();
        }

        private void Update()
        {
            if (MiladBeaconLight != null)
                MiladBeaconLight.intensity = 5f + 7f * Mathf.Abs(Mathf.Sin(Time.time * 3f));
            foreach (var r in GarageRings)
                if (r != null) r.Rotate(Vector3.up, 80f * Time.deltaTime);
            if (RaceCheckpointRing != null && RaceCheckpointRing.activeSelf)
                RaceCheckpointRing.transform.Rotate(Vector3.up, 110f * Time.deltaTime);
        }

        private GameObject AddBox(string name, Vector3 pos, Vector3 scale, Material mat, Vector3? rotEuler = null, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rotEuler.HasValue) go.transform.localEulerAngles = rotEuler.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void BuildGroundAndHighways()
        {
            var gMat = G.CreatePbrMat("sidewalk_paver", "sidewalk_paver_n", null, new Vector2(180, 180), 0.04f, 0.22f, 0.35f);
            AddBox("Tehran_Ground", new Vector3(0, -0.5f, 0), new Vector3(GameCatalog.WorldHalf * 2.4f, 1f, GameCatalog.WorldHalf * 2.4f), gMat, null, transform);

            float span = GameCatalog.WorldHalf * 2f;
            var roadMatNS = G.CreatePbrMat("asphalt_tehran", "asphalt_tehran_n", null, new Vector2(1, 75), 0.08f, 0.34f, 0.3f);
            var roadMatEW = G.CreatePbrMat("asphalt_tehran", "asphalt_tehran_n", null, new Vector2(1, 75), 0.08f, 0.34f, 0.3f);

            foreach (float rx in GameCatalog.RoadX)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(transform);
                q.transform.position = new Vector3(rx, 0.05f, 0f);
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(GameCatalog.RoadWidth, span, 1f);
                q.GetComponent<Renderer>().sharedMaterial = roadMatNS;
            }
            foreach (float rz in GameCatalog.RoadZ)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(transform);
                q.transform.position = new Vector3(0f, 0.07f, rz);
                q.transform.rotation = Quaternion.Euler(90f, 90f, 0f);
                q.transform.localScale = new Vector3(GameCatalog.RoadWidth, span, 1f);
                q.GetComponent<Renderer>().sharedMaterial = roadMatEW;
            }

            // Tehran Highway Streetlamps with Warm Emissive Luminaires
            var poleMat = G.CreateSolidMat(new Color(0.24f, 0.28f, 0.34f), 0.7f, 0.45f);
            var lampMat = G.CreateEmissiveMat(new Color(1.0f, 0.88f, 0.62f), 3.4f);
            for (int z = -960; z <= 960; z += 120)
            {
                if (Mathf.Abs(z) < 150) continue;
                foreach (float sx in new[] { -21f, 21f })
                {
                    AddBox("Pole", new Vector3(sx, 5.5f, z), new Vector3(0.32f, 11f, 0.32f), poleMat, null, transform);
                    AddBox("Lamp", new Vector3(sx - Mathf.Sign(sx) * 1.1f, 10.9f, z), new Vector3(2.2f, 0.32f, 0.65f), lampMat, null, transform);
                }
            }
        }

        private void BuildAzadiSquare()
        {
            var root = new GameObject("Landmark_AzadiSquare").transform;
            root.SetParent(transform);
            root.position = GameCatalog.AzadiPos;

            // Seamless Clean Asphalt Roundabout Ring
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(root, false);
            ring.transform.localPosition = new Vector3(0, 0.04f, 0);
            ring.transform.localScale = new Vector3(272f, 0.08f, 272f);
            ring.GetComponent<Renderer>().sharedMaterial = G.CreatePbrMat("asphalt_clean", "asphalt_tehran_n", null, new Vector2(18, 18), 0.08f, 0.32f, 0.25f);

            // Lush Green Roundabout Lawn
            var lawn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(lawn.GetComponent<Collider>());
            lawn.transform.SetParent(root, false);
            lawn.transform.localPosition = new Vector3(0, 0.14f, 0);
            lawn.transform.localScale = new Vector3(204f, 0.14f, 204f);
            lawn.GetComponent<Renderer>().sharedMaterial = G.CreatePbrMat("grass_lush", "grass_lush_n", null, new Vector2(16, 16), 0.02f, 0.15f, 0.4f);

            // Turquoise Persian Mosaic Inner Plaza
            var plaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(plaza.GetComponent<Collider>());
            plaza.transform.SetParent(root, false);
            plaza.transform.localPosition = new Vector3(0, 0.24f, 0);
            plaza.transform.localScale = new Vector3(124f, 0.20f, 124f);
            plaza.GetComponent<Renderer>().sharedMaterial = G.CreatePbrMat("persian_mosaic", "persian_mosaic_n", null, new Vector2(16, 16), 0.12f, 0.55f, 0.5f);

            // 4 Glowing Turquoise Reflecting Pools
            var waterMat = G.CreateEmissiveMat(new Color(0.06f, 0.78f, 0.96f), 1.3f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(pool.GetComponent<Collider>());
                pool.transform.SetParent(root, false);
                pool.transform.localPosition = new Vector3(Mathf.Cos(a) * 42f, 0.45f, Mathf.Sin(a) * 42f);
                pool.transform.localScale = new Vector3(24f, 0.35f, 24f);
                pool.GetComponent<Renderer>().sharedMaterial = waterMat;
            }

            // Sculpted Azadi Monument OBJ!
            var prefab = Resources.Load<GameObject>("Models/landmark_azadi");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, root);
                inst.transform.localPosition = new Vector3(0, 0.35f, 0);
                G.UpgradeImportedMaterials(inst);
            }

            // Pier colliders (leaving central Persian arch passable!)
            foreach (float sx in new[] { -22f, 22f })
            {
                var colGo = new GameObject("AzadiPierCollider");
                colGo.transform.SetParent(root, false);
                colGo.transform.localPosition = new Vector3(sx, 12f, 0f);
                var bc = colGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(12f, 24f, 22f);
            }

            var uplight = new GameObject("AzadiArchLight").AddComponent<Light>();
            uplight.transform.SetParent(root, false);
            uplight.transform.localPosition = new Vector3(0, 22f, 0);
            uplight.type = LightType.Point;
            uplight.color = new Color(0.12f, 0.88f, 1.0f);
            uplight.intensity = 35f;
            uplight.range = 65f;
        }

        private void BuildMiladTower()
        {
            var root = new GameObject("Landmark_MiladTower").transform;
            root.SetParent(transform);
            root.position = GameCatalog.MiladPos;

            var plaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(plaza.GetComponent<Collider>());
            plaza.transform.SetParent(root, false);
            plaza.transform.localPosition = new Vector3(0, 0.2f, 0);
            plaza.transform.localScale = new Vector3(168f, 0.26f, 168f);
            plaza.GetComponent<Renderer>().sharedMaterial = G.CreatePbrMat("azadi_marble", "azadi_marble_n", null, new Vector2(14, 14), 0.08f, 0.45f, 0.4f);

            var prefab = Resources.Load<GameObject>("Models/landmark_milad");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, root);
                inst.transform.localPosition = new Vector3(0, 0.4f, 0);
                G.UpgradeImportedMaterials(inst);
            }

            var colGo = new GameObject("MiladShaftCollider");
            colGo.transform.SetParent(root, false);
            colGo.transform.localPosition = new Vector3(0, 120f, 0);
            var cc = colGo.AddComponent<CapsuleCollider>();
            cc.radius = 22f; cc.height = 240f;

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(beacon.GetComponent<Collider>());
            beacon.transform.SetParent(root, false);
            beacon.transform.localPosition = new Vector3(0, 338f, 0);
            beacon.transform.localScale = Vector3.one * 6f;
            beacon.GetComponent<Renderer>().sharedMaterial = G.CreateEmissiveMat(new Color(1f, 0.1f, 0.14f), 5.5f);

            MiladBeaconLight = new GameObject("MiladBeaconLight").AddComponent<Light>();
            MiladBeaconLight.transform.SetParent(root, false);
            MiladBeaconLight.transform.localPosition = new Vector3(0, 338f, 0);
            MiladBeaconLight.type = LightType.Point;
            MiladBeaconLight.color = Color.red;
            MiladBeaconLight.range = 120f;

            // Plaza Helipad
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pad.GetComponent<Collider>());
            pad.transform.SetParent(root, false);
            pad.transform.localPosition = new Vector3(54f, 0.42f, 36f);
            pad.transform.localScale = new Vector3(28f, 0.16f, 28f);
            pad.GetComponent<Renderer>().sharedMaterial = G.CreateEmissiveMat(new Color(1f, 0.78f, 0.14f), 1.3f);
        }

        private void BuildMehrabadAirport()
        {
            var root = new GameObject("Mehrabad_Airport").transform;
            root.SetParent(transform);
            root.position = GameCatalog.AirportPos;

            var rw = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(rw.GetComponent<Collider>());
            rw.transform.SetParent(root, false);
            rw.transform.localPosition = new Vector3(0, 0.10f, 0);
            rw.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rw.transform.localScale = new Vector3(64f, 520f, 1f);
            rw.GetComponent<Renderer>().sharedMaterial = G.CreatePbrMat("runway_mehrabad", "asphalt_tehran_n", null, new Vector2(1, 5), 0.06f, 0.28f, 0.25f);

            var gGlow = G.CreateEmissiveMat(new Color(0.18f, 0.96f, 0.52f), 3.4f);
            for (int z = -240; z <= 240; z += 48)
            {
                foreach (float sx in new[] { -34f, 34f })
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(b.GetComponent<Collider>());
                    b.transform.SetParent(root, false);
                    b.transform.localPosition = new Vector3(sx, 0.7f, z);
                    b.transform.localScale = Vector3.one * 1.2f;
                    b.GetComponent<Renderer>().sharedMaterial = gGlow;
                }
            }

            var steel = G.CreateSolidMat(new Color(0.32f, 0.36f, 0.44f), 0.65f, 0.55f);
            AddBox("HangarL", new Vector3(-62, 7, -45), new Vector3(36, 14, 3), steel, null, root);
            AddBox("HangarR", new Vector3(-62, 7, -5), new Vector3(36, 14, 3), steel, null, root);
            AddBox("HangarRoof", new Vector3(-62, 14.5f, -25), new Vector3(38, 2.2f, 44), steel, null, root);
            AddBox("ATCFoot", new Vector3(-62, 19, 55), new Vector3(9, 38, 9), G.CreateSolidMat(new Color(0.84f, 0.87f, 0.90f)), null, root);
            AddBox("ATCCab", new Vector3(-62, 41, 55), new Vector3(15, 7, 15), G.CreateEmissiveMat(new Color(0.08f, 0.62f, 0.95f), 1.4f), null, root);
        }

        private void BuildSoccerStadium()
        {
            var root = new GameObject("Azadi_Soccer_Stadium").transform;
            root.SetParent(transform);
            root.position = GameCatalog.StadiumPos;

            var pitch = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(pitch.GetComponent<Collider>());
            pitch.transform.SetParent(root, false);
            pitch.transform.localPosition = new Vector3(0, 0.11f, 0);
            pitch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pitch.transform.localScale = new Vector3(130f, 185f, 1f);
            pitch.GetComponent<Renderer>().sharedMaterial = G.CreatePbrMat("soccer_pitch", "grass_lush_n", null, Vector2.one, 0.02f, 0.2f, 0.35f);

            var white = G.CreateSolidMat(Color.white, 0.2f, 0.5f);
            foreach (float gz in new[] { -86f, 86f })
            {
                AddBox("PostL", new Vector3(-15, 5.5f, gz), new Vector3(0.9f, 11f, 0.9f), white, null, root);
                AddBox("PostR", new Vector3(15, 5.5f, gz), new Vector3(0.9f, 11f, 0.9f), white, null, root);
                AddBox("Crossbar", new Vector3(0, 11f, gz), new Vector3(31f, 0.9f, 0.9f), white, null, root);
            }
            var wall = G.CreateSolidMat(new Color(0.14f, 0.18f, 0.26f));
            AddBox("WallL", new Vector3(-67, 2f, 0), new Vector3(2.4f, 4f, 188f), wall, null, root);
            AddBox("WallR", new Vector3(67, 2f, 0), new Vector3(2.4f, 4f, 188f), wall, null, root);

            // Real Physics Giant Soccer Ball!
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "LAC_SoccerBall";
            ball.transform.position = GameCatalog.StadiumPos + new Vector3(0, 3.6f, 0);
            ball.transform.localScale = Vector3.one * 6.4f;
            ball.GetComponent<Renderer>().sharedMaterial = G.CreateSolidMat(new Color(0.97f, 0.98f, 1f), 0.1f, 0.65f);
            var pm = new PhysicMaterial("BallBounce") { bounciness = 0.72f, dynamicFriction = 0.35f };
            ball.GetComponent<Collider>().sharedMaterial = pm;
            SoccerBall = ball.AddComponent<Rigidbody>();
            SoccerBall.mass = 16f;
            SoccerBall.drag = 0.25f;
        }

        private void BuildTuningGarages()
        {
            var wall = G.CreateSolidMat(new Color(0.13f, 0.16f, 0.24f), 0.45f, 0.48f);
            var cyan = G.CreateEmissiveMat(new Color(0f, 0.96f, 0.84f), 3.4f);
            var orange = G.CreateEmissiveMat(new Color(1f, 0.48f, 0f), 3.0f);

            for (int i = 0; i < GameCatalog.GaragePositions.Length; i++)
            {
                var root = new GameObject("TuningGarage_" + i).transform;
                root.SetParent(transform);
                root.position = GameCatalog.GaragePositions[i];
                AddBox("Roof", new Vector3(0, 11.5f, 0), new Vector3(36, 2.2f, 28), wall, null, root);
                AddBox("Back", new Vector3(0, 5.5f, -13), new Vector3(36, 11, 2.2f), wall, null, root);
                AddBox("Left", new Vector3(-17, 5.5f, 0), new Vector3(2.2f, 11, 28), wall, null, root);
                AddBox("Right", new Vector3(17, 5.5f, 0), new Vector3(2.2f, 11, 28), wall, null, root);
                AddBox("Neon1", new Vector3(0, 12.7f, 14.2f), new Vector3(36.8f, 0.65f, 0.65f), cyan, null, root);
                AddBox("Neon2", new Vector3(0, 10.6f, 14.2f), new Vector3(36.8f, 0.45f, 0.45f), orange, null, root);

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(root, false);
                ring.transform.localPosition = new Vector3(0, 0.15f, 3f);
                ring.transform.localScale = new Vector3(15f, 0.08f, 15f);
                ring.GetComponent<Renderer>().sharedMaterial = cyan;
                GarageRings.Add(ring.transform);
            }
        }

        private void BuildAlborzMountains()
        {
            var rng = new System.Random(4401);
            var rock = G.CreateSolidMat(new Color(0.32f, 0.36f, 0.46f), 0.04f, 0.12f);
            var snow = G.CreateSolidMat(new Color(0.95f, 0.97f, 1.0f), 0.05f, 0.45f);
            for (int i = 0; i < 16; i++)
            {
                float x = -1900f + i * 250f + (float)(rng.NextDouble() * 80 - 40);
                float z = -1780f + (float)(rng.NextDouble() * 200 - 120);
                float h = 260f + (float)rng.NextDouble() * 260f;
                float r = 180f + (float)rng.NextDouble() * 140f;
                var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(transform);
                m.transform.position = new Vector3(x, h * 0.42f, z);
                m.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 90f, 45f);
                m.transform.localScale = new Vector3(r, r, r * 0.85f);
                m.GetComponent<Renderer>().sharedMaterial = rock;

                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cap.GetComponent<Collider>());
                cap.transform.SetParent(transform);
                cap.transform.position = new Vector3(x, h * 0.72f, z);
                cap.transform.rotation = m.transform.rotation;
                cap.transform.localScale = new Vector3(r * 0.45f, r * 0.45f, r * 0.45f);
                cap.GetComponent<Renderer>().sharedMaterial = snow;
            }
        }

        private bool IsReserved(float x, float z, float pad)
        {
            foreach (float rx in GameCatalog.RoadX) if (Mathf.Abs(x - rx) < GameCatalog.RoadWidth * 0.5f + pad + 8f) return true;
            foreach (float rz in GameCatalog.RoadZ) if (Mathf.Abs(z - rz) < GameCatalog.RoadWidth * 0.5f + pad + 8f) return true;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(GameCatalog.AzadiPos.x, GameCatalog.AzadiPos.z)) < 162f + pad) return true;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(GameCatalog.MiladPos.x, GameCatalog.MiladPos.z)) < 138f + pad) return true;
            if (Mathf.Abs(x - GameCatalog.AirportPos.x) < 125f + pad && Mathf.Abs(z - GameCatalog.AirportPos.z) < 290f + pad) return true;
            if (Mathf.Abs(x - GameCatalog.StadiumPos.x) < 95f + pad && Mathf.Abs(z - GameCatalog.StadiumPos.z) < 125f + pad) return true;
            foreach (var gp in GameCatalog.GaragePositions)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(gp.x, gp.z)) < 48f + pad) return true;
            return false;
        }

        private void BuildSkylineAndTrees()
        {
            var rng = new System.Random(14052026);
            var travMat = G.CreatePbrMat("travertine_tehran", "travertine_tehran_n", "travertine_tehran_e", new Vector2(2, 4), 0.08f, 0.35f, 0.55f);
            var glassMat = G.CreatePbrMat("glass_tower", "glass_tower_n", "glass_tower_e", new Vector2(2, 5), 0.78f, 0.85f, 0.45f);
            var roofMat = G.CreateSolidMat(new Color(0.24f, 0.28f, 0.34f), 0.25f, 0.3f);
            Color[] neons = { new Color(0, 0.92f, 1), new Color(1, 0.18f, 0.56f), new Color(1, 0.78f, 0.14f), new Color(0.22f, 0.96f, 0.54f) };

            float[] starts = { -1360f, -960f, -440f, 80f, 600f, 1120f };
            float[] widths = { 240f, 360f, 360f, 360f, 360f, 240f };

            for (int bx = 0; bx < starts.Length; bx++)
            {
                for (int bz = 0; bz < starts.Length; bz++)
                {
                    float cw = widths[bx] * 0.5f;
                    float cd = widths[bz] * 0.5f;
                    for (int cx = 0; cx < 2; cx++)
                    {
                        for (int cz = 0; cz < 2; cz++)
                        {
                            float x = starts[bx] + (cx + 0.5f) * cw;
                            float z = starts[bz] + (cz + 0.5f) * cd;
                            float w = cw * (0.55f + (float)rng.NextDouble() * 0.22f);
                            float d = cd * (0.55f + (float)rng.NextDouble() * 0.22f);
                            if (IsReserved(x, z, Mathf.Max(w, d) * 0.55f)) continue;

                            float northMult = z < -280f ? 1.55f : 1.0f;
                            float h = (24f + (float)rng.NextDouble() * 68f) * northMult;
                            bool isGlass = z < -260f || rng.NextDouble() > 0.5;
                            AddBox("TehranTower", new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), isGlass ? glassMat : travMat, null, transform);
                            AddBox("RoofCap", new Vector3(x, h + 1.2f, z), new Vector3(w * 0.65f, 2.4f, d * 0.65f), roofMat, null, transform);

                            if (h > 58f)
                            {
                                var nMat = G.CreateEmissiveMat(neons[rng.Next(neons.Length)], 2.8f);
                                AddBox("RoofNeon", new Vector3(x, h + 0.45f, z), new Vector3(w + 1.2f, 0.9f, d + 1.2f), nMat, null, transform);
                            }
                        }
                    }
                }
            }

            // Multi-Cluster Valiasr Plane Trees
            var trunkMat = G.CreateSolidMat(new Color(0.36f, 0.24f, 0.16f), 0.05f, 0.15f);
            var leafMat = G.CreateSolidMat(new Color(0.18f, 0.48f, 0.22f), 0.02f, 0.22f);
            for (int z = -1100; z <= 1100; z += 140)
            {
                foreach (float rx in new[] { -520f, 0f, 520f })
                {
                    foreach (float sx in new[] { -26f, 26f })
                    {
                        float tx = rx + sx;
                        if (IsReserved(tx, z, 4f)) continue;
                        var tr = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        Destroy(tr.GetComponent<Collider>());
                        tr.transform.SetParent(transform);
                        tr.transform.position = new Vector3(tx, 3.2f, z);
                        tr.transform.localScale = new Vector3(0.95f, 3.2f, 0.95f);
                        tr.GetComponent<Renderer>().sharedMaterial = trunkMat;
                        for (int k = 0; k < 3; k++)
                        {
                            var cr = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            Destroy(cr.GetComponent<Collider>());
                            cr.transform.SetParent(transform);
                            cr.transform.position = new Vector3(tx + (k - 1) * 1.4f, 7.6f + (k % 2) * 1.1f, z + (k == 1 ? 1.1f : -0.6f));
                            cr.transform.localScale = Vector3.one * 4.8f;
                            cr.GetComponent<Renderer>().sharedMaterial = leafMat;
                        }
                    }
                }
            }
        }

        public GameObject SpawnRamp(Vector3 pos, float yawDeg, Color color)
        {
            var r = AddBox("StuntRamp", pos + new Vector3(0, 1.8f, 0), new Vector3(14f, 0.7f, 22f), G.CreateSolidMat(color, 0.3f, 0.55f), new Vector3(-15f, yawDeg, 0f), transform);
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(stripe.GetComponent<Collider>());
            stripe.transform.SetParent(r.transform, false);
            stripe.transform.localPosition = new Vector3(0, 0.55f, 0);
            stripe.transform.localScale = new Vector3(0.28f, 0.22f, 0.92f);
            stripe.GetComponent<Renderer>().sharedMaterial = G.CreateEmissiveMat(new Color(1f, 0.9f, 0.1f), 2.5f);
            return r;
        }

        private void BuildStuntRamps()
        {
            SpawnRamp(new Vector3(0, 0, 280), 0f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(0, 0, -250), 180f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(-520, 0, -440), 180f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(-520, 0, 210), 0f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(280, 0, 0), 90f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(-290, 0, 0), -90f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(520, 0, -240), 180f, new Color(1f, 0.48f, 0f));
            SpawnRamp(new Vector3(-780, 0, 520), -90f, new Color(1f, 0.48f, 0f));
        }

        public Rigidbody SpawnExplosiveBarrel(Vector3 pos)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.name = "ExplosiveBarrel";
            b.tag = "Respawn";
            b.transform.position = pos + new Vector3(0, 1.05f, 0);
            b.transform.localScale = new Vector3(1.3f, 1.0f, 1.3f);
            b.GetComponent<Renderer>().sharedMaterial = G.CreateSolidMat(new Color(0.86f, 0.12f, 0.14f), 0.45f, 0.6f);
            var rb = b.AddComponent<Rigidbody>();
            rb.mass = 24f;
            ExplosiveBarrels.Add(rb);
            return rb;
        }

        private void BuildExplosiveBarrels()
        {
            Vector3[] clusters = { new Vector3(92, 0, 92), new Vector3(-92, 0, 92), new Vector3(-455, 0, -610), new Vector3(440, 0, 140) };
            foreach (var c in clusters)
            {
                SpawnExplosiveBarrel(c);
                SpawnExplosiveBarrel(c + new Vector3(2.2f, 0, 1.2f));
                SpawnExplosiveBarrel(c + new Vector3(-1.8f, 0, 2.0f));
            }
        }

        private void BuildRaceRing()
        {
            RaceCheckpointRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(RaceCheckpointRing.GetComponent<Collider>());
            RaceCheckpointRing.name = "RaceCheckpointRing";
            RaceCheckpointRing.transform.localScale = new Vector3(18f, 0.6f, 18f);
            RaceCheckpointRing.GetComponent<Renderer>().sharedMaterial = G.CreateEmissiveMat(new Color(1f, 0.84f, 0.08f), 3.8f);
            RaceCheckpointRing.SetActive(false);
        }

        private void BuildCloudDeck()
        {
            var cloudMat = G.CreateSolidMat(new Color(1f, 0.94f, 0.90f), 0f, 0.05f);
            var rng = new System.Random(9988);
            for (int i = 0; i < 24; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(transform);
                c.transform.position = new Vector3((float)(rng.NextDouble() * 2800 - 1400), 390f + (float)rng.NextDouble() * 90f, (float)(rng.NextDouble() * 2800 - 1400));
                c.transform.localScale = new Vector3(120f + (float)rng.NextDouble() * 140f, 18f, 80f + (float)rng.NextDouble() * 90f);
                c.GetComponent<Renderer>().sharedMaterial = cloudMat;
            }
        }
    }
}
