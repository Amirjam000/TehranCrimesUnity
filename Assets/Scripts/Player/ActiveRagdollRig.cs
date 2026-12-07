using UnityEngine;
using TehranCrimes.Core;

namespace TehranCrimes.Player
{
    /// <summary>
    /// Athletic multi-part articulated humanoid character rig with 9 3D held weapons,
    /// 3-hit punch/kick melee animations, zombie gait, and LAC Active Ragdoll pose blending.
    /// </summary>
    public class ActiveRagdollRig : MonoBehaviour
    {
        public Transform BodyPivot;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;
        public Transform WeaponMount;

        private GameObject _weaponObj;
        private string _currentWeaponId = "";

        public void Build(CharacterSpec spec, bool isZombie = false)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            var G = UltraGraphicsManager.Instance;
            BodyPivot = new GameObject("BodyPivot").transform;
            BodyPivot.SetParent(transform, false);

            Color skin = isZombie ? GameCatalog.Hex("#6b9e59") : spec.Skin;
            Color jacket = isZombie ? GameCatalog.Hex("#364234") : spec.Jacket;
            Color pants = isZombie ? GameCatalog.Hex("#202422") : spec.Pants;
            Color hair = isZombie ? GameCatalog.Hex("#181e18") : spec.Hair;

            var mSkin = G.CreateSolidMat(skin, 0.04f, 0.35f);
            var mJack = G.CreateSolidMat(jacket, 0.14f, 0.45f);
            var mPant = G.CreateSolidMat(pants, 0.05f, 0.28f);
            var mShoe = G.CreateSolidMat(new Color(0.08f, 0.09f, 0.12f), 0.15f, 0.5f);
            var mHair = G.CreateSolidMat(hair, 0.08f, 0.38f);

            // Athletic Chest, Waist & Neck
            MakePart(PrimitiveType.Capsule, "Chest", BodyPivot, new Vector3(0, 1.32f, 0), new Vector3(0.46f, 0.32f, 0.28f), mJack);
            MakePart(PrimitiveType.Cylinder, "Waist", BodyPivot, new Vector3(0, 0.98f, 0), new Vector3(0.36f, 0.14f, 0.24f), mPant);
            MakePart(PrimitiveType.Cylinder, "Neck", BodyPivot, new Vector3(0, 1.66f, 0), new Vector3(0.14f, 0.09f, 0.14f), mSkin);

            if (!isZombie)
            {
                var mAcc = spec.HasVisor ? G.CreateEmissiveMat(spec.Accent, 1.4f) : G.CreateSolidMat(spec.Accent, 0.25f, 0.5f);
                MakePart(PrimitiveType.Cube, "TacticalBelt", BodyPivot, new Vector3(0, 1.04f, 0), new Vector3(0.40f, 0.08f, 0.27f), mAcc);
                MakePart(PrimitiveType.Cube, "VestTrim", BodyPivot, new Vector3(0, 1.35f, 0.14f), new Vector3(0.28f, 0.22f, 0.05f), mAcc);
            }

            // Sculpted Head + Hair + Sunglasses/Visor or Glowing Zombie Eyes
            var head = new GameObject("Head").transform;
            head.SetParent(BodyPivot, false);
            head.localPosition = new Vector3(0, 1.84f, 0);
            MakePart(PrimitiveType.Sphere, "Skull", head, Vector3.zero, new Vector3(0.36f, 0.40f, 0.36f), mSkin);
            MakePart(PrimitiveType.Sphere, "Hair", head, new Vector3(0, 0.09f, -0.02f), new Vector3(0.38f, 0.24f, 0.38f), mHair);

            if (isZombie)
            {
                var mEye = G.CreateEmissiveMat(new Color(1f, 0.1f, 0.14f), 3.6f);
                MakePart(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.07f, 0.02f, 0.17f), Vector3.one * 0.06f, mEye);
                MakePart(PrimitiveType.Sphere, "EyeR", head, new Vector3( 0.07f, 0.02f, 0.17f), Vector3.one * 0.06f, mEye);
            }
            else if (spec.HasVisor)
            {
                var mVis = G.CreateEmissiveMat(spec.Accent, 1.8f);
                MakePart(PrimitiveType.Cube, "Visor", head, new Vector3(0, 0.03f, 0.17f), new Vector3(0.30f, 0.08f, 0.06f), mVis);
            }

            // Articulated Arms & Legs
            LeftArm = BuildLimb("LeftArm", new Vector3(-0.32f, 1.50f, 0), 0.15f, 0.34f, mJack, mSkin, false);
            RightArm = BuildLimb("RightArm", new Vector3( 0.32f, 1.50f, 0), 0.15f, 0.34f, mJack, mSkin, false);
            LeftLeg = BuildLimb("LeftLeg", new Vector3(-0.13f, 0.88f, 0), 0.18f, 0.42f, mPant, mShoe, true);
            RightLeg = BuildLimb("RightLeg", new Vector3( 0.13f, 0.88f, 0), 0.18f, 0.42f, mPant, mShoe, true);

            WeaponMount = new GameObject("WeaponMount").transform;
            WeaponMount.SetParent(RightArm, false);
            WeaponMount.localPosition = new Vector3(0, -0.60f, 0.12f);
        }

        private Transform BuildLimb(string n, Vector3 pivotPos, float width, float halfLen, Material mainM, Material tipM, bool isLeg)
        {
            var piv = new GameObject(n).transform;
            piv.SetParent(BodyPivot, false);
            piv.localPosition = pivotPos;
            MakePart(PrimitiveType.Capsule, "Seg", piv, new Vector3(0, -halfLen, 0), new Vector3(width, halfLen, width), mainM);
            if (isLeg)
                MakePart(PrimitiveType.Cube, "Shoe", piv, new Vector3(0, -halfLen * 2.0f, 0.06f), new Vector3(0.18f, 0.12f, 0.30f), tipM);
            else
                MakePart(PrimitiveType.Sphere, "Hand", piv, new Vector3(0, -halfLen * 1.92f, 0), Vector3.one * 0.14f, tipM);
            return piv;
        }

        private GameObject MakePart(PrimitiveType pt, string n, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(pt);
            Destroy(go.GetComponent<Collider>());
            go.name = n;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public void SetWeapon(string weaponId)
        {
            if (_currentWeaponId == weaponId) return;
            _currentWeaponId = weaponId;
            if (_weaponObj != null) Destroy(_weaponObj);
            if (string.IsNullOrEmpty(weaponId) || weaponId == "fist" || WeaponMount == null) return;

            var G = UltraGraphicsManager.Instance;
            _weaponObj = new GameObject("Weapon_" + weaponId);
            _weaponObj.transform.SetParent(WeaponMount, false);

            var metal = G.CreateSolidMat(new Color(0.14f, 0.16f, 0.20f), 0.88f, 0.72f);
            var wood = G.CreateSolidMat(new Color(0.55f, 0.33f, 0.14f), 0.05f, 0.35f);
            var olive = G.CreateSolidMat(new Color(0.24f, 0.38f, 0.08f), 0.25f, 0.4f);

            switch (weaponId)
            {
                case "bat":
                    MakePart(PrimitiveType.Cylinder, "Bat", _weaponObj.transform, new Vector3(0, 0.35f, 0.15f), new Vector3(0.08f, 0.48f, 0.08f), wood, new Vector3(32, 0, 0));
                    break;
                case "pistol":
                    MakePart(PrimitiveType.Cube, "Slide", _weaponObj.transform, new Vector3(0, 0.05f, 0.18f), new Vector3(0.06f, 0.09f, 0.32f), metal);
                    MakePart(PrimitiveType.Cube, "Grip", _weaponObj.transform, new Vector3(0, -0.05f, 0.06f), new Vector3(0.05f, 0.16f, 0.08f), metal);
                    break;
                case "smg":
                    MakePart(PrimitiveType.Cube, "Body", _weaponObj.transform, new Vector3(0, 0.05f, 0.22f), new Vector3(0.08f, 0.12f, 0.46f), metal);
                    MakePart(PrimitiveType.Cube, "Mag", _weaponObj.transform, new Vector3(0, -0.10f, 0.24f), new Vector3(0.05f, 0.24f, 0.06f), metal);
                    break;
                case "ak47":
                    MakePart(PrimitiveType.Cube, "Body", _weaponObj.transform, new Vector3(0, 0.06f, 0.32f), new Vector3(0.08f, 0.12f, 0.78f), metal);
                    MakePart(PrimitiveType.Cube, "Stock", _weaponObj.transform, new Vector3(0, 0.02f, -0.14f), new Vector3(0.07f, 0.12f, 0.28f), wood);
                    MakePart(PrimitiveType.Cube, "Guard", _weaponObj.transform, new Vector3(0, 0.04f, 0.38f), new Vector3(0.09f, 0.10f, 0.26f), wood);
                    MakePart(PrimitiveType.Cube, "Mag", _weaponObj.transform, new Vector3(0, -0.12f, 0.30f), new Vector3(0.05f, 0.26f, 0.09f), metal, new Vector3(16, 0, 0));
                    break;
                case "shotgun":
                    MakePart(PrimitiveType.Cube, "Barrel", _weaponObj.transform, new Vector3(0, 0.06f, 0.36f), new Vector3(0.08f, 0.10f, 0.86f), metal);
                    MakePart(PrimitiveType.Cube, "Pump", _weaponObj.transform, new Vector3(0, 0.02f, 0.42f), new Vector3(0.10f, 0.10f, 0.28f), wood);
                    break;
                case "sniper":
                    MakePart(PrimitiveType.Cube, "Barrel", _weaponObj.transform, new Vector3(0, 0.06f, 0.50f), new Vector3(0.07f, 0.10f, 1.18f), metal);
                    MakePart(PrimitiveType.Cylinder, "Scope", _weaponObj.transform, new Vector3(0, 0.16f, 0.22f), new Vector3(0.07f, 0.18f, 0.07f), metal, new Vector3(90, 0, 0));
                    break;
                case "rpg":
                    MakePart(PrimitiveType.Cylinder, "Tube", _weaponObj.transform, new Vector3(0, 0.12f, 0.26f), new Vector3(0.13f, 0.58f, 0.13f), olive, new Vector3(90, 0, 0));
                    MakePart(PrimitiveType.Sphere, "Warhead", _weaponObj.transform, new Vector3(0, 0.12f, 0.88f), new Vector3(0.18f, 0.18f, 0.28f), G.CreateEmissiveMat(new Color(0.86f, 0.12f, 0.14f), 0.9f));
                    break;
                case "grenade":
                    MakePart(PrimitiveType.Sphere, "Frag", _weaponObj.transform, new Vector3(0, 0, 0.10f), Vector3.one * 0.16f, olive);
                    break;
            }
        }

        public void Animate(float walkPhase, bool moving, bool holdingGun, float meleeTimer, int meleeType, bool isZombie = false)
        {
            if (LeftLeg == null) return;
            float sw = moving ? Mathf.Sin(walkPhase) * 42f : 0f;
            LeftLeg.localRotation = Quaternion.Euler(sw, 0, 0);
            RightLeg.localRotation = Quaternion.Euler(-sw, 0, 0);

            if (isZombie)
            {
                LeftArm.localRotation = Quaternion.Euler(-82f, 0, 0);
                RightArm.localRotation = Quaternion.Euler(-82f, 0, 0);
                return;
            }

            LeftArm.localRotation = Quaternion.Euler(-sw * 0.65f, 0, 0);
            RightArm.localRotation = Quaternion.Euler(holdingGun ? -78f : sw * 0.65f, 0, 0);
            BodyPivot.localRotation = Quaternion.identity;

            if (meleeTimer > 0f)
            {
                float p = Mathf.Sin(Mathf.Clamp01(meleeTimer / 0.28f) * Mathf.PI);
                if (meleeType == 0) LeftArm.localRotation = Quaternion.Euler(-115f * p, 0, 0);
                else if (meleeType == 1) RightArm.localRotation = Quaternion.Euler(-120f * p, 0, 0);
                else if (meleeType == 2)
                {
                    RightLeg.localRotation = Quaternion.Euler(-108f * p, 0, 0);
                    BodyPivot.localRotation = Quaternion.Euler(0, p * 52f, 0);
                }
                else
                {
                    RightArm.localRotation = Quaternion.Euler(-125f * p, 0, -60f * p);
                }
            }
        }
    }
}
