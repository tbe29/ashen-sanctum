using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// 100% procedural 3D Gothic character, enemy, boss, weapon, projectile, and prop visual factory.
    /// Zero Collider components are ever attached to visual geometry.
    /// </summary>
    public static class ProceduralMeshFactory
    {
        private static readonly Dictionary<PrimitiveType, Mesh> PrimitiveMeshCache = new Dictionary<PrimitiveType, Mesh>();
        private static readonly Dictionary<string, Mesh> CustomMeshCache = new Dictionary<string, Mesh>();

        // =====================================================================
        // CHARACTERS & ENEMIES
        // =====================================================================

        public static GameObject CreatePlayerVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("AshenWarden_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.HumanoidHero;

            // Ground contact shadow
            CreateGroundDecal("ShadowDecal", root.transform, 1.38f, 0.025f, MaterialPalette.ShadowDecal);

            // Body Root
            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            // Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.17f, 0.62f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.17f, 0.62f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;

            BuildArmoredLeg(leftLeg, MaterialPalette.DarkLeather, MaterialPalette.DarkSteel);
            BuildArmoredLeg(rightLeg, MaterialPalette.DarkLeather, MaterialPalette.DarkSteel);

            // Torso / Dark-Steel Gothic Cuirass & Coat Skirt
            CreatePart("TorsoCore", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.02f, 0f), Vector3.zero, new Vector3(0.56f, 0.66f, 0.34f), MaterialPalette.DarkSteel);
            CreatePart("ChestPlate", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.12f, 0.06f), new Vector3(6f, 0f, 0f), new Vector3(0.52f, 0.42f, 0.30f), MaterialPalette.ObsidianStone);
            CreatePart("Belt", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(0.59f, 0.11f, 0.37f), MaterialPalette.DarkLeather);
            CreatePart("BeltBuckle", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0.19f), Vector3.zero, new Vector3(0.16f, 0.13f, 0.05f), MaterialPalette.AntiqueGold);
            CreatePart("ChestTrimV", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.06f, 0.22f), Vector3.zero, new Vector3(0.08f, 0.48f, 0.04f), MaterialPalette.AntiqueGold);

            // Coat coattails around hips
            CreateMeshPart("CoatSkirt", GetConeMesh(0.46f, 0.31f, 0.56f, 8), bodyRoot, new Vector3(0f, 0.46f, -0.02f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);

            // Flaring Antique-Gold Shoulder Pauldrons
            CreatePart("LeftPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.42f, 1.32f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.36f, 0.26f, 0.38f), MaterialPalette.AntiqueGold);
            CreatePart("RightPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(0.42f, 1.32f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.36f, 0.26f, 0.38f), MaterialPalette.AntiqueGold);
            CreatePart("LeftPauldronRim", PrimitiveType.Cube, bodyRoot, new Vector3(-0.49f, 1.35f, 0f), new Vector3(0f, 0f, 25f), new Vector3(0.12f, 0.22f, 0.36f), MaterialPalette.DarkSteel);
            CreatePart("RightPauldronRim", PrimitiveType.Cube, bodyRoot, new Vector3(0.49f, 1.35f, 0f), new Vector3(0f, 0f, -25f), new Vector3(0.12f, 0.22f, 0.36f), MaterialPalette.DarkSteel);

            // Crimson Gothic Scarf / Collar
            CreatePart("ScarfCollar", PrimitiveType.Cylinder, bodyRoot, new Vector3(0f, 1.36f, 0.02f), Vector3.zero, new Vector3(0.44f, 0.09f, 0.44f), MaterialPalette.CrimsonCloak);

            // Flowing Tattered Crimson Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.34f, -0.18f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("CrimsonCloakMesh", GetCloakMesh(0.68f, 0.96f, 1.24f), cloakPivot, Vector3.zero, new Vector3(8f, 0f, 0f), Vector3.one, MaterialPalette.CrimsonCloak);
            CreatePart("CloakClasp", PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.02f, -0.04f), Vector3.zero, new Vector3(0.28f, 0.07f, 0.06f), MaterialPalette.AntiqueGold);

            // Head: Shadowed Witch-Hunter / Hooded Inquisitor with Peaked Hat & Glowing Cyan Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.44f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("ShadowFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.32f, 0.34f, 0.32f), MaterialPalette.ObsidianStone);
            CreatePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.075f, 0.15f, 0.145f), Vector3.zero, new Vector3(0.065f, 0.042f, 0.045f), MaterialPalette.SoulCyanGlow, false);
            CreatePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.075f, 0.15f, 0.145f), Vector3.zero, new Vector3(0.065f, 0.042f, 0.045f), MaterialPalette.SoulCyanGlow, false);

            // Wide-brimmed Gothic Witch-Hunter Hat + Peaked Hood Crown
            CreatePart("HatBrim", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.28f, 0.02f), new Vector3(-6f, 0f, 0f), new Vector3(0.84f, 0.035f, 0.84f), MaterialPalette.DarkLeather);
            CreatePart("HatBand", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.33f, 0.01f), new Vector3(-6f, 0f, 0f), new Vector3(0.42f, 0.045f, 0.42f), MaterialPalette.CrimsonCloak);
            CreateMeshPart("HatCrown", GetConeMesh(0.21f, 0.025f, 0.44f, 7), headPivot, new Vector3(0f, 0.50f, -0.03f), new Vector3(-14f, 0f, 0f), Vector3.one, MaterialPalette.ObsidianStone);

            // Left Arm holding glowing Soul Lantern charm
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.40f, 1.24f, 0f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftUpperArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.42f, 0.16f), MaterialPalette.DarkSteel);
            CreatePart("LeftGauntlet", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.44f, 0.06f), new Vector3(-18f, 0f, 0f), new Vector3(0.15f, 0.22f, 0.15f), MaterialPalette.ObsidianStone);
            CreatePart("HandLanternFrame", PrimitiveType.Cube, leftArm, new Vector3(-0.04f, -0.62f, 0.14f), Vector3.zero, new Vector3(0.16f, 0.22f, 0.16f), MaterialPalette.AgedIron);
            CreateMeshPart("HandLanternCore", CreateCrystalMesh(0.06f, 0.18f, 6), leftArm, new Vector3(-0.04f, -0.62f, 0.14f), Vector3.zero, Vector3.one, MaterialPalette.SoulCyanGlow, false);

            // Right Arm wielding Gothic Blood Scythe
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.40f, 1.24f, 0f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightUpperArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.42f, 0.16f), MaterialPalette.DarkSteel);
            CreatePart("RightGauntlet", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.44f, 0.08f), new Vector3(-24f, 0f, 0f), new Vector3(0.15f, 0.22f, 0.15f), MaterialPalette.ObsidianStone);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.04f, -0.48f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("ScytheShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.18f, 0.22f), new Vector3(68f, 0f, 0f), new Vector3(0.065f, 0.92f, 0.065f), MaterialPalette.AgedIron);
            CreatePart("ScytheCollar", PrimitiveType.Cube, weaponPivot, new Vector3(0f, 0.50f, 0.96f), new Vector3(68f, 0f, 0f), new Vector3(0.15f, 0.16f, 0.15f), MaterialPalette.AntiqueGold);
            CreateMeshPart("ScytheBlade", CreateCrescentBladeMesh(0.68f, 0.42f, 138f, 0.06f, 12), weaponPivot, new Vector3(-0.18f, 0.52f, 0.96f), new Vector3(0f, -45f, 12f), Vector3.one, MaterialPalette.BloodGlow, false);

            anim.CacheRenderers();
            return root;
        }

        public static GameObject CreateEnemyVisual(EnemyType enemyType, Transform parent = null)
        {
            MaterialPalette.Initialize();

            switch (enemyType)
            {
                case EnemyType.SkeletonThrall:
                    return CreateSkeletonThrallVisual(parent);
                case EnemyType.CryptGhoul:
                    return CreateCryptGhoulVisual(parent);
                case EnemyType.BloodAcolyte:
                    return CreateBloodAcolyteVisual(parent);
                case EnemyType.IronGargoyle:
                    return CreateIronGargoyleVisual(parent);
                case EnemyType.WraithStalker:
                    return CreateWraithStalkerVisual(parent);
                case EnemyType.BossMalakor:
                    return CreateBossMalakorVisual(parent);
                default:
                    return CreateSkeletonThrallVisual(parent);
            }
        }

        private static GameObject CreateSkeletonThrallVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("SkeletonThrall_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.SkeletonMarch;

            CreateGroundDecal("ShadowDecal", root.transform, 1.15f, 0.025f, MaterialPalette.ShadowDecal);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            // Bony Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.14f, 0.62f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.14f, 0.62f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;

            CreatePart("LeftFemur", PrimitiveType.Cylinder, leftLeg, new Vector3(0f, -0.30f, 0f), Vector3.zero, new Vector3(0.085f, 0.30f, 0.085f), MaterialPalette.BoneIvory);
            CreatePart("LeftFoot", PrimitiveType.Cube, leftLeg, new Vector3(0f, -0.58f, 0.06f), Vector3.zero, new Vector3(0.12f, 0.07f, 0.22f), MaterialPalette.BoneIvory);
            CreatePart("RightFemur", PrimitiveType.Cylinder, rightLeg, new Vector3(0f, -0.30f, 0f), Vector3.zero, new Vector3(0.085f, 0.30f, 0.085f), MaterialPalette.BoneIvory);
            CreatePart("RightFoot", PrimitiveType.Cube, rightLeg, new Vector3(0f, -0.58f, 0.06f), Vector3.zero, new Vector3(0.12f, 0.07f, 0.22f), MaterialPalette.BoneIvory);

            // Pelvis + Spine + 3 Ivory Ribs
            CreatePart("Pelvis", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.66f, 0f), Vector3.zero, new Vector3(0.36f, 0.14f, 0.20f), MaterialPalette.BoneIvory);
            CreatePart("Spine", PrimitiveType.Cylinder, bodyRoot, new Vector3(0f, 0.98f, -0.02f), Vector3.zero, new Vector3(0.10f, 0.30f, 0.10f), MaterialPalette.BoneIvory);
            CreatePart("Rib1", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.92f, 0.02f), Vector3.zero, new Vector3(0.36f, 0.07f, 0.24f), MaterialPalette.BoneIvory);
            CreatePart("Rib2", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.04f, 0.02f), Vector3.zero, new Vector3(0.42f, 0.07f, 0.26f), MaterialPalette.BoneIvory);
            CreatePart("Rib3", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.16f, 0.02f), Vector3.zero, new Vector3(0.46f, 0.08f, 0.26f), MaterialPalette.BoneIvory);
            CreatePart("RustedPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.30f, 1.22f, 0f), Vector3.zero, new Vector3(0.24f, 0.20f, 0.24f), MaterialPalette.RustyBlade);

            // Skull with Glowing Crimson Eyes & Jagged Horns
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.32f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("Cranium", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.32f, 0.34f, 0.34f), MaterialPalette.BoneIvory);
            CreatePart("Jaw", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.01f, 0.08f), Vector3.zero, new Vector3(0.19f, 0.11f, 0.18f), MaterialPalette.BoneIvory);
            CreatePart("LeftEyeSocket", PrimitiveType.Sphere, headPivot, new Vector3(-0.07f, 0.16f, 0.15f), Vector3.zero, new Vector3(0.068f, 0.062f, 0.05f), MaterialPalette.BloodGlow, false);
            CreatePart("RightEyeSocket", PrimitiveType.Sphere, headPivot, new Vector3(0.07f, 0.16f, 0.15f), Vector3.zero, new Vector3(0.068f, 0.062f, 0.05f), MaterialPalette.BloodGlow, false);
            CreateMeshPart("LeftHorn", GetConeMesh(0.045f, 0.008f, 0.18f, 5), headPivot, new Vector3(-0.13f, 0.30f, 0.02f), new Vector3(12f, 0f, 28f), Vector3.one, MaterialPalette.BoneIvory);
            CreateMeshPart("RightHorn", GetConeMesh(0.045f, 0.008f, 0.18f, 5), headPivot, new Vector3(0.13f, 0.30f, 0.02f), new Vector3(12f, 0f, -28f), Vector3.one, MaterialPalette.BoneIvory);

            // Arms + Rusted Cleaver
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.30f, 1.18f, 0f));
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.30f, 1.18f, 0f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreatePart("LeftArmBone", PrimitiveType.Cylinder, leftArm, new Vector3(0f, -0.25f, 0.04f), new Vector3(-12f, 0f, 0f), new Vector3(0.075f, 0.26f, 0.075f), MaterialPalette.BoneIvory);
            CreatePart("RightArmBone", PrimitiveType.Cylinder, rightArm, new Vector3(0f, -0.25f, 0.06f), new Vector3(-18f, 0f, 0f), new Vector3(0.075f, 0.26f, 0.075f), MaterialPalette.BoneIvory);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0f, -0.46f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("CleaverHandle", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0f, 0.12f), new Vector3(80f, 0f, 0f), new Vector3(0.055f, 0.24f, 0.055f), MaterialPalette.DarkLeather);
            CreatePart("CleaverBlade", PrimitiveType.Cube, weaponPivot, new Vector3(0f, 0.08f, 0.44f), new Vector3(-10f, 0f, 0f), new Vector3(0.055f, 0.24f, 0.52f), MaterialPalette.RustyBlade);

            anim.CacheRenderers();
            return root;
        }

        private static GameObject CreateCryptGhoulVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("CryptGhoul_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.GhoulLunge;

            CreateGroundDecal("ShadowDecal", root.transform, 1.12f, 0.025f, MaterialPalette.ShadowDecal);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, new Vector3(0f, 0f, 0f));
            anim.BodyRoot = bodyRoot;

            // Digitigrade Feral Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.18f, 0.50f, -0.06f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.18f, 0.50f, -0.06f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;

            CreatePart("LeftGhoulLeg", PrimitiveType.Capsule, leftLeg, new Vector3(0f, -0.24f, 0.03f), new Vector3(16f, 0f, 0f), new Vector3(0.14f, 0.26f, 0.14f), MaterialPalette.GhoulFlesh);
            CreatePart("RightGhoulLeg", PrimitiveType.Capsule, rightLeg, new Vector3(0f, -0.24f, 0.03f), new Vector3(16f, 0f, 0f), new Vector3(0.14f, 0.26f, 0.14f), MaterialPalette.GhoulFlesh);

            // Hunched Wiry Torso + Jagged Back Spines
            CreatePart("HunchedTorso", PrimitiveType.Capsule, bodyRoot, new Vector3(0f, 0.78f, 0.08f), new Vector3(36f, 0f, 0f), new Vector3(0.42f, 0.36f, 0.36f), MaterialPalette.GhoulFlesh);
            CreateMeshPart("BackSpine1", GetConeMesh(0.055f, 0.01f, 0.20f, 5), bodyRoot, new Vector3(0f, 0.96f, -0.06f), new Vector3(-42f, 0f, 0f), Vector3.one, MaterialPalette.BoneIvory);
            CreateMeshPart("BackSpine2", GetConeMesh(0.05f, 0.01f, 0.18f, 5), bodyRoot, new Vector3(0f, 0.82f, -0.14f), new Vector3(-52f, 0f, 0f), Vector3.one, MaterialPalette.BoneIvory);
            CreateMeshPart("BackSpine3", GetConeMesh(0.045f, 0.01f, 0.16f, 5), bodyRoot, new Vector3(0f, 0.68f, -0.18f), new Vector3(-62f, 0f, 0f), Vector3.one, MaterialPalette.BoneIvory);

            // Elongated Feral Head + Glowing Pale Amber Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 0.96f, 0.30f));
            anim.HeadPivot = headPivot;
            CreatePart("GhoulHead", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.06f, 0.08f), new Vector3(15f, 0f, 0f), new Vector3(0.28f, 0.25f, 0.36f), MaterialPalette.GhoulFlesh);
            CreatePart("GhoulSnout", PrimitiveType.Cube, headPivot, new Vector3(0f, -0.02f, 0.22f), new Vector3(10f, 0f, 0f), new Vector3(0.18f, 0.11f, 0.16f), MaterialPalette.GhoulFlesh);
            CreatePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.08f, 0.10f, 0.22f), Vector3.zero, new Vector3(0.065f, 0.05f, 0.05f), MaterialPalette.GhoulEyeGlow, false);
            CreatePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.08f, 0.10f, 0.22f), Vector3.zero, new Vector3(0.065f, 0.05f, 0.05f), MaterialPalette.GhoulEyeGlow, false);

            // Long Clawed Predator Arms
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.28f, 0.86f, 0.18f));
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.28f, 0.86f, 0.18f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            BuildGhoulClawArm(leftArm);
            BuildGhoulClawArm(rightArm);

            anim.CacheRenderers();
            return root;
        }

        private static GameObject CreateBloodAcolyteVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("BloodAcolyte_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.AcolyteFloat;

            CreateGroundDecal("ShadowDecal", root.transform, 1.25f, 0.025f, MaterialPalette.ShadowDecal);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, new Vector3(0f, 0.24f, 0f));
            anim.BodyRoot = bodyRoot;

            // Tall Flared Crimson-Burgundy Ritual Robe
            CreateMeshPart("RobeSkirt", GetConeMesh(0.46f, 0.24f, 1.24f, 8), bodyRoot, new Vector3(0f, 0.62f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AcolyteRobe);
            CreatePart("GoldStoleFront", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0.26f), new Vector3(-8f, 0f, 0f), new Vector3(0.15f, 0.92f, 0.06f), MaterialPalette.AntiqueGold);
            CreatePart("GoldCollar", PrimitiveType.Cylinder, bodyRoot, new Vector3(0f, 1.24f, 0f), Vector3.zero, new Vector3(0.56f, 0.07f, 0.56f), MaterialPalette.AntiqueGold);

            // Trailing Robe Mantle
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.22f, -0.18f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("AcolyteMantle", GetCloakMesh(0.52f, 0.72f, 1.12f), cloakPivot, Vector3.zero, new Vector3(6f, 0f, 0f), Vector3.one, MaterialPalette.CrimsonCloak);

            // Deep Pointed Hood + Floating Ritual Halo behind hood
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.28f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("HoodVoid", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.16f, 0.02f), Vector3.zero, new Vector3(0.28f, 0.30f, 0.28f), MaterialPalette.ObsidianStone);
            CreateMeshPart("PointedCowl", GetConeMesh(0.26f, 0.03f, 0.58f, 7), headPivot, new Vector3(0f, 0.32f, -0.06f), new Vector3(-22f, 0f, 0f), Vector3.one, MaterialPalette.AcolyteRobe);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.065f, 0.16f, 0.145f), Vector3.zero, new Vector3(0.065f, 0.032f, 0.04f), MaterialPalette.BloodGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.065f, 0.16f, 0.145f), Vector3.zero, new Vector3(0.065f, 0.032f, 0.04f), MaterialPalette.BloodGlow, false);
            CreateMeshPart("RitualHalo", CreateDoubleSidedRingMesh(0.26f, 0.33f, 20), headPivot, new Vector3(0f, 0.28f, -0.24f), new Vector3(-90f, 0f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);

            // Robed Arms + Glowing Blood Orb Staff
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.30f, 1.14f, 0.04f));
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.30f, 1.14f, 0.04f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreateMeshPart("LeftSleeve", GetConeMesh(0.14f, 0.08f, 0.44f, 6), leftArm, new Vector3(0f, -0.20f, 0.08f), new Vector3(-22f, 0f, 0f), Vector3.one, MaterialPalette.AcolyteRobe);
            CreateMeshPart("RightSleeve", GetConeMesh(0.14f, 0.08f, 0.44f, 6), rightArm, new Vector3(0f, -0.20f, 0.08f), new Vector3(-22f, 0f, 0f), Vector3.one, MaterialPalette.AcolyteRobe);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.06f, -0.34f, 0.20f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("StaffShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.15f, 0.06f), new Vector3(12f, 0f, 0f), new Vector3(0.06f, 0.88f, 0.06f), MaterialPalette.AgedIron);
            CreateMeshPart("StaffCage", CreateDoubleSidedRingMesh(0.18f, 0.24f, 16), weaponPivot, new Vector3(0f, 1.05f, 0.24f), new Vector3(-90f, 0f, 0f), Vector3.one, MaterialPalette.AntiqueGold);
            CreatePart("BloodOrb", PrimitiveType.Sphere, weaponPivot, new Vector3(0f, 1.05f, 0.24f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), MaterialPalette.BloodGlow, false);

            anim.CacheRenderers();
            return root;
        }

        private static GameObject CreateIronGargoyleVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("IronGargoyle_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.GargoyleStomp;

            CreateGroundDecal("ShadowDecal", root.transform, 2.05f, 0.025f, MaterialPalette.ShadowDecal);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            // Hulking 1.55x proportions built cleanly on BodyRoot
            Transform scaleRoot = CreatePivot("GargoyleScaleFrame", bodyRoot, Vector3.zero);
            scaleRoot.localScale = Vector3.one * 1.55f;

            // Heavy Stone Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", scaleRoot, new Vector3(-0.24f, 0.56f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", scaleRoot, new Vector3(0.24f, 0.56f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;

            CreatePart("LeftStoneLeg", PrimitiveType.Cube, leftLeg, new Vector3(0f, -0.28f, 0f), Vector3.zero, new Vector3(0.25f, 0.54f, 0.26f), MaterialPalette.WeatheredGranite);
            CreatePart("LeftIronGreave", PrimitiveType.Cube, leftLeg, new Vector3(0f, -0.34f, 0.04f), Vector3.zero, new Vector3(0.27f, 0.28f, 0.24f), MaterialPalette.AgedIron);
            CreatePart("RightStoneLeg", PrimitiveType.Cube, rightLeg, new Vector3(0f, -0.28f, 0f), Vector3.zero, new Vector3(0.25f, 0.54f, 0.26f), MaterialPalette.WeatheredGranite);
            CreatePart("RightIronGreave", PrimitiveType.Cube, rightLeg, new Vector3(0f, -0.34f, 0.04f), Vector3.zero, new Vector3(0.27f, 0.28f, 0.24f), MaterialPalette.AgedIron);

            // Massive Stone & Iron Chest with Glowing Brimstone Core
            CreatePart("StoneTorso", PrimitiveType.Cube, scaleRoot, new Vector3(0f, 0.96f, 0f), new Vector3(8f, 0f, 0f), new Vector3(0.76f, 0.68f, 0.48f), MaterialPalette.WeatheredGranite);
            CreatePart("IronChestBand", PrimitiveType.Cube, scaleRoot, new Vector3(0f, 1.04f, 0.05f), new Vector3(8f, 0f, 0f), new Vector3(0.80f, 0.24f, 0.44f), MaterialPalette.AgedIron);
            CreateMeshPart("BrimstoneCore", CreateCrystalMesh(0.14f, 0.30f, 6), scaleRoot, new Vector3(0f, 1.02f, 0.25f), Vector3.zero, Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);

            // Horned Shoulder Guards
            CreatePart("LeftHornShoulder", PrimitiveType.Cube, scaleRoot, new Vector3(-0.48f, 1.24f, 0f), new Vector3(0f, 0f, 20f), new Vector3(0.32f, 0.28f, 0.42f), MaterialPalette.AgedIron);
            CreatePart("RightHornShoulder", PrimitiveType.Cube, scaleRoot, new Vector3(0.48f, 1.24f, 0f), new Vector3(0f, 0f, -20f), new Vector3(0.32f, 0.28f, 0.42f), MaterialPalette.AgedIron);

            // Broad Jagged Stone Wings (CloakOrWingsPivot)
            Transform wingsPivot = CreatePivot("WingsPivot", scaleRoot, new Vector3(0f, 1.18f, -0.24f));
            anim.CloakOrWingsPivot = wingsPivot;
            Mesh wingMesh = GetGargoyleWingMesh();
            CreateMeshPart("LeftWing", wingMesh, wingsPivot, new Vector3(-0.14f, 0.04f, 0f), new Vector3(10f, -22f, 8f), new Vector3(-1f, 1f, 1f), MaterialPalette.WeatheredGranite);
            CreateMeshPart("RightWing", wingMesh, wingsPivot, new Vector3(0.14f, 0.04f, 0f), new Vector3(10f, 22f, -8f), Vector3.one, MaterialPalette.WeatheredGranite);

            // Horned Gargoyle Head + Brimstone Eyes
            Transform headPivot = CreatePivot("HeadPivot", scaleRoot, new Vector3(0f, 1.32f, 0.14f));
            anim.HeadPivot = headPivot;
            CreatePart("GargoyleHead", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.14f, 0.04f), new Vector3(10f, 0f, 0f), new Vector3(0.34f, 0.30f, 0.34f), MaterialPalette.WeatheredGranite);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.085f, 0.16f, 0.21f), Vector3.zero, new Vector3(0.08f, 0.045f, 0.04f), MaterialPalette.BrimstoneOrangeGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.085f, 0.16f, 0.21f), Vector3.zero, new Vector3(0.08f, 0.045f, 0.04f), MaterialPalette.BrimstoneOrangeGlow, false);
            CreateMeshPart("LeftHorn", GetConeMesh(0.065f, 0.01f, 0.34f, 5), headPivot, new Vector3(-0.17f, 0.32f, -0.02f), new Vector3(-24f, 0f, 34f), Vector3.one, MaterialPalette.ObsidianStone);
            CreateMeshPart("RightHorn", GetConeMesh(0.065f, 0.01f, 0.34f, 5), headPivot, new Vector3(0.17f, 0.32f, -0.02f), new Vector3(-24f, 0f, -34f), Vector3.one, MaterialPalette.ObsidianStone);

            // Pillar-like Stone Arms
            Transform leftArm = CreatePivot("LeftArmPivot", scaleRoot, new Vector3(-0.50f, 1.12f, 0.04f));
            Transform rightArm = CreatePivot("RightArmPivot", scaleRoot, new Vector3(0.50f, 1.12f, 0.04f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreatePart("LeftFistArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.34f, 0.04f), Vector3.zero, new Vector3(0.24f, 0.66f, 0.24f), MaterialPalette.WeatheredGranite);
            CreatePart("LeftKnuckle", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.64f, 0.06f), Vector3.zero, new Vector3(0.28f, 0.22f, 0.28f), MaterialPalette.AgedIron);
            CreatePart("RightFistArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.34f, 0.04f), Vector3.zero, new Vector3(0.24f, 0.66f, 0.24f), MaterialPalette.WeatheredGranite);
            CreatePart("RightKnuckle", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.64f, 0.06f), Vector3.zero, new Vector3(0.28f, 0.22f, 0.28f), MaterialPalette.AgedIron);

            anim.CacheRenderers();
            return root;
        }

        private static GameObject CreateWraithStalkerVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("WraithStalker_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.WraithGlide;

            CreateGroundDecal("ShadowDecal", root.transform, 1.20f, 0.025f, MaterialPalette.ShadowDecal);

            // Hovering 0.55m above floor
            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, new Vector3(0f, 0.55f, 0f));
            anim.BodyRoot = bodyRoot;

            // Tapered Spectral Shroud (inverted cone tail + chest core)
            CreateMeshPart("SpectralTail", GetConeMesh(0.06f, 0.34f, 0.96f, 7), bodyRoot, new Vector3(0f, 0.42f, -0.04f), new Vector3(-12f, 0f, 0f), Vector3.one, MaterialPalette.WraithMist);
            CreateMeshPart("SoulCore", CreateCrystalMesh(0.14f, 0.42f, 6), bodyRoot, new Vector3(0f, 0.72f, 0.14f), Vector3.zero, Vector3.one, MaterialPalette.SoulCyanGlow, false);

            // Tattered Spectral Ribbons
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 0.94f, -0.14f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("WraithShroud", GetCloakMesh(0.56f, 0.28f, 0.98f), cloakPivot, Vector3.zero, new Vector3(16f, 0f, 0f), Vector3.one, MaterialPalette.WraithMist);

            // Phantom Hood + Twin Glowing Cyan Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 0.96f, 0.06f));
            anim.HeadPivot = headPivot;
            CreatePart("PhantomFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.28f, 0.32f, 0.28f), MaterialPalette.ObsidianStone);
            CreateMeshPart("PhantomCowl", GetConeMesh(0.28f, 0.02f, 0.52f, 6), headPivot, new Vector3(0f, 0.28f, -0.08f), new Vector3(-32f, 0f, 0f), Vector3.one, MaterialPalette.WraithMist);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.07f, 0.15f, 0.14f), new Vector3(0f, 0f, -15f), new Vector3(0.085f, 0.036f, 0.04f), MaterialPalette.SoulCyanGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.07f, 0.15f, 0.14f), new Vector3(0f, 0f, 15f), new Vector3(0.085f, 0.036f, 0.04f), MaterialPalette.SoulCyanGlow, false);

            // Twin Spectral Scythe-Arms
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.34f, 0.88f, 0.06f));
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.34f, 0.88f, 0.06f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreatePart("LeftPhantomArm", PrimitiveType.Cube, leftArm, new Vector3(-0.04f, -0.16f, 0.14f), new Vector3(-42f, 0f, 0f), new Vector3(0.11f, 0.42f, 0.11f), MaterialPalette.WraithMist);
            CreateMeshPart("LeftPhantomBlade", CreateCrescentBladeMesh(0.52f, 0.34f, 120f, 0.05f, 10), leftArm, new Vector3(-0.08f, -0.26f, 0.46f), new Vector3(0f, -65f, 82f), Vector3.one, MaterialPalette.SoulCyanGlow, false);

            CreatePart("RightPhantomArm", PrimitiveType.Cube, rightArm, new Vector3(0.04f, -0.16f, 0.14f), new Vector3(-42f, 0f, 0f), new Vector3(0.11f, 0.42f, 0.11f), MaterialPalette.WraithMist);
            CreateMeshPart("RightPhantomBlade", CreateCrescentBladeMesh(0.52f, 0.34f, 120f, 0.05f, 10), rightArm, new Vector3(0.08f, -0.26f, 0.46f), new Vector3(0f, 65f, -82f), Vector3.one, MaterialPalette.AbyssVioletGlow, false);

            anim.CacheRenderers();
            return root;
        }

        private static GameObject CreateBossMalakorVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("BossMalakor_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.BossArchon;

            // Boss Ground Shadow + Glowing Crimson Archon Aura Ring
            CreateGroundDecal("ShadowDecal", root.transform, 3.45f, 0.025f, MaterialPalette.ShadowDecal);
            CreateGroundDecal("BossAuraRing", root.transform, 3.60f, 0.045f, MaterialPalette.BossAuraRingMat);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            // Towering 2.35x Archon Frame
            Transform archonFrame = CreatePivot("ArchonFrame", bodyRoot, Vector3.zero);
            archonFrame.localScale = Vector3.one * 2.35f;

            // Armored Striding Legs & Battle Skirt
            Transform leftLeg = CreatePivot("LeftLegPivot", archonFrame, new Vector3(-0.20f, 0.68f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", archonFrame, new Vector3(0.20f, 0.68f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;

            BuildArmoredLeg(leftLeg, MaterialPalette.BossArmor, MaterialPalette.AntiqueGold);
            BuildArmoredLeg(rightLeg, MaterialPalette.BossArmor, MaterialPalette.AntiqueGold);
            CreateMeshPart("ArchonWarSkirt", GetConeMesh(0.54f, 0.34f, 0.72f, 8), archonFrame, new Vector3(0f, 0.48f, -0.02f), Vector3.zero, Vector3.one, MaterialPalette.BossMantle);

            // Obsidian Armored Torso + Exposed Molten Crimson Heart Ribcage
            CreatePart("ArchonTorso", PrimitiveType.Cube, archonFrame, new Vector3(0f, 1.08f, 0f), Vector3.zero, new Vector3(0.68f, 0.74f, 0.42f), MaterialPalette.BossArmor);
            CreateMeshPart("CrimsonCore", CreateCrystalMesh(0.16f, 0.42f, 6), archonFrame, new Vector3(0f, 1.12f, 0.21f), Vector3.zero, Vector3.one, MaterialPalette.BloodGlow, false);
            CreatePart("RibCageBar1", PrimitiveType.Cube, archonFrame, new Vector3(0f, 1.20f, 0.23f), Vector3.zero, new Vector3(0.52f, 0.055f, 0.06f), MaterialPalette.AntiqueGold);
            CreatePart("RibCageBar2", PrimitiveType.Cube, archonFrame, new Vector3(0f, 1.04f, 0.23f), Vector3.zero, new Vector3(0.46f, 0.055f, 0.06f), MaterialPalette.AntiqueGold);
            CreatePart("BeltGold", PrimitiveType.Cube, archonFrame, new Vector3(0f, 0.74f, 0f), Vector3.zero, new Vector3(0.66f, 0.12f, 0.44f), MaterialPalette.AntiqueGold);

            // Massive Horned Obsidian & Gold Pauldrons
            BuildBossPauldron(archonFrame, -1f);
            BuildBossPauldron(archonFrame, 1f);

            // Billowing Ashen Blood Mantle
            Transform cloakPivot = CreatePivot("CloakPivot", archonFrame, new Vector3(0f, 1.44f, -0.22f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("ArchonMantleCenter", GetCloakMesh(0.84f, 1.24f, 1.44f), cloakPivot, Vector3.zero, new Vector3(10f, 0f, 0f), Vector3.one, MaterialPalette.BossMantle);
            CreatePart("MantleGoldBar", PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.02f, -0.05f), Vector3.zero, new Vector3(0.76f, 0.09f, 0.08f), MaterialPalette.AntiqueGold);

            // Horned Archon Helm + Floating Jagged Antique-Gold Crown
            Transform headPivot = CreatePivot("HeadPivot", archonFrame, new Vector3(0f, 1.50f, 0.03f));
            anim.HeadPivot = headPivot;
            CreatePart("ArchonHelm", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.32f, 0.38f, 0.34f), MaterialPalette.BossArmor);
            CreatePart("HelmCrest", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.24f, 0.17f), Vector3.zero, new Vector3(0.07f, 0.34f, 0.06f), MaterialPalette.AntiqueGold);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.08f, 0.20f, 0.18f), new Vector3(0f, 0f, -12f), new Vector3(0.085f, 0.042f, 0.04f), MaterialPalette.BloodGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.08f, 0.20f, 0.18f), new Vector3(0f, 0f, 12f), new Vector3(0.085f, 0.042f, 0.04f), MaterialPalette.BloodGlow, false);

            // Floating Spiked Gold Crown above head
            Transform crownHolder = CreatePivot("FloatingCrown", headPivot, new Vector3(0f, 0.50f, 0f));
            CreateMeshPart("CrownRing", CreateDoubleSidedRingMesh(0.18f, 0.25f, 18), crownHolder, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                float spikeH = (i % 2 == 0) ? 0.26f : 0.16f;
                Vector3 pos = new Vector3(Mathf.Sin(a) * 0.21f, spikeH * 0.5f, Mathf.Cos(a) * 0.21f);
                CreateMeshPart("CrownSpike_" + i, GetConeMesh(0.045f, 0.008f, spikeH, 4), crownHolder, pos, Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
            }

            // Arms + Colossal Blood Halberd
            Transform leftArm = CreatePivot("LeftArmPivot", archonFrame, new Vector3(-0.50f, 1.32f, 0.02f));
            Transform rightArm = CreatePivot("RightArmPivot", archonFrame, new Vector3(0.50f, 1.32f, 0.02f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreatePart("LeftArmArmor", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.26f, 0.04f), Vector3.zero, new Vector3(0.20f, 0.52f, 0.20f), MaterialPalette.BossArmor);
            CreatePart("LeftArmCuff", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.48f, 0.06f), Vector3.zero, new Vector3(0.23f, 0.16f, 0.23f), MaterialPalette.AntiqueGold);

            CreatePart("RightArmArmor", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.26f, 0.04f), Vector3.zero, new Vector3(0.20f, 0.52f, 0.20f), MaterialPalette.BossArmor);
            CreatePart("RightArmCuff", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.48f, 0.06f), Vector3.zero, new Vector3(0.23f, 0.16f, 0.23f), MaterialPalette.AntiqueGold);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.05f, -0.50f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("HalberdShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.25f, 0.24f), new Vector3(64f, 0f, 0f), new Vector3(0.075f, 1.25f, 0.075f), MaterialPalette.ObsidianStone);
            CreatePart("HalberdGuard", PrimitiveType.Cube, weaponPivot, new Vector3(0f, 0.64f, 1.04f), new Vector3(64f, 0f, 0f), new Vector3(0.46f, 0.14f, 0.14f), MaterialPalette.AntiqueGold);
            CreateMeshPart("HalberdSpearTip", GetConeMesh(0.11f, 0.01f, 0.56f, 4), weaponPivot, new Vector3(0f, 0.88f, 1.48f), new Vector3(64f, 0f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("HalberdAxeBlade", CreateCrescentBladeMesh(0.76f, 0.44f, 150f, 0.08f, 12), weaponPivot, new Vector3(-0.18f, 0.72f, 1.18f), new Vector3(0f, -45f, 20f), Vector3.one, MaterialPalette.BloodGlow, false);

            anim.CacheRenderers();
            return root;
        }

        // =====================================================================
        // WEAPONS, PROJECTILES & HAZARD ZONES
        // =====================================================================

        public static GameObject CreateScytheProjectileVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("BloodScythe_Projectile", parent);

            // Twin opposed razor blood crescent blades forming a whirling reaper disc
            CreateMeshPart("CrescentPrimary", CreateCrescentBladeMesh(1.05f, 0.62f, 158f, 0.09f, 14), root.transform, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("CrescentSecondary", CreateCrescentBladeMesh(0.95f, 0.58f, 140f, 0.07f, 12), root.transform, Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, MaterialPalette.CrimsonCloak, false);
            CreatePart("CenterHub", PrimitiveType.Cylinder, root.transform, Vector3.zero, Vector3.zero, new Vector3(0.36f, 0.06f, 0.36f), MaterialPalette.DarkSteel, false);
            CreateMeshPart("GoldCoreRing", CreateDoubleSidedRingMesh(0.24f, 0.36f, 18), root.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold, false);

            CreateMeshPart("BloodAura", CreateRingMesh(0.55f, 1.25f, 24), root.transform, new Vector3(0f, -0.02f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ScytheAuraMat, false);

            return root;
        }

        public static GameObject CreateSoulOrbVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("SoulLantern_Visual", parent);

            // Gothic iron lantern cage + blazing cyan soul crystal core
            CreateMeshPart("SoulCrystal", CreateCrystalMesh(0.22f, 0.52f, 6), root.transform, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.SoulCyanGlow, false);
            CreatePart("LanternTopCap", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.30f, 0f), Vector3.zero, new Vector3(0.36f, 0.05f, 0.36f), MaterialPalette.AntiqueGold, false);
            CreatePart("LanternBotCap", PrimitiveType.Cylinder, root.transform, new Vector3(0f, -0.30f, 0f), Vector3.zero, new Vector3(0.34f, 0.05f, 0.34f), MaterialPalette.AntiqueGold, false);
            CreateMeshPart("TopFinial", GetConeMesh(0.11f, 0.01f, 0.22f, 5), root.transform, new Vector3(0f, 0.42f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AgedIron, false);

            // 4 vertical cage bars
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 barPos = new Vector3(Mathf.Cos(a) * 0.18f, 0f, Mathf.Sin(a) * 0.18f);
                CreatePart("CageBar_" + i, PrimitiveType.Cube, root.transform, barPos, Vector3.zero, new Vector3(0.045f, 0.58f, 0.045f), MaterialPalette.AgedIron, false);
            }

            CreateMeshPart("LanternHalo", CreateRingMesh(0.20f, 0.62f, 20), root.transform, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.SoulLanternHaloMat, false);

            return root;
        }

        public static GameObject CreateAbyssalBoltVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("AbyssalBolt_Visual", parent);

            // Elongated faceted violet dart pointing along +Z
            CreateMeshPart("BoltSpear", CreateCrystalMesh(0.17f, 0.92f, 6), root.transform, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.AbyssVioletGlow, false);
            CreatePart("DarkFinH", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, -0.22f), Vector3.zero, new Vector3(0.42f, 0.045f, 0.34f), MaterialPalette.ObsidianStone, false);
            CreatePart("DarkFinV", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, -0.22f), Vector3.zero, new Vector3(0.045f, 0.34f, 0.34f), MaterialPalette.ObsidianStone, false);
            CreatePart("TipCore", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0.24f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.28f), MaterialPalette.SoulCyanGlow, false);

            return root;
        }

        public static GameObject CreateFlameVialVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("FlameVial_Visual", parent);

            CreatePart("GlassFlask", PrimitiveType.Sphere, root.transform, Vector3.zero, Vector3.zero, new Vector3(0.36f, 0.40f, 0.36f), MaterialPalette.BrimstoneOrangeGlow, false);
            CreatePart("FlaskCollar", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.09f, 0.16f), MaterialPalette.AgedIron, false);
            CreatePart("FlaskStopper", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.32f, 0f), Vector3.zero, new Vector3(0.12f, 0.10f, 0.12f), MaterialPalette.AntiqueGold, false);
            CreatePart("FlameWick", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.40f, 0f), Vector3.zero, new Vector3(0.16f, 0.18f, 0.16f), MaterialPalette.HolyGoldGlow, false);

            return root;
        }

        public static GameObject CreateEnemyOrbVisual(bool isBossOrb = false, Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot(isBossOrb ? "BossOrb_Visual" : "EnemyOrb_Visual", parent);
            float scale = isBossOrb ? 1.55f : 1.0f;

            CreatePart("BloodCore", PrimitiveType.Sphere, root.transform, Vector3.zero, Vector3.zero, Vector3.one * (0.42f * scale), MaterialPalette.BloodGlow, false);
            CreateMeshPart("OrbRingA", CreateDoubleSidedRingMesh(0.24f * scale, 0.32f * scale, 18), root.transform, Vector3.zero, new Vector3(32f, 0f, 22f), Vector3.one, isBossOrb ? MaterialPalette.HolyGoldGlow : MaterialPalette.ObsidianStone, false);
            CreateMeshPart("OrbRingB", CreateDoubleSidedRingMesh(0.24f * scale, 0.32f * scale, 18), root.transform, Vector3.zero, new Vector3(-32f, 45f, -22f), Vector3.one, isBossOrb ? MaterialPalette.AntiqueGold : MaterialPalette.ObsidianStone, false);

            return root;
        }

        public static GameObject CreateCursedFlamePoolVisual(float radius, Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("CursedFlamePool_Visual", parent);
            float r = Mathf.Max(0.5f, radius);

            // Outer glowing rune ring on floor
            CreateGroundDecal("FlameRuneDisc", root.transform, r * 2.0f, 0.045f, MaterialPalette.FlamePoolRingMat);

            // Inner burning crimson-orange radial glow
            CreateGroundDecal("FlameCoreGlow", root.transform, r * 1.85f, 0.035f, MaterialPalette.FlamePoolCoreMat);

            // Stylized perimeter low-poly flame tongues
            int tongues = 7;
            for (int i = 0; i < tongues; i++)
            {
                float angle = (i / (float)tongues) * Mathf.PI * 2f;
                float dist = r * (0.55f + (i % 2) * 0.25f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0.22f, Mathf.Sin(angle) * dist);
                float h = 0.42f + (i % 3) * 0.16f;
                Material mat = (i % 2 == 0) ? MaterialPalette.BrimstoneOrangeGlow : MaterialPalette.BloodGlow;
                CreateMeshPart("FlameTongue_" + i, GetConeMesh(0.16f, 0.015f, h, 5), root.transform, pos, new Vector3(0f, angle * Mathf.Rad2Deg, 0f), Vector3.one, mat, false);
            }

            // Lightweight rising brimstone ember ParticleSystem
            GameObject psObj = new GameObject("PoolEmbers");
            psObj.transform.SetParent(root.transform, false);
            psObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialPalette.BrimstoneOrangeColor, MaterialPalette.HolyGoldColor);
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 18f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = r * 0.85f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(MaterialPalette.HolyGoldColor, 0f),
                    new GradientColorKey(MaterialPalette.BrimstoneOrangeColor, 0.5f),
                    new GradientColorKey(MaterialPalette.BloodGlowColor, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.9f, 0.2f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return root;
        }

        // =====================================================================
        // PICKUPS (EXP GEMS)
        // =====================================================================

        public static GameObject CreateExpGemVisual(int tier, Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("SoulShard_Tier" + tier, parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.FloatingCrystal;

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, new Vector3(0f, 0.42f, 0f));
            anim.BodyRoot = bodyRoot;

            if (tier <= 0)
            {
                // Tier 0: Small Cyan Soul Shard
                CreateGroundDecal("ShadowDecal", root.transform, 0.52f, 0.022f, MaterialPalette.ShadowDecal);
                CreateMeshPart("ShardCrystal", CreateCrystalMesh(0.18f, 0.52f, 6), bodyRoot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.SoulCyanGlow, false);
            }
            else if (tier == 1)
            {
                // Tier 1: Medium Abyss Violet Soul Shard with gold collar
                CreateGroundDecal("ShadowDecal", root.transform, 0.68f, 0.022f, MaterialPalette.ShadowDecal);
                CreateMeshPart("ShardCrystal", CreateCrystalMesh(0.24f, 0.70f, 6), bodyRoot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.AbyssVioletGlow, false);
                CreateMeshPart("GoldBand", CreateDoubleSidedRingMesh(0.22f, 0.29f, 12), bodyRoot, new Vector3(0f, 0.03f, 0f), new Vector3(18f, 0f, 0f), Vector3.one, MaterialPalette.AntiqueGold, false);
            }
            else
            {
                // Tier 2: Large Radiant Gold-Crimson Soul Reliquary Shard
                CreateGroundDecal("ShadowDecal", root.transform, 0.88f, 0.022f, MaterialPalette.ShadowDecal);
                CreateMeshPart("ShardCrystal", CreateCrystalMesh(0.30f, 0.88f, 8), bodyRoot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
                CreateMeshPart("InnerBloodShard", CreateCrystalMesh(0.18f, 0.96f, 6), bodyRoot, Vector3.zero, new Vector3(0f, 30f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);
                CreateMeshPart("GoldHaloA", CreateDoubleSidedRingMesh(0.32f, 0.40f, 18), bodyRoot, Vector3.zero, new Vector3(32f, 0f, 22f), Vector3.one, MaterialPalette.AntiqueGold, false);
            }

            anim.CacheRenderers();
            return root;
        }

        // =====================================================================
        // REUSABLE CACHED PROCEDURAL MESHES
        // =====================================================================

        public static Mesh CreateCrystalMesh(float radius = 0.25f, float height = 0.7f, int sides = 6)
        {
            sides = Mathf.Max(3, sides);
            string key = string.Format("Crystal_{0:F2}_{1:F2}_{2}", radius, height, sides);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            Vector3 top = new Vector3(0f, height * 0.5f, 0f);
            Vector3 bottom = new Vector3(0f, -height * 0.5f, 0f);
            float midY = height * 0.06f;

            Vector3[] ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(a) * radius, midY, Mathf.Sin(a) * radius);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 p0 = ring[i];
                Vector3 p1 = ring[next];
                Vector3 midEdge = (p0 + p1) * 0.5f;

                Vector3 outTop = (midEdge + new Vector3(0f, radius * 0.4f, 0f)).normalized;
                Vector3 outBot = (midEdge + new Vector3(0f, -radius * 0.4f, 0f)).normalized;

                AddTriangleOutward(verts, uvs, tris, top, p1, p0, outTop);
                AddTriangleOutward(verts, uvs, tris, bottom, p0, p1, outBot);
            }

            Mesh mesh = BuildMesh(key, verts, uvs, tris);
            CustomMeshCache[key] = mesh;
            return mesh;
        }

        public static Mesh CreateCrescentBladeMesh(float outerRadius = 1.0f, float innerRadius = 0.62f, float arcDegrees = 155f, float thickness = 0.08f, int segments = 14)
        {
            segments = Mathf.Max(4, segments);
            string key = string.Format("Crescent_{0:F2}_{1:F2}_{2:F1}_{3:F2}_{4}", outerRadius, innerRadius, arcDegrees, thickness, segments);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float halfArcRad = arcDegrees * 0.5f * Mathf.Deg2Rad;
            float halfThick = thickness * 0.5f;

            Vector3[] outerPts = new Vector3[segments + 1];
            Vector3[] spineTop = new Vector3[segments + 1];
            Vector3[] spineBot = new Vector3[segments + 1];
            Vector3[] innerPts = new Vector3[segments + 1];

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float angle = Mathf.Lerp(-halfArcRad, halfArcRad, u);
                Vector3 dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));

                // Smooth wicked point taper at both crescent tips
                float taper = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.55f);
                float curInner = Mathf.Lerp(outerRadius, innerRadius, taper);
                float curMid = Mathf.Lerp(outerRadius, Mathf.Lerp(innerRadius, outerRadius, 0.35f), taper);
                float curH = halfThick * taper;

                outerPts[i] = dir * outerRadius;
                innerPts[i] = dir * curInner;
                spineTop[i] = dir * curMid + new Vector3(0f, curH, 0f);
                spineBot[i] = dir * curMid + new Vector3(0f, -curH, 0f);
            }

            for (int i = 0; i < segments; i++)
            {
                Vector3 radialOut = ((outerPts[i] + outerPts[i + 1]) * 0.5f).normalized;

                // Top bevel: inner -> spineTop -> outer
                AddQuadOutward(verts, uvs, tris, innerPts[i], innerPts[i + 1], spineTop[i + 1], spineTop[i], Vector3.up - radialOut * 0.3f);
                AddQuadOutward(verts, uvs, tris, spineTop[i], spineTop[i + 1], outerPts[i + 1], outerPts[i], Vector3.up + radialOut * 0.3f);

                // Bottom bevel: outer -> spineBot -> inner
                AddQuadOutward(verts, uvs, tris, outerPts[i], outerPts[i + 1], spineBot[i + 1], spineBot[i], Vector3.down + radialOut * 0.3f);
                AddQuadOutward(verts, uvs, tris, spineBot[i], spineBot[i + 1], innerPts[i + 1], innerPts[i], Vector3.down - radialOut * 0.3f);
            }

            Mesh mesh = BuildMesh(key, verts, uvs, tris);
            CustomMeshCache[key] = mesh;
            return mesh;
        }

        public static Mesh CreateRingMesh(float innerRadius, float outerRadius, int segments = 32)
        {
            segments = Mathf.Max(8, segments);
            string key = string.Format("Ring_{0:F2}_{1:F2}_{2}", innerRadius, outerRadius, segments);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            int vertCount = (segments + 1) * 2;
            Vector3[] verts = new Vector3[vertCount];
            Vector3[] normals = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);

                int vi = i * 2;
                verts[vi] = new Vector3(c * innerRadius, 0f, s * innerRadius);
                verts[vi + 1] = new Vector3(c * outerRadius, 0f, s * outerRadius);

                normals[vi] = Vector3.up;
                normals[vi + 1] = Vector3.up;

                uvs[vi] = new Vector2(u, 0f);
                uvs[vi + 1] = new Vector2(u, 1f);
            }

            for (int i = 0; i < segments; i++)
            {
                int vi = i * 2;
                int ti = i * 6;
                // Verified +Y normal winding
                tris[ti] = vi;
                tris[ti + 1] = vi + 3;
                tris[ti + 2] = vi + 1;

                tris[ti + 3] = vi;
                tris[ti + 4] = vi + 2;
                tris[ti + 5] = vi + 3;
            }

            Mesh mesh = new Mesh();
            mesh.name = key;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            CustomMeshCache[key] = mesh;
            return mesh;
        }

        public static Mesh CreateDoubleSidedRingMesh(float innerRadius, float outerRadius, int segments = 32)
        {
            segments = Mathf.Max(8, segments);
            string key = string.Format("RingDS_{0:F2}_{1:F2}_{2}", innerRadius, outerRadius, segments);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            int halfVerts = (segments + 1) * 2;
            Vector3[] verts = new Vector3[halfVerts * 2];
            Vector3[] normals = new Vector3[halfVerts * 2];
            Vector2[] uvs = new Vector2[halfVerts * 2];
            int[] tris = new int[segments * 12];

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);

                int vi = i * 2;
                Vector3 innerPos = new Vector3(c * innerRadius, 0f, s * innerRadius);
                Vector3 outerPos = new Vector3(c * outerRadius, 0f, s * outerRadius);

                // Top face (+Y)
                verts[vi] = innerPos;
                verts[vi + 1] = outerPos;
                normals[vi] = Vector3.up;
                normals[vi + 1] = Vector3.up;
                uvs[vi] = new Vector2(u, 0f);
                uvs[vi + 1] = new Vector2(u, 1f);

                // Bottom face (-Y)
                int bi = halfVerts + vi;
                verts[bi] = innerPos;
                verts[bi + 1] = outerPos;
                normals[bi] = Vector3.down;
                normals[bi + 1] = Vector3.down;
                uvs[bi] = new Vector2(u, 0f);
                uvs[bi + 1] = new Vector2(u, 1f);
            }

            for (int i = 0; i < segments; i++)
            {
                int vi = i * 2;
                int ti = i * 6;
                // Top (+Y normal)
                tris[ti] = vi;
                tris[ti + 1] = vi + 3;
                tris[ti + 2] = vi + 1;
                tris[ti + 3] = vi;
                tris[ti + 4] = vi + 2;
                tris[ti + 5] = vi + 3;

                int bi = halfVerts + vi;
                int bti = segments * 6 + ti;
                // Bottom (-Y normal)
                tris[bti] = bi;
                tris[bti + 1] = bi + 1;
                tris[bti + 2] = bi + 3;
                tris[bti + 3] = bi;
                tris[bti + 4] = bi + 3;
                tris[bti + 5] = bi + 2;
            }

            Mesh mesh = new Mesh();
            mesh.name = key;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            CustomMeshCache[key] = mesh;
            return mesh;
        }

        public static Mesh CreateGothicArchMesh(float width, float height, float depth)
        {
            string key = string.Format("GothicArch_{0:F2}_{1:F2}_{2:F2}", width, height, depth);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float halfW = width * 0.5f;
            float innerHalfW = width * 0.32f;
            float springY = height * 0.54f;
            float innerPeakY = height * 0.85f;
            float halfD = depth * 0.5f;

            // Left and right vertical jamb pillars
            AddBoxSection(verts, uvs, tris, new Vector3(-halfW, 0f, -halfD), new Vector3(-innerHalfW, springY, halfD));
            AddBoxSection(verts, uvs, tris, new Vector3(innerHalfW, 0f, -halfD), new Vector3(halfW, springY, halfD));

            // Pointed Gothic Lancet Arch curves (left and right sides)
            const int arcSegs = 7;
            float R = 2f * innerHalfW;
            float sinPeak = Mathf.Sin(Mathf.PI * 2f / 3f);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2[] innerPts = new Vector2[arcSegs + 1];
                Vector2[] outerPts = new Vector2[arcSegs + 1];

                for (int i = 0; i <= arcSegs; i++)
                {
                    float t = i / (float)arcSegs;
                    float ang = Mathf.Lerp(Mathf.PI, Mathf.PI * 2f / 3f, t);
                    float xLeft = innerHalfW + R * Mathf.Cos(ang); // -innerHalfW .. 0
                    float yNorm = Mathf.Sin(ang) / sinPeak;        // 0 .. 1

                    float ix = (side < 0) ? xLeft : -xLeft;
                    float iy = Mathf.Lerp(springY, innerPeakY, yNorm);

                    float ox = Mathf.Lerp(side * halfW, 0f, t);
                    float oy = Mathf.Lerp(springY + (height - springY) * 0.12f, height, Mathf.Pow(yNorm, 0.85f));

                    innerPts[i] = new Vector2(ix, iy);
                    outerPts[i] = new Vector2(ox, oy);
                }

                for (int i = 0; i < arcSegs; i++)
                {
                    Vector3 i0F = new Vector3(innerPts[i].x, innerPts[i].y, -halfD);
                    Vector3 i1F = new Vector3(innerPts[i + 1].x, innerPts[i + 1].y, -halfD);
                    Vector3 o0F = new Vector3(outerPts[i].x, outerPts[i].y, -halfD);
                    Vector3 o1F = new Vector3(outerPts[i + 1].x, outerPts[i + 1].y, -halfD);

                    Vector3 i0B = new Vector3(innerPts[i].x, innerPts[i].y, halfD);
                    Vector3 i1B = new Vector3(innerPts[i + 1].x, innerPts[i + 1].y, halfD);
                    Vector3 o0B = new Vector3(outerPts[i].x, outerPts[i].y, halfD);
                    Vector3 o1B = new Vector3(outerPts[i + 1].x, outerPts[i + 1].y, halfD);

                    // Front & Back stone faces
                    AddQuadOutward(verts, uvs, tris, i0F, o0F, o1F, i1F, Vector3.back);
                    AddQuadOutward(verts, uvs, tris, i0B, i1B, o1B, o0B, Vector3.forward);

                    // Inner arch soffit (points inward & slightly downward)
                    Vector3 soffitOut = new Vector3(-side, -0.6f, 0f).normalized;
                    AddQuadOutward(verts, uvs, tris, i0F, i1F, i1B, i0B, soffitOut);

                    // Outer sloped gable rim (points outward & upward)
                    Vector3 gableOut = new Vector3(side, 0.7f, 0f).normalized;
                    AddQuadOutward(verts, uvs, tris, o0F, o0B, o1B, o1F, gableOut);
                }
            }

            Mesh mesh = BuildMesh(key, verts, uvs, tris);
            CustomMeshCache[key] = mesh;
            return mesh;
        }

        // =====================================================================
        // SHARED TRACK B PROCEDURAL GEOMETRY HELPERS (COLLIDER-FREE)
        // =====================================================================

        public static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            if (PrimitiveMeshCache.TryGetValue(type, out Mesh cached) && cached != null)
            {
                return cached;
            }

            GameObject temp = GameObject.CreatePrimitive(type);
            Collider col = temp.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            MeshFilter mf = temp.GetComponent<MeshFilter>();
            Mesh mesh = mf != null ? mf.sharedMesh : null;

            if (Application.isPlaying)
            {
                Object.Destroy(temp);
            }
            else
            {
                Object.DestroyImmediate(temp);
            }

            PrimitiveMeshCache[type] = mesh;
            return mesh;
        }

        public static Mesh GetConeMesh(float bottomRadius, float topRadius, float height, int sides = 8)
        {
            sides = Mathf.Max(3, sides);
            string key = string.Format("Cone_{0:F2}_{1:F2}_{2:F2}_{3}", bottomRadius, topRadius, height, sides);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float halfH = height * 0.5f;
            Vector3 botCenter = new Vector3(0f, -halfH, 0f);
            Vector3 topCenter = new Vector3(0f, halfH, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                float midA = (a0 + a1) * 0.5f;

                Vector3 b0 = new Vector3(Mathf.Cos(a0) * bottomRadius, -halfH, Mathf.Sin(a0) * bottomRadius);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * bottomRadius, -halfH, Mathf.Sin(a1) * bottomRadius);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * topRadius, halfH, Mathf.Sin(a0) * topRadius);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * topRadius, halfH, Mathf.Sin(a1) * topRadius);

                Vector3 outward = new Vector3(Mathf.Cos(midA), (bottomRadius - topRadius) / Mathf.Max(height, 0.05f), Mathf.Sin(midA)).normalized;

                if (topRadius > 0.004f)
                {
                    AddQuadOutward(verts, uvs, tris, b0, t0, t1, b1, outward);
                    AddTriangleOutward(verts, uvs, tris, topCenter, t1, t0, Vector3.up);
                }
                else
                {
                    AddTriangleOutward(verts, uvs, tris, topCenter, b1, b0, outward);
                }

                if (bottomRadius > 0.004f)
                {
                    AddTriangleOutward(verts, uvs, tris, botCenter, b0, b1, Vector3.down);
                }
            }

            Mesh mesh = BuildMesh(key, verts, uvs, tris);
            CustomMeshCache[key] = mesh;
            return mesh;
        }

        public static GameObject CreatePart(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPosition,
            Vector3 localEulerAngles,
            Vector3 localScale,
            Material material,
            bool castShadows = true)
        {
            return CreateMeshPart(
                name,
                GetPrimitiveMesh(primitiveType),
                parent,
                localPosition,
                localEulerAngles,
                localScale,
                material,
                castShadows);
        }

        public static GameObject CreateMeshPart(
            string name,
            Mesh mesh,
            Transform parent,
            Vector3 localPosition,
            Vector3 localEulerAngles,
            Vector3 localScale,
            Material material,
            bool castShadows = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localEulerAngles = localEulerAngles;
            go.transform.localScale = localScale;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = castShadows;

            return go;
        }

        public static GameObject CreateGroundDecal(string name, Transform parent, float diameter, float yOffset, Material material)
        {
            return CreatePart(
                name,
                PrimitiveType.Quad,
                parent,
                new Vector3(0f, yOffset, 0f),
                new Vector3(90f, 0f, 0f),
                new Vector3(diameter, diameter, 1f),
                material,
                false);
        }

        // =====================================================================
        // INTERNAL ANATOMY & SILHOUETTE BUILDERS
        // =====================================================================

        private static GameObject CreateVisualRoot(string name, Transform parent)
        {
            GameObject root = new GameObject(name);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            return root;
        }

        private static Transform CreatePivot(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        private static void BuildArmoredLeg(Transform legPivot, Material bootMat, Material plateMat)
        {
            CreatePart("Thigh", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(0.17f, 0.34f, 0.18f), bootMat);
            CreatePart("KneeGuard", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.32f, 0.05f), Vector3.zero, new Vector3(0.19f, 0.13f, 0.16f), plateMat);
            CreatePart("Shin", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.46f, 0f), Vector3.zero, new Vector3(0.16f, 0.28f, 0.17f), plateMat);
            CreatePart("Boot", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.58f, 0.06f), Vector3.zero, new Vector3(0.17f, 0.10f, 0.28f), bootMat);
        }

        private static void BuildGhoulClawArm(Transform armPivot)
        {
            CreatePart("UpperArm", PrimitiveType.Capsule, armPivot, new Vector3(0f, -0.22f, 0.06f), new Vector3(-24f, 0f, 0f), new Vector3(0.11f, 0.28f, 0.11f), MaterialPalette.GhoulFlesh);
            CreatePart("Forearm", PrimitiveType.Capsule, armPivot, new Vector3(0f, -0.44f, 0.18f), new Vector3(-36f, 0f, 0f), new Vector3(0.10f, 0.24f, 0.10f), MaterialPalette.GhoulFlesh);

            // 3 elongated bone claws
            for (int c = -1; c <= 1; c++)
            {
                CreateMeshPart(
                    "Claw_" + (c + 1),
                    GetConeMesh(0.028f, 0.004f, 0.24f, 4),
                    armPivot,
                    new Vector3(c * 0.048f, -0.60f, 0.34f),
                    new Vector3(58f, c * 8f, 0f),
                    Vector3.one,
                    MaterialPalette.BoneIvory);
            }
        }

        private static void BuildBossPauldron(Transform frame, float sideSign)
        {
            string tag = sideSign < 0f ? "Left" : "Right";
            CreatePart(tag + "BossPauldron", PrimitiveType.Sphere, frame, new Vector3(sideSign * 0.50f, 1.42f, 0f), new Vector3(0f, 0f, -sideSign * 18f), new Vector3(0.46f, 0.34f, 0.48f), MaterialPalette.BossArmor);
            CreatePart(tag + "PauldronTrim", PrimitiveType.Cube, frame, new Vector3(sideSign * 0.56f, 1.44f, 0f), new Vector3(0f, 0f, -sideSign * 24f), new Vector3(0.16f, 0.26f, 0.46f), MaterialPalette.AntiqueGold);
            CreateMeshPart(tag + "PauldronSpike", GetConeMesh(0.08f, 0.01f, 0.44f, 5), frame, new Vector3(sideSign * 0.62f, 1.68f, -0.02f), new Vector3(-12f, 0f, -sideSign * 34f), Vector3.one, MaterialPalette.AntiqueGold);
        }

        private static Mesh GetCloakMesh(float topWidth, float bottomWidth, float length)
        {
            string key = string.Format("Cloak_{0:F2}_{1:F2}_{2:F2}", topWidth, bottomWidth, length);
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float ht = topWidth * 0.5f;
            float hb = bottomWidth * 0.5f;
            float thick = 0.045f;

            // Tattered 3-point notched Gothic cape hanging down from (0, 0, 0) to y = -length
            Vector3 tL = new Vector3(-ht, 0f, 0f);
            Vector3 tR = new Vector3(ht, 0f, 0f);
            Vector3 mL = new Vector3(-Mathf.Lerp(ht, hb, 0.55f), -length * 0.52f, -0.10f);
            Vector3 mR = new Vector3(Mathf.Lerp(ht, hb, 0.55f), -length * 0.52f, -0.10f);
            Vector3 bL = new Vector3(-hb, -length * 0.94f, -0.22f);
            Vector3 bC = new Vector3(0f, -length, -0.26f);
            Vector3 bR = new Vector3(hb, -length * 0.94f, -0.22f);

            Vector3 off = new Vector3(0f, 0f, thick);

            // Back faces (-Z)
            AddQuadOutward(verts, uvs, tris, tL, tR, mR, mL, Vector3.back);
            AddTriangleOutward(verts, uvs, tris, mL, mR, bC, Vector3.back);
            AddTriangleOutward(verts, uvs, tris, mL, bC, bL, Vector3.back);
            AddTriangleOutward(verts, uvs, tris, mR, bR, bC, Vector3.back);

            // Front inner lining faces (+Z)
            AddQuadOutward(verts, uvs, tris, tL + off, mL + off, mR + off, tR + off, Vector3.forward);
            AddTriangleOutward(verts, uvs, tris, mL + off, bC + off, mR + off, Vector3.forward);
            AddTriangleOutward(verts, uvs, tris, mL + off, bL + off, bC + off, Vector3.forward);
            AddTriangleOutward(verts, uvs, tris, mR + off, bC + off, bR + off, Vector3.forward);

            // Side edges
            AddQuadOutward(verts, uvs, tris, tL, mL, mL + off, tL + off, Vector3.left);
            AddQuadOutward(verts, uvs, tris, mL, bL, bL + off, mL + off, Vector3.left);
            AddQuadOutward(verts, uvs, tris, tR, tR + off, mR + off, mR, Vector3.right);
            AddQuadOutward(verts, uvs, tris, mR, mR + off, bR + off, bR, Vector3.right);

            Mesh mesh = BuildMesh(key, verts, uvs, tris);
            CustomMeshCache[key] = mesh;
            return mesh;
        }

        private static Mesh GetGargoyleWingMesh()
        {
            const string key = "GargoyleWing_Std";
            if (CustomMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            // Swept jagged right stone wing extending +X, +Y, -Z
            Vector3 root = new Vector3(0f, 0f, 0f);
            Vector3 elbow = new Vector3(0.46f, 0.56f, -0.14f);
            Vector3 tip = new Vector3(1.12f, 0.72f, -0.34f);
            Vector3 midEdge = new Vector3(0.76f, 0.04f, -0.22f);
            Vector3 lowerEdge = new Vector3(0.32f, -0.36f, -0.08f);

            Vector3 thick = new Vector3(0f, 0f, 0.08f);

            // Back faces
            AddTriangleOutward(verts, uvs, tris, root, elbow, midEdge, Vector3.back);
            AddTriangleOutward(verts, uvs, tris, elbow, tip, midEdge, Vector3.back);
            AddTriangleOutward(verts, uvs, tris, root, midEdge, lowerEdge, Vector3.back);

            // Front faces
            AddTriangleOutward(verts, uvs, tris, root + thick, midEdge + thick, elbow + thick, Vector3.forward);
            AddTriangleOutward(verts, uvs, tris, elbow + thick, midEdge + thick, tip + thick, Vector3.forward);
            AddTriangleOutward(verts, uvs, tris, root + thick, lowerEdge + thick, midEdge + thick, Vector3.forward);

            // Top ridge edges
            AddQuadOutward(verts, uvs, tris, root, root + thick, elbow + thick, elbow, Vector3.up);
            AddQuadOutward(verts, uvs, tris, elbow, elbow + thick, tip + thick, tip, Vector3.up);

            Mesh mesh = BuildMesh(key, verts, uvs, tris);
            CustomMeshCache[key] = mesh;
            return mesh;
        }

        // =====================================================================
        // LOW-LEVEL OUTWARD-VERIFIED MESH BUILDERS
        // =====================================================================

        private static void AddTriangleOutward(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, outwardHint) < 0f)
            {
                Vector3 tmp = b;
                b = c;
                c = tmp;
            }

            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        private static void AddQuadOutward(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d,
            Vector3 outwardHint)
        {
            AddTriangleOutward(verts, uvs, tris, a, b, c, outwardHint);
            AddTriangleOutward(verts, uvs, tris, a, c, d, outwardHint);
        }

        private static void AddBoxSection(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 min,
            Vector3 max)
        {
            Vector3 p000 = new Vector3(min.x, min.y, min.z);
            Vector3 p100 = new Vector3(max.x, min.y, min.z);
            Vector3 p110 = new Vector3(max.x, max.y, min.z);
            Vector3 p010 = new Vector3(min.x, max.y, min.z);

            Vector3 p001 = new Vector3(min.x, min.y, max.z);
            Vector3 p101 = new Vector3(max.x, min.y, max.z);
            Vector3 p111 = new Vector3(max.x, max.y, max.z);
            Vector3 p011 = new Vector3(min.x, max.y, max.z);

            AddQuadOutward(verts, uvs, tris, p000, p010, p110, p100, Vector3.back);
            AddQuadOutward(verts, uvs, tris, p101, p111, p011, p001, Vector3.forward);
            AddQuadOutward(verts, uvs, tris, p001, p011, p010, p000, Vector3.left);
            AddQuadOutward(verts, uvs, tris, p100, p110, p111, p101, Vector3.right);
            AddQuadOutward(verts, uvs, tris, p010, p011, p111, p110, Vector3.up);
            AddQuadOutward(verts, uvs, tris, p001, p000, p100, p101, Vector3.down);
        }

        private static Mesh BuildMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
