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
        private static readonly Dictionary<string, Material> PropMaterialCache = new Dictionary<string, Material>();
        private static Texture2D _beaconBeamTex;

        // =====================================================================
        // CHARACTERS & ENEMIES
        // =====================================================================

        public static GameObject CreatePlayerVisual(Transform parent = null)
        {
            return CreatePlayerVisual(MetaProgressionManager.SelectedHero, parent);
        }

        public static GameObject CreatePlayerVisual(SinHeroType sinHero, Transform parent = null)
        {
            MaterialPalette.Initialize();

            SinHeroConfig cfg = SinHeroData.GetConfig(sinHero);
            GameObject root = CreateVisualRoot("SinHero_" + sinHero + "_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.HumanoidHero;

            // Ground contact shadow + subtle hero-tinted foot aura ring (ignored by hit-flash via "AuraRing" name)
            CreateGroundDecal("ShadowDecal", root.transform, 1.44f, 0.024f, MaterialPalette.ShadowDecal);
            Material heroFootAuraMat = GetCachedTransparentTexturedMaterial(
                "HeroFootAura_" + sinHero,
                new Color(cfg.PrimaryColor.r * 1.45f, cfg.PrimaryColor.g * 1.45f, cfg.PrimaryColor.b * 1.45f, 0.42f),
                MaterialPalette.GetRuneRingTexture(),
                true,
                2996);
            CreateGroundDecal("HeroAuraRing", root.transform, 1.56f, 0.036f, heroFootAuraMat);

            // Body Root
            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            switch (sinHero)
            {
                case SinHeroType.Wrath:
                    BuildWrathHero(bodyRoot, anim, cfg);
                    break;
                case SinHeroType.Greed:
                    BuildGreedHero(bodyRoot, anim, cfg);
                    break;
                case SinHeroType.Gluttony:
                    BuildGluttonyHero(bodyRoot, anim, cfg);
                    break;
                case SinHeroType.Lust:
                    BuildLustHero(bodyRoot, anim, cfg);
                    break;
                case SinHeroType.Sloth:
                    BuildSlothHero(bodyRoot, anim, cfg);
                    break;
                case SinHeroType.Envy:
                    BuildEnvyHero(bodyRoot, anim, cfg);
                    break;
                case SinHeroType.Pride:
                    BuildPrideHero(bodyRoot, anim, cfg);
                    break;
                default:
                    BuildWrathHero(bodyRoot, anim, cfg);
                    break;
            }

            anim.CacheRenderers();
            return root;
        }

        private static void BuildWrathHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material armorMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.24f, 0.16f, 0.22f, 1f), new Color(0.45f, 0.06f, 0.12f, 1f), 0.25f);
            Material cloakMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.76f, 0.09f, 0.18f, 1f), cfg.PrimaryColor, 0.72f);

            // Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.18f, 0.62f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.18f, 0.62f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, MaterialPalette.DarkLeather, armorMat);
            BuildArmoredLeg(rightLeg, MaterialPalette.DarkLeather, armorMat);

            // Spiked Iron War-Cuirass + Crimson War Sash
            CreatePart("TorsoCore", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.04f, 0f), Vector3.zero, new Vector3(0.60f, 0.68f, 0.36f), armorMat);
            CreatePart("ChestPlate", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.13f, 0.07f), new Vector3(6f, 0f, 0f), new Vector3(0.54f, 0.42f, 0.30f), MaterialPalette.DarkSteel);
            CreatePart("WrathChestBrand", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.12f, 0.23f), new Vector3(0f, 0f, 45f), new Vector3(0.17f, 0.17f, 0.05f), MaterialPalette.BloodGlow, false);
            CreatePart("Belt", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(0.62f, 0.12f, 0.38f), MaterialPalette.DarkLeather);
            CreatePart("BeltBuckle", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0.20f), Vector3.zero, new Vector3(0.18f, 0.14f, 0.06f), MaterialPalette.BloodGlow, false);
            CreateMeshPart("WarSkirt", GetConeMesh(0.48f, 0.32f, 0.56f, 8), bodyRoot, new Vector3(0f, 0.46f, -0.02f), Vector3.zero, Vector3.one, armorMat);

            // Spiked Crimson-Iron Pauldrons
            CreatePart("LeftPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.45f, 1.34f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.40f, 0.28f, 0.42f), armorMat);
            CreatePart("RightPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(0.45f, 1.34f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.40f, 0.28f, 0.42f), armorMat);
            CreateMeshPart("LeftShoulderSpike", GetConeMesh(0.065f, 0.008f, 0.38f, 5), bodyRoot, new Vector3(-0.56f, 1.54f, 0f), new Vector3(0f, 0f, 34f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("RightShoulderSpike", GetConeMesh(0.065f, 0.008f, 0.38f, 5), bodyRoot, new Vector3(0.56f, 1.54f, 0f), new Vector3(0f, 0f, -34f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreatePart("CrimsonCollar", PrimitiveType.Cylinder, bodyRoot, new Vector3(0f, 1.38f, 0.02f), Vector3.zero, new Vector3(0.46f, 0.10f, 0.46f), cloakMat);

            // Tattered Blood-Crimson Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.36f, -0.19f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("BloodCrimsonCloak", GetCloakMesh(0.74f, 1.06f, 1.28f), cloakPivot, Vector3.zero, new Vector3(9f, 0f, 0f), Vector3.one, cloakMat);
            CreatePart("CloakClasp", PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.02f, -0.04f), Vector3.zero, new Vector3(0.32f, 0.08f, 0.06f), MaterialPalette.AntiqueGold);

            // Head: Spiked Iron War-Helm with Twin Sweeping Crimson Horns + Glowing Red Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.46f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("WarHelm", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.17f, 0f), Vector3.zero, new Vector3(0.34f, 0.36f, 0.35f), MaterialPalette.DarkSteel);
            CreatePart("HelmVisorBar", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.17f, 0.18f), Vector3.zero, new Vector3(0.06f, 0.32f, 0.05f), MaterialPalette.AntiqueGold);
            CreateMeshPart("HelmCrestSpike", GetConeMesh(0.06f, 0.008f, 0.28f, 4), headPivot, new Vector3(0f, 0.44f, -0.02f), new Vector3(-16f, 0f, 0f), Vector3.one, MaterialPalette.DarkSteel);
            CreateMeshPart("LeftCrimsonHorn", GetConeMesh(0.072f, 0.010f, 0.50f, 6), headPivot, new Vector3(-0.23f, 0.38f, 0.04f), new Vector3(14f, 0f, 38f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("RightCrimsonHorn", GetConeMesh(0.072f, 0.010f, 0.50f, 6), headPivot, new Vector3(0.23f, 0.38f, 0.04f), new Vector3(14f, 0f, -38f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.085f, 0.18f, 0.185f), new Vector3(0f, 0f, -12f), new Vector3(0.08f, 0.042f, 0.04f), MaterialPalette.BloodGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.085f, 0.18f, 0.185f), new Vector3(0f, 0f, 12f), new Vector3(0.08f, 0.042f, 0.04f), MaterialPalette.BloodGlow, false);

            // Left Arm: Spiked War-Gauntlet
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.43f, 1.25f, 0f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftUpperArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.17f, 0.42f, 0.17f), armorMat);
            CreatePart("LeftGauntlet", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.45f, 0.06f), new Vector3(-18f, 0f, 0f), new Vector3(0.19f, 0.24f, 0.19f), MaterialPalette.DarkSteel);
            CreateMeshPart("LeftKnuckleSpike", GetConeMesh(0.04f, 0.008f, 0.18f, 4), leftArm, new Vector3(-0.04f, -0.54f, 0.16f), new Vector3(72f, 0f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);

            // Right Arm: Blazing Blood Scythe
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.43f, 1.25f, 0f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightUpperArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.17f, 0.42f, 0.17f), armorMat);
            CreatePart("RightGauntlet", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.45f, 0.08f), new Vector3(-24f, 0f, 0f), new Vector3(0.19f, 0.24f, 0.19f), MaterialPalette.DarkSteel);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.05f, -0.48f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("ScytheShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.20f, 0.24f), new Vector3(68f, 0f, 0f), new Vector3(0.072f, 1.02f, 0.072f), MaterialPalette.AgedIron);
            CreatePart("ScytheCollar", PrimitiveType.Cube, weaponPivot, new Vector3(0f, 0.56f, 1.06f), new Vector3(68f, 0f, 0f), new Vector3(0.18f, 0.18f, 0.18f), MaterialPalette.AntiqueGold);
            CreateMeshPart("ScytheBladeOuter", CreateCrescentBladeMesh(0.84f, 0.48f, 146f, 0.075f, 14), weaponPivot, new Vector3(-0.20f, 0.58f, 1.06f), new Vector3(0f, -45f, 12f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("ScytheBladeInner", CreateCrescentBladeMesh(0.68f, 0.50f, 134f, 0.055f, 12), weaponPivot, new Vector3(-0.18f, 0.58f, 1.06f), new Vector3(0f, -45f, 12f), Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
        }

        private static void BuildGreedHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material velvetMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.18f, 0.14f, 0.26f, 1f), new Color(0.32f, 0.18f, 0.52f, 1f), 0.28f);
            Material royalGoldMat = MaterialPalette.CreateHeroTintedMaterial(cfg.PrimaryColor, cfg.PrimaryColor, 0.85f);

            // Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.16f, 0.62f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.16f, 0.62f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, velvetMat, MaterialPalette.GoldChestTrim);
            BuildArmoredLeg(rightLeg, velvetMat, MaterialPalette.GoldChestTrim);

            // Nobleman Obsidian & Royal Gold Mantle
            CreatePart("TorsoCore", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.02f, 0f), Vector3.zero, new Vector3(0.54f, 0.66f, 0.34f), velvetMat);
            CreatePart("GoldLapelL", PrimitiveType.Cube, bodyRoot, new Vector3(-0.14f, 1.10f, 0.18f), new Vector3(0f, 0f, -12f), new Vector3(0.12f, 0.52f, 0.05f), MaterialPalette.GoldChestTrim);
            CreatePart("GoldLapelR", PrimitiveType.Cube, bodyRoot, new Vector3(0.14f, 1.10f, 0.18f), new Vector3(0f, 0f, 12f), new Vector3(0.12f, 0.52f, 0.05f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("ChestRubyGem", CreateCrystalMesh(0.08f, 0.20f, 6), bodyRoot, new Vector3(0f, 1.18f, 0.21f), Vector3.zero, Vector3.one, MaterialPalette.AbyssVioletGlow, false);
            CreatePart("GoldSash", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(0.58f, 0.12f, 0.37f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("NobleCoatSkirt", GetConeMesh(0.52f, 0.30f, 0.62f, 8), bodyRoot, new Vector3(0f, 0.45f, -0.02f), Vector3.zero, Vector3.one, velvetMat);

            // Opulent Gilded Pauldrons & High Noble Collar
            CreatePart("LeftPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.42f, 1.32f, 0f), new Vector3(0f, 0f, 16f), new Vector3(0.40f, 0.28f, 0.40f), MaterialPalette.GoldChestTrim);
            CreatePart("RightPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(0.42f, 1.32f, 0f), new Vector3(0f, 0f, -16f), new Vector3(0.40f, 0.28f, 0.40f), MaterialPalette.GoldChestTrim);
            CreatePart("NobleHighCollar", PrimitiveType.Cylinder, bodyRoot, new Vector3(0f, 1.40f, -0.04f), new Vector3(-12f, 0f, 0f), new Vector3(0.54f, 0.14f, 0.50f), royalGoldMat);

            // Royal Gold-Lined Obsidian Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.36f, -0.18f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("NobleCloak", GetCloakMesh(0.76f, 1.12f, 1.30f), cloakPivot, Vector3.zero, new Vector3(8f, 0f, 0f), Vector3.one, velvetMat);
            CreateMeshPart("NobleGoldLining", GetCloakMesh(0.56f, 0.84f, 1.24f), cloakPivot, new Vector3(0f, -0.02f, -0.02f), new Vector3(8f, 0f, 0f), Vector3.one, royalGoldMat);

            // Head: Ornate Gilded Crown-Hood + Glowing Gold Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.45f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("ShadowFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(0.30f, 0.33f, 0.30f), MaterialPalette.ObsidianStone);
            CreateMeshPart("NobleHood", GetConeMesh(0.28f, 0.06f, 0.46f, 7), headPivot, new Vector3(0f, 0.28f, -0.08f), new Vector3(-24f, 0f, 0f), Vector3.one, velvetMat);
            CreatePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.075f, 0.16f, 0.145f), Vector3.zero, new Vector3(0.07f, 0.046f, 0.045f), MaterialPalette.HolyGoldGlow, false);
            CreatePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.075f, 0.16f, 0.145f), Vector3.zero, new Vector3(0.07f, 0.046f, 0.045f), MaterialPalette.HolyGoldGlow, false);

            // Ornate Spiked Royal Gold Crown
            Transform crownPivot = CreatePivot("RoyalCrown", headPivot, new Vector3(0f, 0.35f, 0.01f));
            CreateMeshPart("CrownBand", CreateDoubleSidedRingMesh(0.17f, 0.23f, 16), crownPivot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.GoldChestTrim);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                float spikeH = (i % 2 == 0) ? 0.25f : 0.16f;
                Vector3 pos = new Vector3(Mathf.Sin(a) * 0.20f, spikeH * 0.5f, Mathf.Cos(a) * 0.20f);
                CreateMeshPart("CrownSpike_" + i, GetConeMesh(0.042f, 0.008f, spikeH, 4), crownPivot, pos, Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
            }

            // Left Arm: Levitating Golden Coin-Sigil
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.40f, 1.24f, 0f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftSleeve", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.42f, 0.16f), velvetMat);
            CreatePart("LeftCuff", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.42f, 0.05f), new Vector3(-16f, 0f, 0f), new Vector3(0.18f, 0.18f, 0.18f), MaterialPalette.GoldChestTrim);

            Transform coinPivot = CreatePivot("CoinSigilPivot", leftArm, new Vector3(-0.08f, -0.58f, 0.24f));
            CreatePart("CoinCoreDisc", PrimitiveType.Cylinder, coinPivot, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.28f, 0.03f, 0.28f), MaterialPalette.HolyGoldGlow, false);
            CreateMeshPart("CoinSigilRing", CreateDoubleSidedRingMesh(0.19f, 0.26f, 16), coinPivot, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.AbyssVioletGlow, false);
            AttachPropAnimator(coinPivot.gameObject, 0.06f, 3.2f, 0f, 150f, 0f);

            // Right Arm: Levitating Golden-Violet Scepter
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.40f, 1.24f, 0f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightSleeve", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.42f, 0.16f), velvetMat);
            CreatePart("RightCuff", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.42f, 0.06f), new Vector3(-20f, 0f, 0f), new Vector3(0.18f, 0.18f, 0.18f), MaterialPalette.GoldChestTrim);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.06f, -0.44f, 0.16f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("ScepterShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.24f, 0.18f), new Vector3(26f, 0f, 0f), new Vector3(0.062f, 0.86f, 0.062f), MaterialPalette.GoldChestTrim);
            Transform scepterHead = CreatePivot("ScepterHead", weaponPivot, new Vector3(0f, 1.06f, 0.56f));
            CreateMeshPart("ScepterVoidCrystal", CreateCrystalMesh(0.15f, 0.40f, 6), scepterHead, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.AbyssVioletGlow, false);
            CreateMeshPart("ScepterGoldRingA", CreateDoubleSidedRingMesh(0.20f, 0.27f, 18), scepterHead, Vector3.zero, new Vector3(32f, 0f, 20f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            CreateMeshPart("ScepterGoldRingB", CreateDoubleSidedRingMesh(0.20f, 0.27f, 18), scepterHead, Vector3.zero, new Vector3(-32f, 45f, -20f), Vector3.one, MaterialPalette.GoldChestTrim, false);
            AttachPropAnimator(scepterHead.gameObject, 0.04f, 3.8f, 0f, 130f, 35f);
        }

        private static void BuildGluttonyHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material cauldronArmorMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.22f, 0.27f, 0.21f, 1f), new Color(0.18f, 0.42f, 0.12f, 1f), 0.24f);
            Material toxicEmeraldGlow = MaterialPalette.CreateHeroTintedMaterial(cfg.PrimaryColor, cfg.PrimaryColor, 2.35f);
            Material gluttonyHoodMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.20f, 0.30f, 0.18f, 1f), new Color(0.28f, 0.56f, 0.14f, 1f), 0.40f);

            // Sturdy Juggernaut Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.22f, 0.60f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.22f, 0.60f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, MaterialPalette.DarkLeather, cauldronArmorMat);
            BuildArmoredLeg(rightLeg, MaterialPalette.DarkLeather, cauldronArmorMat);
            leftLeg.localScale = new Vector3(1.18f, 1.0f, 1.18f);
            rightLeg.localScale = new Vector3(1.18f, 1.0f, 1.18f);

            // Broad Juggernaut Cauldron-Armor with Toxic Emerald-Amber Glowing Maw Chest
            CreatePart("CauldronBelly", PrimitiveType.Sphere, bodyRoot, new Vector3(0f, 1.02f, 0.02f), Vector3.zero, new Vector3(0.84f, 0.78f, 0.64f), cauldronArmorMat);
            CreatePart("CauldronRimBelt", PrimitiveType.Cylinder, bodyRoot, new Vector3(0f, 0.72f, 0.02f), Vector3.zero, new Vector3(0.82f, 0.09f, 0.66f), MaterialPalette.AgedIron);
            CreatePart("MawCoreGlow", PrimitiveType.Sphere, bodyRoot, new Vector3(0f, 1.02f, 0.26f), Vector3.zero, new Vector3(0.46f, 0.32f, 0.20f), toxicEmeraldGlow, false);
            CreatePart("MawInnerFire", PrimitiveType.Sphere, bodyRoot, new Vector3(0f, 1.02f, 0.30f), Vector3.zero, new Vector3(0.28f, 0.18f, 0.16f), MaterialPalette.BrimstoneOrangeGlow, false);
            for (int t = -2; t <= 2; t++)
            {
                float tx = t * 0.095f;
                CreateMeshPart("MawUpperFang_" + (t + 2), GetConeMesh(0.032f, 0.006f, 0.12f, 4), bodyRoot, new Vector3(tx, 1.14f, 0.35f), new Vector3(180f, 0f, 0f), Vector3.one, MaterialPalette.BoneIvory);
                CreateMeshPart("MawLowerFang_" + (t + 2), GetConeMesh(0.032f, 0.006f, 0.12f, 4), bodyRoot, new Vector3(tx, 0.90f, 0.35f), Vector3.zero, Vector3.one, MaterialPalette.BoneIvory);
            }

            // Hulking Iron Cauldron Pauldrons
            CreatePart("LeftPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.54f, 1.32f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.48f, 0.36f, 0.48f), cauldronArmorMat);
            CreatePart("RightPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(0.54f, 1.32f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.48f, 0.36f, 0.48f), cauldronArmorMat);
            CreatePart("LeftPauldronBand", PrimitiveType.Cube, bodyRoot, new Vector3(-0.56f, 1.36f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.14f, 0.28f, 0.46f), MaterialPalette.AntiqueGold);
            CreatePart("RightPauldronBand", PrimitiveType.Cube, bodyRoot, new Vector3(0.56f, 1.36f, 0f), new Vector3(0f, 0f, -22f), new Vector3(0.14f, 0.28f, 0.46f), MaterialPalette.AntiqueGold);

            // Heavy Mantle Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.34f, -0.26f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("JuggernautCloak", GetCloakMesh(0.86f, 1.16f, 1.24f), cloakPivot, Vector3.zero, new Vector3(10f, 0f, 0f), Vector3.one, gluttonyHoodMat);

            // Head: Heavy Draped Hood + Glowing Toxic-Amber Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.44f, 0.04f));
            anim.HeadPivot = headPivot;
            CreatePart("ShadowFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.32f, 0.34f, 0.32f), MaterialPalette.ObsidianStone);
            CreateMeshPart("HeavyHood", GetConeMesh(0.36f, 0.07f, 0.56f, 7), headPivot, new Vector3(0f, 0.28f, -0.06f), new Vector3(-18f, 0f, 0f), Vector3.one, gluttonyHoodMat);
            CreatePart("HoodCollarRim", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.56f, 0.10f, 0.56f), MaterialPalette.AgedIron);
            CreatePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.08f, 0.16f, 0.15f), Vector3.zero, new Vector3(0.075f, 0.05f, 0.045f), toxicEmeraldGlow, false);
            CreatePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.08f, 0.16f, 0.15f), Vector3.zero, new Vector3(0.075f, 0.05f, 0.045f), MaterialPalette.BrimstoneOrangeGlow, false);

            // Left Arm: Heavy Gauntlet + Toxic Ember Vial
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.54f, 1.22f, 0.02f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftUpperArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.22f, 0.44f, 0.22f), cauldronArmorMat);
            CreatePart("LeftGauntlet", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.46f, 0.06f), new Vector3(-16f, 0f, 0f), new Vector3(0.24f, 0.24f, 0.24f), MaterialPalette.AgedIron);
            CreatePart("ToxicFlask", PrimitiveType.Sphere, leftArm, new Vector3(-0.04f, -0.58f, 0.16f), Vector3.zero, new Vector3(0.20f, 0.24f, 0.20f), toxicEmeraldGlow, false);

            // Right Arm: Blazing Brimstone Censer
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.54f, 1.22f, 0.02f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightUpperArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.22f, 0.44f, 0.22f), cauldronArmorMat);
            CreatePart("RightGauntlet", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.46f, 0.08f), new Vector3(-22f, 0f, 0f), new Vector3(0.24f, 0.24f, 0.24f), MaterialPalette.AgedIron);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.06f, -0.48f, 0.16f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("CenserPole", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.16f, 0.28f), new Vector3(64f, 0f, 0f), new Vector3(0.075f, 0.88f, 0.075f), MaterialPalette.AgedIron);
            Transform censerHead = CreatePivot("BrimstoneCenserHead", weaponPivot, new Vector3(0f, 0.42f, 0.96f));
            CreatePart("CenserBowl", PrimitiveType.Sphere, censerHead, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.46f, 0.42f), MaterialPalette.BrimstoneOrangeGlow, false);
            CreateMeshPart("CenserCageRingA", CreateDoubleSidedRingMesh(0.24f, 0.30f, 16), censerHead, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.AgedIron);
            CreateMeshPart("CenserCageRingB", CreateDoubleSidedRingMesh(0.24f, 0.30f, 16), censerHead, Vector3.zero, new Vector3(0f, 0f, 90f), Vector3.one, MaterialPalette.AntiqueGold);
            CreateMeshPart("CenserFlamePlume", GetConeMesh(0.18f, 0.01f, 0.46f, 6), censerHead, new Vector3(0f, 0.36f, 0f), Vector3.zero, Vector3.one, toxicEmeraldGlow, false);
        }

        private static void BuildLustHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material onyxMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.14f, 0.11f, 0.19f, 1f), new Color(0.45f, 0.08f, 0.28f, 1f), 0.28f);
            Material roseCloakMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.82f, 0.14f, 0.48f, 1f), cfg.PrimaryColor, 0.85f);

            // Sleek Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.15f, 0.64f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.15f, 0.64f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, onyxMat, roseCloakMat);
            BuildArmoredLeg(rightLeg, onyxMat, roseCloakMat);
            leftLeg.localScale = new Vector3(0.86f, 1.04f, 0.86f);
            rightLeg.localScale = new Vector3(0.86f, 1.04f, 0.86f);

            // Sleek Onyx & Rose-Magenta Gothic Corset Armor
            CreatePart("TorsoCore", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.04f, 0f), Vector3.zero, new Vector3(0.46f, 0.66f, 0.30f), onyxMat);
            CreatePart("RoseCorsetTrim", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.08f, 0.16f), new Vector3(0f, 0f, 45f), new Vector3(0.18f, 0.18f, 0.05f), MaterialPalette.LustMagentaGlow, false);
            CreatePart("WaistBand", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.74f, 0f), Vector3.zero, new Vector3(0.49f, 0.10f, 0.33f), MaterialPalette.AntiqueGold);
            CreateMeshPart("SleekCoatSkirt", GetConeMesh(0.46f, 0.25f, 0.60f, 8), bodyRoot, new Vector3(0f, 0.46f, -0.02f), Vector3.zero, Vector3.one, onyxMat);

            // Flared Rose-Magenta Gothic Collar & Sleek Pauldrons
            CreatePart("LeftPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.36f, 1.32f, 0f), new Vector3(0f, 0f, 24f), new Vector3(0.30f, 0.22f, 0.32f), roseCloakMat);
            CreatePart("RightPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(0.36f, 1.32f, 0f), new Vector3(0f, 0f, -24f), new Vector3(0.30f, 0.22f, 0.32f), roseCloakMat);
            CreateMeshPart("FlaredGothicCollar", GetConeMesh(0.24f, 0.44f, 0.30f, 7), bodyRoot, new Vector3(0f, 1.44f, -0.08f), new Vector3(-16f, 0f, 0f), Vector3.one, roseCloakMat);

            // Flowing Rose-Magenta & Onyx Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.36f, -0.16f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("RoseMagentaCloak", GetCloakMesh(0.64f, 1.02f, 1.30f), cloakPivot, Vector3.zero, new Vector3(9f, 0f, 0f), Vector3.one, roseCloakMat);

            // Orbiting Crimson-Magenta Whip-Chains encircling waist/shoulders
            Transform chainOrbit = CreatePivot("LustWhipChainsOrbit", bodyRoot, new Vector3(0f, 1.08f, 0f));
            CreateMeshPart("WhipChainRingA", CreateDoubleSidedRingMesh(0.68f, 0.76f, 24), chainOrbit, Vector3.zero, new Vector3(24f, 0f, 18f), Vector3.one, MaterialPalette.LustMagentaGlow, false);
            CreateMeshPart("WhipChainRingB", CreateDoubleSidedRingMesh(0.74f, 0.81f, 24), chainOrbit, Vector3.zero, new Vector3(-22f, 60f, -16f), Vector3.one, MaterialPalette.BloodGlow, false);
            for (int b = 0; b < 4; b++)
            {
                float a = b * Mathf.PI * 0.5f;
                Vector3 bp = new Vector3(Mathf.Cos(a) * 0.78f, Mathf.Sin(a) * 0.24f, Mathf.Sin(a) * 0.78f);
                CreateMeshPart("OrbitChainBarb_" + b, CreateCrystalMesh(0.06f, 0.22f, 4), chainOrbit, bp, new Vector3(45f, a * Mathf.Rad2Deg, 0f), Vector3.one, MaterialPalette.LustMagentaGlow, false);
            }
            AttachPropAnimator(chainOrbit.gameObject, 0.04f, 2.8f, 0f, 115f, 0f);

            // Head: Twin Glowing Rose Crescent Horns + Radiant Pink-Crimson Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.44f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("ShadowFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.28f, 0.32f, 0.28f), onyxMat);
            CreatePart("Diadem", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.26f, 0.01f), Vector3.zero, new Vector3(0.32f, 0.04f, 0.32f), MaterialPalette.AntiqueGold);
            CreateMeshPart("LeftRoseCrescentHorn", CreateCrescentBladeMesh(0.36f, 0.24f, 130f, 0.055f, 10), headPivot, new Vector3(-0.22f, 0.36f, 0f), new Vector3(12f, 20f, 82f), Vector3.one, MaterialPalette.LustMagentaGlow, false);
            CreateMeshPart("RightRoseCrescentHorn", CreateCrescentBladeMesh(0.36f, 0.24f, 130f, 0.055f, 10), headPivot, new Vector3(0.22f, 0.36f, 0f), new Vector3(12f, -20f, -82f), Vector3.one, MaterialPalette.LustMagentaGlow, false);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.07f, 0.16f, 0.145f), new Vector3(0f, 0f, -14f), new Vector3(0.075f, 0.038f, 0.04f), MaterialPalette.LustMagentaGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.07f, 0.16f, 0.145f), new Vector3(0f, 0f, 14f), new Vector3(0.075f, 0.038f, 0.04f), MaterialPalette.LustMagentaGlow, false);

            // Arms + Barbed Crimson Chain-Whip
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.35f, 1.24f, 0f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftUpperArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.13f, 0.42f, 0.13f), onyxMat);
            CreatePart("LeftCuff", PrimitiveType.Cylinder, leftArm, new Vector3(0f, -0.42f, 0.06f), new Vector3(-16f, 0f, 0f), new Vector3(0.16f, 0.10f, 0.16f), MaterialPalette.LustMagentaGlow, false);

            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.35f, 1.24f, 0f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightUpperArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.13f, 0.42f, 0.13f), onyxMat);
            CreatePart("RightCuff", PrimitiveType.Cylinder, rightArm, new Vector3(0f, -0.42f, 0.08f), new Vector3(-22f, 0f, 0f), new Vector3(0.16f, 0.10f, 0.16f), MaterialPalette.LustMagentaGlow, false);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.04f, -0.46f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("WhipHilt", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0f, 0.14f), new Vector3(84f, 0f, 0f), new Vector3(0.06f, 0.24f, 0.06f), MaterialPalette.AntiqueGold);
            CreateMeshPart("WhipLashCurve", CreateCrescentBladeMesh(0.76f, 0.62f, 152f, 0.055f, 12), weaponPivot, new Vector3(-0.10f, 0.12f, 0.72f), new Vector3(12f, -35f, 22f), Vector3.one, MaterialPalette.LustMagentaGlow, false);
            CreateMeshPart("WhipSpearTip", CreateCrystalMesh(0.09f, 0.34f, 5), weaponPivot, new Vector3(0.18f, 0.16f, 1.38f), new Vector3(88f, 18f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);
        }

        private static void BuildSlothHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material glacialRobeMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.18f, 0.34f, 0.48f, 1f), new Color(0.18f, 0.52f, 0.78f, 1f), 0.38f);
            Material frostDrapeMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.40f, 0.76f, 0.92f, 1f), cfg.PrimaryColor, 0.65f);

            // Draped Robe & Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.15f, 0.60f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.15f, 0.60f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, glacialRobeMat, MaterialPalette.DarkSteel);
            BuildArmoredLeg(rightLeg, glacialRobeMat, MaterialPalette.DarkSteel);

            // Tall Draped Glacial Robes
            CreateMeshPart("GlacialRobeBody", GetConeMesh(0.54f, 0.28f, 1.24f, 8), bodyRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, Vector3.one, glacialRobeMat);
            CreatePart("FrostStole", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.88f, 0.25f), new Vector3(-8f, 0f, 0f), new Vector3(0.18f, 0.86f, 0.06f), frostDrapeMat);
            CreateMeshPart("ChestFrostShard", CreateCrystalMesh(0.10f, 0.26f, 6), bodyRoot, new Vector3(0f, 1.18f, 0.24f), Vector3.zero, Vector3.one, MaterialPalette.FrostIceGlow, false);

            // Frosted Draped Shoulder Mantle + Ice Shoulder Shards
            CreatePart("LeftMantle", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.38f, 1.30f, 0f), new Vector3(0f, 0f, 14f), new Vector3(0.38f, 0.24f, 0.38f), frostDrapeMat);
            CreatePart("RightMantle", PrimitiveType.Sphere, bodyRoot, new Vector3(0.38f, 1.30f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.38f, 0.24f, 0.38f), frostDrapeMat);
            CreateMeshPart("LeftIceShoulderCrystal", CreateCrystalMesh(0.08f, 0.34f, 5), bodyRoot, new Vector3(-0.48f, 1.48f, -0.02f), new Vector3(0f, 0f, 28f), Vector3.one, MaterialPalette.FrostIceGlow, false);
            CreateMeshPart("RightIceShoulderCrystal", CreateCrystalMesh(0.08f, 0.34f, 5), bodyRoot, new Vector3(0.48f, 1.48f, -0.02f), new Vector3(0f, 0f, -28f), Vector3.one, MaterialPalette.FrostIceGlow, false);

            // Flowing Frost-Cyan Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.34f, -0.18f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("FrostCloak", GetCloakMesh(0.72f, 1.06f, 1.28f), cloakPivot, Vector3.zero, new Vector3(8f, 0f, 0f), Vector3.one, frostDrapeMat);

            // Floating Icy Crystal Halo behind shoulders
            Transform iceHaloPivot = CreatePivot("SlothIceHaloPivot", bodyRoot, new Vector3(0f, 1.48f, -0.32f));
            CreateMeshPart("IceHaloRing", CreateDoubleSidedRingMesh(0.44f, 0.54f, 8), iceHaloPivot, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.FrostIceGlow, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 0.58f, Mathf.Sin(a) * 0.58f, 0f);
                CreateMeshPart("HaloIceSpike_" + i, CreateCrystalMesh(0.065f, 0.28f, 5), iceHaloPivot, pos, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f), Vector3.one, MaterialPalette.FrostIceGlow, false);
            }
            AttachPropAnimator(iceHaloPivot.gameObject, 0.05f, 2.2f, 0f, 0f, 36f);

            // Head: Frost-Cyan Draped Hood + Pale Glacier Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.42f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("ShadowFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.30f, 0.32f, 0.30f), MaterialPalette.ObsidianStone);
            CreateMeshPart("FrostDrapedHood", GetConeMesh(0.32f, 0.04f, 0.58f, 7), headPivot, new Vector3(0f, 0.30f, -0.07f), new Vector3(-24f, 0f, 0f), Vector3.one, frostDrapeMat);
            CreatePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.072f, 0.15f, 0.145f), Vector3.zero, new Vector3(0.072f, 0.04f, 0.045f), MaterialPalette.FrostIceGlow, false);
            CreatePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.072f, 0.15f, 0.145f), Vector3.zero, new Vector3(0.072f, 0.04f, 0.045f), MaterialPalette.FrostIceGlow, false);

            // Arms + Crystal Frost Staff
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.38f, 1.22f, 0.02f));
            anim.LeftArmPivot = leftArm;
            CreateMeshPart("LeftFrostSleeve", GetConeMesh(0.15f, 0.09f, 0.48f, 6), leftArm, new Vector3(0f, -0.22f, 0.06f), new Vector3(-16f, 0f, 0f), Vector3.one, glacialRobeMat);
            CreateMeshPart("LeftSnowCrystal", CreateCrystalMesh(0.09f, 0.22f, 6), leftArm, new Vector3(-0.04f, -0.54f, 0.16f), Vector3.zero, Vector3.one, MaterialPalette.FrostIceGlow, false);

            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.38f, 1.22f, 0.02f));
            anim.RightArmPivot = rightArm;
            CreateMeshPart("RightFrostSleeve", GetConeMesh(0.15f, 0.09f, 0.48f, 6), rightArm, new Vector3(0f, -0.22f, 0.06f), new Vector3(-18f, 0f, 0f), Vector3.one, glacialRobeMat);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.05f, -0.44f, 0.16f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("FrostStaffShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.28f, 0.14f), new Vector3(20f, 0f, 0f), new Vector3(0.062f, 0.96f, 0.062f), MaterialPalette.DarkSteel);
            Transform staffHead = CreatePivot("FrostStaffHead", weaponPivot, new Vector3(0f, 1.20f, 0.46f));
            CreateMeshPart("MainFrostCrystal", CreateCrystalMesh(0.16f, 0.50f, 6), staffHead, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.FrostIceGlow, false);
            CreateMeshPart("StaffFrostRing", CreateDoubleSidedRingMesh(0.22f, 0.29f, 8), staffHead, Vector3.zero, new Vector3(26f, 0f, 18f), Vector3.one, MaterialPalette.SoulCyanGlow, false);
            AttachPropAnimator(staffHead.gameObject, 0.04f, 3.0f, 0f, 110f, 0f);
        }

        private static void BuildEnvyHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material shadowGarbMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.20f, 0.13f, 0.34f, 1f), cfg.PrimaryColor, 0.42f);
            Material emeraldTrimMat = MaterialPalette.CreateHeroTintedMaterial(cfg.AccentColor, cfg.AccentColor, 2.35f);

            // Agile Assassin Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.16f, 0.62f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.16f, 0.62f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, shadowGarbMat, MaterialPalette.ObsidianStone);
            BuildArmoredLeg(rightLeg, shadowGarbMat, MaterialPalette.ObsidianStone);

            // Phantom Assassin Vest + Emerald Rune Sigil
            CreatePart("TorsoCore", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.03f, 0f), Vector3.zero, new Vector3(0.50f, 0.64f, 0.32f), shadowGarbMat);
            CreatePart("EmeraldChestSigil", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.10f, 0.17f), new Vector3(0f, 0f, 45f), new Vector3(0.16f, 0.16f, 0.05f), emeraldTrimMat, false);
            CreatePart("AssassinBelt", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(0.54f, 0.10f, 0.35f), MaterialPalette.ObsidianStone);
            CreateMeshPart("SplitShadowSkirt", GetConeMesh(0.46f, 0.28f, 0.56f, 6), bodyRoot, new Vector3(0f, 0.46f, -0.02f), Vector3.zero, Vector3.one, shadowGarbMat);

            // Jagged Shadow Shoulder Blades jutting sharply upward and outward
            CreatePart("LeftPauldronBase", PrimitiveType.Cube, bodyRoot, new Vector3(-0.38f, 1.30f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.28f, 0.18f, 0.34f), MaterialPalette.ObsidianStone);
            CreatePart("RightPauldronBase", PrimitiveType.Cube, bodyRoot, new Vector3(0.38f, 1.30f, 0f), new Vector3(0f, 0f, -22f), new Vector3(0.28f, 0.18f, 0.34f), MaterialPalette.ObsidianStone);
            CreateMeshPart("LeftShadowBlade", GetConeMesh(0.12f, 0.01f, 0.62f, 4), bodyRoot, new Vector3(-0.56f, 1.54f, -0.08f), new Vector3(-22f, 0f, 42f), Vector3.one, shadowGarbMat);
            CreateMeshPart("RightShadowBlade", GetConeMesh(0.12f, 0.01f, 0.62f, 4), bodyRoot, new Vector3(0.56f, 1.54f, -0.08f), new Vector3(-22f, 0f, -42f), Vector3.one, shadowGarbMat);
            CreateMeshPart("LeftEmeraldEdge", GetConeMesh(0.06f, 0.008f, 0.54f, 4), bodyRoot, new Vector3(-0.58f, 1.56f, -0.05f), new Vector3(-22f, 0f, 42f), Vector3.one, emeraldTrimMat, false);
            CreateMeshPart("RightEmeraldEdge", GetConeMesh(0.06f, 0.008f, 0.54f, 4), bodyRoot, new Vector3(0.58f, 1.56f, -0.05f), new Vector3(-22f, 0f, -42f), Vector3.one, emeraldTrimMat, false);

            // Twin Floating Emerald Mimic-Orbs orbiting shoulders!
            Transform mimicOrbsPivot = CreatePivot("EnvyMimicOrbsPivot", bodyRoot, new Vector3(0f, 1.56f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "Left" : "Right";
                Transform orbHolder = CreatePivot(tag + "MimicOrbHolder", mimicOrbsPivot, new Vector3(side * 0.72f, 0.06f, -0.04f));
                CreateMeshPart(tag + "MimicCore", CreateCrystalMesh(0.13f, 0.30f, 6), orbHolder, Vector3.zero, Vector3.zero, Vector3.one, emeraldTrimMat, false);
                CreateMeshPart(tag + "MimicRing", CreateDoubleSidedRingMesh(0.17f, 0.23f, 14), orbHolder, Vector3.zero, new Vector3(36f, 0f, side * 24f), Vector3.one, MaterialPalette.AbyssVioletGlow, false);
            }
            AttachPropAnimator(mimicOrbsPivot.gameObject, 0.07f, 3.4f, 0f, 125f, 0f);

            // Split Emerald-Violet Shadow Cloak
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.34f, -0.17f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("AssassinCloak", GetCloakMesh(0.66f, 0.96f, 1.24f), cloakPivot, Vector3.zero, new Vector3(11f, 0f, 0f), Vector3.one, shadowGarbMat);

            // Head: Emerald-Violet Phantom Assassin Cowl + Piercing Emerald Eyes
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.43f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("ShadowFace", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.28f, 0.31f, 0.28f), MaterialPalette.ObsidianStone);
            CreateMeshPart("AssassinCowl", GetConeMesh(0.30f, 0.03f, 0.56f, 6), headPivot, new Vector3(0f, 0.28f, -0.08f), new Vector3(-28f, 0f, 0f), Vector3.one, shadowGarbMat);
            CreatePart("CowlTrimBand", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.26f, 0.12f), Vector3.zero, new Vector3(0.26f, 0.045f, 0.08f), emeraldTrimMat, false);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.07f, 0.15f, 0.145f), new Vector3(0f, 0f, -18f), new Vector3(0.085f, 0.036f, 0.04f), emeraldTrimMat, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.07f, 0.15f, 0.145f), new Vector3(0f, 0f, 18f), new Vector3(0.085f, 0.036f, 0.04f), emeraldTrimMat, false);

            // Twin Phantom Shadow Blades
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.37f, 1.23f, 0f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftUpperArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.14f, 0.42f, 0.14f), shadowGarbMat);
            CreateMeshPart("LeftShadowDagger", CreateCrescentBladeMesh(0.48f, 0.30f, 115f, 0.05f, 10), leftArm, new Vector3(-0.05f, -0.46f, 0.28f), new Vector3(0f, -55f, 75f), Vector3.one, emeraldTrimMat, false);

            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.37f, 1.23f, 0f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightUpperArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.14f, 0.42f, 0.14f), shadowGarbMat);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.04f, -0.46f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("DaggerHilt", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0f, 0.10f), new Vector3(84f, 0f, 0f), new Vector3(0.055f, 0.22f, 0.055f), MaterialPalette.AbyssVioletGlow, false);
            CreateMeshPart("RightShadowBladeWeapon", CreateCrescentBladeMesh(0.58f, 0.36f, 130f, 0.055f, 10), weaponPivot, new Vector3(0.04f, 0.04f, 0.42f), new Vector3(0f, 55f, -72f), Vector3.one, emeraldTrimMat, false);
        }

        private static void BuildPrideHero(Transform bodyRoot, ProceduralAnimator anim, SinHeroConfig cfg)
        {
            Material ivoryPlateMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.95f, 0.93f, 0.87f, 1f), new Color(1.00f, 0.92f, 0.68f, 1f), 0.35f);
            Material imperialCapeMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.94f, 0.86f, 0.62f, 1f), cfg.PrimaryColor, 0.55f);

            // Imperial White-Gold Paladin Legs
            Transform leftLeg = CreatePivot("LeftLegPivot", bodyRoot, new Vector3(-0.17f, 0.63f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", bodyRoot, new Vector3(0.17f, 0.63f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, ivoryPlateMat, MaterialPalette.GoldChestTrim);
            BuildArmoredLeg(rightLeg, ivoryPlateMat, MaterialPalette.GoldChestTrim);

            // Gleaming Imperial White-Gold Paladin Breastplate
            CreatePart("TorsoCore", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.04f, 0f), Vector3.zero, new Vector3(0.58f, 0.68f, 0.36f), ivoryPlateMat);
            CreatePart("GoldChestCrossV", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.10f, 0.20f), Vector3.zero, new Vector3(0.10f, 0.46f, 0.05f), MaterialPalette.HolyGoldGlow, false);
            CreatePart("GoldChestCrossH", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 1.18f, 0.20f), Vector3.zero, new Vector3(0.34f, 0.09f, 0.05f), MaterialPalette.HolyGoldGlow, false);
            CreatePart("BeltGold", PrimitiveType.Cube, bodyRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(0.62f, 0.12f, 0.39f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("PaladinTabardSkirt", GetConeMesh(0.52f, 0.32f, 0.62f, 8), bodyRoot, new Vector3(0f, 0.46f, -0.02f), Vector3.zero, Vector3.one, ivoryPlateMat);

            // Winged Imperial White-Gold Pauldrons
            CreatePart("LeftPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(-0.44f, 1.34f, 0f), new Vector3(0f, 0f, 16f), new Vector3(0.42f, 0.28f, 0.42f), MaterialPalette.GoldChestTrim);
            CreatePart("RightPauldron", PrimitiveType.Sphere, bodyRoot, new Vector3(0.44f, 1.34f, 0f), new Vector3(0f, 0f, -16f), new Vector3(0.42f, 0.28f, 0.42f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("LeftPauldronWing", GetGargoyleWingMesh(), bodyRoot, new Vector3(-0.46f, 1.38f, -0.04f), new Vector3(0f, -28f, 12f), new Vector3(-0.36f, 0.36f, 0.36f), ivoryPlateMat);
            CreateMeshPart("RightPauldronWing", GetGargoyleWingMesh(), bodyRoot, new Vector3(0.46f, 1.38f, -0.04f), new Vector3(0f, 28f, -12f), new Vector3(0.36f, 0.36f, 0.36f), ivoryPlateMat);

            // Imperial White-Gold Paladin Mantle
            Transform cloakPivot = CreatePivot("CloakPivot", bodyRoot, new Vector3(0f, 1.36f, -0.19f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("ImperialMantle", GetCloakMesh(0.78f, 1.16f, 1.34f), cloakPivot, Vector3.zero, new Vector3(9f, 0f, 0f), Vector3.one, imperialCapeMat);
            CreatePart("MantleGoldBar", PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.02f, -0.04f), Vector3.zero, new Vector3(0.46f, 0.09f, 0.06f), MaterialPalette.GoldChestTrim);

            // Head: Regal Ivory-Gold Helm + Blinding Gold Eyes + Towering Radiant Golden Sun-Halo Crown behind head!
            Transform headPivot = CreatePivot("HeadPivot", bodyRoot, new Vector3(0f, 1.46f, 0.02f));
            anim.HeadPivot = headPivot;
            CreatePart("PaladinHelm", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.32f, 0.35f, 0.33f), ivoryPlateMat);
            CreatePart("PaladinCrest", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.26f, 0.17f), Vector3.zero, new Vector3(0.06f, 0.34f, 0.05f), MaterialPalette.GoldChestTrim);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.08f, 0.17f, 0.175f), Vector3.zero, new Vector3(0.085f, 0.048f, 0.04f), MaterialPalette.HolyGoldGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.08f, 0.17f, 0.175f), Vector3.zero, new Vector3(0.085f, 0.048f, 0.04f), MaterialPalette.HolyGoldGlow, false);

            // Towering Radiant Golden Sun-Halo Crown behind head
            Transform sunHaloPivot = CreatePivot("PrideSunHaloPivot", headPivot, new Vector3(0f, 0.32f, -0.22f));
            CreateMeshPart("SunHaloOuter", CreateDoubleSidedRingMesh(0.42f, 0.54f, 24), sunHaloPivot, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            CreateMeshPart("SunHaloInner", CreateDoubleSidedRingMesh(0.24f, 0.30f, 20), sunHaloPivot, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.GoldChestTrim, false);
            for (int r = 0; r < 8; r++)
            {
                float a = r * Mathf.PI * 2f / 8f;
                float rayLen = (r % 2 == 0) ? 0.42f : 0.26f;
                float dist = 0.54f + rayLen * 0.45f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * dist, Mathf.Sin(a) * dist, 0f);
                CreateMeshPart("SunRay_" + r, GetConeMesh(0.05f, 0.008f, rayLen, 4), sunHaloPivot, pos, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            }
            AttachPropAnimator(sunHaloPivot.gameObject, 0.02f, 2.5f, 0f, 0f, 28f);

            // Left Arm: Radiant Paladin Buckler-Sigil
            Transform leftArm = CreatePivot("LeftArmPivot", bodyRoot, new Vector3(-0.42f, 1.25f, 0f));
            anim.LeftArmPivot = leftArm;
            CreatePart("LeftUpperArm", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.42f, 0.16f), ivoryPlateMat);
            CreatePart("LeftGauntlet", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.44f, 0.06f), new Vector3(-18f, 0f, 0f), new Vector3(0.17f, 0.22f, 0.17f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("RadiantSigil", CreateDoubleSidedRingMesh(0.14f, 0.24f, 16), leftArm, new Vector3(-0.12f, -0.44f, 0.12f), new Vector3(0f, 0f, 90f), Vector3.one, MaterialPalette.HolyGoldGlow, false);

            // Right Arm: Cathedral Lightning Halberd
            Transform rightArm = CreatePivot("RightArmPivot", bodyRoot, new Vector3(0.42f, 1.25f, 0f));
            anim.RightArmPivot = rightArm;
            CreatePart("RightUpperArm", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.42f, 0.16f), ivoryPlateMat);
            CreatePart("RightGauntlet", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.44f, 0.08f), new Vector3(-24f, 0f, 0f), new Vector3(0.17f, 0.22f, 0.17f), MaterialPalette.GoldChestTrim);

            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.05f, -0.48f, 0.14f));
            anim.WeaponPivot = weaponPivot;
            CreatePart("HalberdShaft", PrimitiveType.Cylinder, weaponPivot, new Vector3(0f, 0.22f, 0.24f), new Vector3(64f, 0f, 0f), new Vector3(0.068f, 1.06f, 0.068f), ivoryPlateMat);
            CreatePart("HalberdGuard", PrimitiveType.Cube, weaponPivot, new Vector3(0f, 0.56f, 0.98f), new Vector3(64f, 0f, 0f), new Vector3(0.36f, 0.12f, 0.12f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("LightningSpearTip", GetConeMesh(0.095f, 0.01f, 0.54f, 4), weaponPivot, new Vector3(0f, 0.78f, 1.42f), new Vector3(64f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            CreateMeshPart("LightningAxeBlade", CreateCrescentBladeMesh(0.66f, 0.38f, 148f, 0.065f, 12), weaponPivot, new Vector3(-0.16f, 0.62f, 1.08f), new Vector3(0f, -45f, 16f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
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
                case EnemyType.BossVaelor:
                    return CreateBossVaelorVisual(parent);
                case EnemyType.BossEclipse:
                    return CreateBossEclipseVisual(parent);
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

        private static GameObject CreateBossVaelorVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("BossVaelor_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.BossArchon;

            Material bronzePlateMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.46f, 0.30f, 0.16f, 1f), new Color(0.95f, 0.48f, 0.12f, 1f), 0.45f);
            Material ashMantleMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.32f, 0.16f, 0.12f, 1f), MaterialPalette.BrimstoneOrangeColor, 0.68f);

            // Ground Shadow + Golden-Ash Furnace Aura Ring
            CreateGroundDecal("ShadowDecal", root.transform, 3.85f, 0.025f, MaterialPalette.ShadowDecal);
            Material vaelorAuraMat = GetCachedTransparentTexturedMaterial(
                "BossVaelorAuraRing",
                new Color(1.85f, 0.95f, 0.22f, 0.88f),
                MaterialPalette.GetRuneRingTexture(),
                true,
                2998);
            CreateGroundDecal("BossAuraRing", root.transform, 4.10f, 0.045f, vaelorAuraMat);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            // Towering 2.5x Golden-Ash War Archon Frame
            Transform archonFrame = CreatePivot("ArchonFrame", bodyRoot, Vector3.zero);
            archonFrame.localScale = Vector3.one * 2.50f;

            // Armored Legs & Ashen War Skirt
            Transform leftLeg = CreatePivot("LeftLegPivot", archonFrame, new Vector3(-0.22f, 0.68f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", archonFrame, new Vector3(0.22f, 0.68f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, bronzePlateMat, MaterialPalette.GoldChestTrim);
            BuildArmoredLeg(rightLeg, bronzePlateMat, MaterialPalette.GoldChestTrim);
            CreateMeshPart("VaelorWarSkirt", GetConeMesh(0.58f, 0.36f, 0.72f, 8), archonFrame, new Vector3(0f, 0.48f, -0.02f), Vector3.zero, Vector3.one, ashMantleMat);

            // Blazing Amber-Gold Furnace Ribcage Torso
            CreatePart("FurnaceTorso", PrimitiveType.Cube, archonFrame, new Vector3(0f, 1.08f, 0f), Vector3.zero, new Vector3(0.74f, 0.78f, 0.46f), bronzePlateMat);
            CreatePart("FurnaceCoreAmber", PrimitiveType.Sphere, archonFrame, new Vector3(0f, 1.12f, 0.20f), Vector3.zero, new Vector3(0.46f, 0.50f, 0.24f), MaterialPalette.BrimstoneOrangeGlow, false);
            CreateMeshPart("FurnaceHeartGold", CreateCrystalMesh(0.15f, 0.42f, 6), archonFrame, new Vector3(0f, 1.12f, 0.26f), Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
            for (int r = 0; r < 4; r++)
            {
                float ry = 0.94f + r * 0.11f;
                float rw = 0.52f + (r % 2) * 0.08f;
                CreatePart("FurnaceRib_" + r, PrimitiveType.Cube, archonFrame, new Vector3(0f, ry, 0.27f), Vector3.zero, new Vector3(rw, 0.052f, 0.06f), MaterialPalette.GoldChestTrim);
            }
            CreatePart("BeltGold", PrimitiveType.Cube, archonFrame, new Vector3(0f, 0.74f, 0f), Vector3.zero, new Vector3(0.74f, 0.13f, 0.48f), MaterialPalette.GoldChestTrim);

            // Winged Bronze Pauldrons
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "Left" : "Right";
                CreatePart(tag + "BronzePauldron", PrimitiveType.Sphere, archonFrame, new Vector3(side * 0.56f, 1.44f, 0f), new Vector3(0f, 0f, -side * 16f), new Vector3(0.50f, 0.36f, 0.52f), bronzePlateMat);
                CreatePart(tag + "BronzeTrim", PrimitiveType.Cube, archonFrame, new Vector3(side * 0.62f, 1.46f, 0f), new Vector3(0f, 0f, -side * 22f), new Vector3(0.16f, 0.28f, 0.50f), MaterialPalette.GoldChestTrim);
                CreateMeshPart(tag + "PauldronWing", GetGargoyleWingMesh(), archonFrame, new Vector3(side * 0.56f, 1.54f, -0.08f), new Vector3(12f, side * 24f, -side * 14f), new Vector3(side * 0.68f, 0.68f, 0.68f), MaterialPalette.AntiqueGold);
            }

            // Billowing Golden-Ash War Mantle
            Transform cloakPivot = CreatePivot("CloakPivot", archonFrame, new Vector3(0f, 1.44f, -0.24f));
            anim.CloakOrWingsPivot = cloakPivot;
            CreateMeshPart("VaelorMantle", GetCloakMesh(0.90f, 1.32f, 1.48f), cloakPivot, Vector3.zero, new Vector3(10f, 0f, 0f), Vector3.one, ashMantleMat);
            CreatePart("MantleBronzeBar", PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.02f, -0.05f), Vector3.zero, new Vector3(0.84f, 0.10f, 0.08f), MaterialPalette.GoldChestTrim);

            // Spiked Solar Helm
            Transform headPivot = CreatePivot("HeadPivot", archonFrame, new Vector3(0f, 1.52f, 0.04f));
            anim.HeadPivot = headPivot;
            CreatePart("SolarHelm", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(0.35f, 0.39f, 0.36f), bronzePlateMat);
            CreatePart("SolarVisorBar", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.20f, 0.185f), Vector3.zero, new Vector3(0.28f, 0.07f, 0.05f), MaterialPalette.HolyGoldGlow, false);
            for (int s = 0; s < 7; s++)
            {
                float angleDeg = Mathf.Lerp(-72f, 72f, s / 6f);
                float rad = angleDeg * Mathf.Deg2Rad;
                float spikeLen = (s == 3) ? 0.52f : ((s % 2 == 0) ? 0.36f : 0.44f);
                Vector3 pos = new Vector3(Mathf.Sin(rad) * 0.26f, 0.34f + Mathf.Cos(rad) * 0.22f, -0.04f);
                Material spikeMat = (s % 2 == 0) ? MaterialPalette.HolyGoldGlow : MaterialPalette.BrimstoneOrangeGlow;
                CreateMeshPart("SolarSpike_" + s, GetConeMesh(0.055f, 0.008f, spikeLen, 4), headPivot, pos, new Vector3(-12f, 0f, -angleDeg), Vector3.one, spikeMat, false);
            }

            // Arms + Twin Ash-Forged Great-Axes
            Transform leftArm = CreatePivot("LeftArmPivot", archonFrame, new Vector3(-0.56f, 1.34f, 0.02f));
            Transform rightArm = CreatePivot("RightArmPivot", archonFrame, new Vector3(0.56f, 1.34f, 0.02f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreatePart("LeftArmArmor", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.26f, 0.04f), Vector3.zero, new Vector3(0.22f, 0.54f, 0.22f), bronzePlateMat);
            CreatePart("LeftArmCuff", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.48f, 0.06f), Vector3.zero, new Vector3(0.25f, 0.16f, 0.25f), MaterialPalette.GoldChestTrim);
            Transform leftAxePivot = CreatePivot("LeftGreatAxe", leftArm, new Vector3(-0.06f, -0.50f, 0.16f));
            BuildAshGreatAxe(leftAxePivot, -1f);

            CreatePart("RightArmArmor", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.26f, 0.04f), Vector3.zero, new Vector3(0.22f, 0.54f, 0.22f), bronzePlateMat);
            CreatePart("RightArmCuff", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.48f, 0.06f), Vector3.zero, new Vector3(0.25f, 0.16f, 0.25f), MaterialPalette.GoldChestTrim);
            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.06f, -0.50f, 0.16f));
            anim.WeaponPivot = weaponPivot;
            BuildAshGreatAxe(weaponPivot, 1f);

            anim.CacheRenderers();
            return root;
        }

        private static void BuildAshGreatAxe(Transform axePivot, float sideSign)
        {
            CreatePart("AxeShaft", PrimitiveType.Cylinder, axePivot, new Vector3(0f, 0.18f, 0.26f), new Vector3(68f, 0f, 0f), new Vector3(0.082f, 1.05f, 0.082f), MaterialPalette.ObsidianStone);
            CreatePart("AxeCollar", PrimitiveType.Cube, axePivot, new Vector3(0f, 0.52f, 1.04f), new Vector3(68f, 0f, 0f), new Vector3(0.24f, 0.22f, 0.24f), MaterialPalette.GoldChestTrim);
            CreateMeshPart("AxeBladeOuter", CreateCrescentBladeMesh(0.76f, 0.38f, 148f, 0.09f, 12), axePivot, new Vector3(sideSign * 0.16f, 0.56f, 1.08f), new Vector3(0f, sideSign * 42f, -sideSign * 16f), Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
            CreateMeshPart("AxeBladeInner", CreateCrescentBladeMesh(0.60f, 0.34f, 134f, 0.08f, 10), axePivot, new Vector3(-sideSign * 0.14f, 0.56f, 1.08f), new Vector3(0f, -sideSign * 138f, sideSign * 16f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
        }

        private static GameObject CreateBossEclipseVisual(Transform parent)
        {
            GameObject root = CreateVisualRoot("BossEclipse_Visual", parent);
            ProceduralAnimator anim = root.AddComponent<ProceduralAnimator>();
            anim.Style = ProceduralAnimStyle.BossArchon;

            Material eclipseArmorMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.14f, 0.10f, 0.24f, 1f), MaterialPalette.PortalVioletColor, 0.62f);
            Material eclipseWingMat = MaterialPalette.CreateHeroTintedMaterial(new Color(0.18f, 0.09f, 0.30f, 1f), MaterialPalette.AbyssVioletColor, 0.85f);

            // Colossal Ground Shadow + Swirling Violet-Gold Eclipse Aura Ring
            CreateGroundDecal("ShadowDecal", root.transform, 4.40f, 0.025f, MaterialPalette.ShadowDecal);
            Material eclipseAuraMat = GetCachedTransparentTexturedMaterial(
                "BossEclipseAuraRing",
                new Color(1.48f, 0.52f, 2.05f, 0.90f),
                MaterialPalette.GetSanctumFloorDecalTexture(),
                true,
                2998);
            CreateGroundDecal("BossAuraRing", root.transform, 4.90f, 0.048f, eclipseAuraMat);

            Transform bodyRoot = CreatePivot("BodyRoot", root.transform, Vector3.zero);
            anim.BodyRoot = bodyRoot;

            // Colossal 2.8x Eclipse Sovereign Frame
            Transform archonFrame = CreatePivot("ArchonFrame", bodyRoot, Vector3.zero);
            archonFrame.localScale = Vector3.one * 2.80f;

            // Armored Overlord Legs & Sovereign Skirt
            Transform leftLeg = CreatePivot("LeftLegPivot", archonFrame, new Vector3(-0.22f, 0.68f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", archonFrame, new Vector3(0.22f, 0.68f, 0f));
            anim.LeftLegPivot = leftLeg;
            anim.RightLegPivot = rightLeg;
            BuildArmoredLeg(leftLeg, eclipseArmorMat, MaterialPalette.GoldChestTrim);
            BuildArmoredLeg(rightLeg, eclipseArmorMat, MaterialPalette.GoldChestTrim);
            CreateMeshPart("EclipseWarSkirt", GetConeMesh(0.60f, 0.36f, 0.76f, 8), archonFrame, new Vector3(0f, 0.48f, -0.02f), Vector3.zero, Vector3.one, eclipseWingMat);

            // Obsidian-Violet Sovereign Torso with Eclipse Core
            CreatePart("SovereignTorso", PrimitiveType.Cube, archonFrame, new Vector3(0f, 1.08f, 0f), Vector3.zero, new Vector3(0.74f, 0.78f, 0.46f), eclipseArmorMat);
            CreatePart("EclipseCoreVoid", PrimitiveType.Sphere, archonFrame, new Vector3(0f, 1.12f, 0.22f), Vector3.zero, new Vector3(0.32f, 0.32f, 0.18f), MaterialPalette.ObsidianStone);
            CreateMeshPart("EclipseCoreRing", CreateDoubleSidedRingMesh(0.15f, 0.24f, 20), archonFrame, new Vector3(0f, 1.12f, 0.26f), new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            CreateMeshPart("EclipseCoreCorona", CreateDoubleSidedRingMesh(0.24f, 0.32f, 20), archonFrame, new Vector3(0f, 1.12f, 0.25f), new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.PortalVioletGlow, false);
            CreatePart("BeltGold", PrimitiveType.Cube, archonFrame, new Vector3(0f, 0.74f, 0f), Vector3.zero, new Vector3(0.74f, 0.13f, 0.48f), MaterialPalette.GoldChestTrim);

            // Spiked Sovereign Pauldrons
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "Left" : "Right";
                CreatePart(tag + "EclipsePauldron", PrimitiveType.Sphere, archonFrame, new Vector3(side * 0.56f, 1.44f, 0f), new Vector3(0f, 0f, -side * 18f), new Vector3(0.50f, 0.38f, 0.52f), eclipseArmorMat);
                CreateMeshPart(tag + "EclipsePauldronSpike", GetConeMesh(0.085f, 0.01f, 0.52f, 5), archonFrame, new Vector3(side * 0.68f, 1.72f, -0.02f), new Vector3(-12f, 0f, -side * 34f), Vector3.one, MaterialPalette.PortalVioletGlow, false);
            }

            // Massive Obsidian-Violet Overlord Wings + Cloak (CloakOrWingsPivot)
            Transform wingsPivot = CreatePivot("CloakWingsPivot", archonFrame, new Vector3(0f, 1.42f, -0.24f));
            anim.CloakOrWingsPivot = wingsPivot;
            Mesh wingMesh = GetGargoyleWingMesh();
            CreateMeshPart("LeftSovereignWing", wingMesh, wingsPivot, new Vector3(-0.22f, 0.06f, 0f), new Vector3(8f, -24f, 12f), new Vector3(-1.45f, 1.45f, 1.25f), eclipseWingMat);
            CreateMeshPart("RightSovereignWing", wingMesh, wingsPivot, new Vector3(0.22f, 0.06f, 0f), new Vector3(8f, 24f, -12f), new Vector3(1.45f, 1.45f, 1.25f), eclipseWingMat);
            CreateMeshPart("LeftWingGlowVein", wingMesh, wingsPivot, new Vector3(-0.22f, 0.06f, 0.03f), new Vector3(8f, -24f, 12f), new Vector3(-1.18f, 1.18f, 0.90f), MaterialPalette.PortalVioletGlow, false);
            CreateMeshPart("RightWingGlowVein", wingMesh, wingsPivot, new Vector3(0.22f, 0.06f, 0.03f), new Vector3(8f, 24f, -12f), new Vector3(1.18f, 1.18f, 0.90f), MaterialPalette.PortalVioletGlow, false);
            CreateMeshPart("SovereignCloak", GetCloakMesh(0.84f, 1.28f, 1.48f), wingsPivot, Vector3.zero, new Vector3(12f, 0f, 0f), Vector3.one, eclipseArmorMat);

            // Giant Glowing Eclipse Halo Ring behind back
            Transform eclipseHalo = CreatePivot("EclipseBackHaloPivot", archonFrame, new Vector3(0f, 1.56f, -0.44f));
            CreateMeshPart("EclipseOuterRing", CreateDoubleSidedRingMesh(0.82f, 0.98f, 32), eclipseHalo, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.PortalVioletGlow, false);
            CreateMeshPart("EclipseInnerGoldRing", CreateDoubleSidedRingMesh(0.68f, 0.78f, 28), eclipseHalo, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            for (int r = 0; r < 8; r++)
            {
                float a = r * Mathf.PI * 2f / 8f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 1.06f, Mathf.Sin(a) * 1.06f, 0f);
                CreateMeshPart("EclipseHaloRay_" + r, GetConeMesh(0.06f, 0.01f, 0.34f, 4), eclipseHalo, pos, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f), Vector3.one, (r % 2 == 0) ? MaterialPalette.HolyGoldGlow : MaterialPalette.PortalVioletGlow, false);
            }
            AttachPropAnimator(eclipseHalo.gameObject, 0.03f, 1.8f, 0f, 0f, 24f);

            // Sovereign Horned Helm + 7 Floating Sin-Colored Orbiting Crown Gems!
            Transform headPivot = CreatePivot("HeadPivot", archonFrame, new Vector3(0f, 1.52f, 0.04f));
            anim.HeadPivot = headPivot;
            CreatePart("SovereignHelm", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(0.35f, 0.40f, 0.36f), eclipseArmorMat);
            CreatePart("SovereignCrest", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.24f, 0.18f), Vector3.zero, new Vector3(0.08f, 0.36f, 0.06f), MaterialPalette.GoldChestTrim);
            CreatePart("LeftEye", PrimitiveType.Cube, headPivot, new Vector3(-0.085f, 0.21f, 0.19f), new Vector3(0f, 0f, -14f), new Vector3(0.095f, 0.045f, 0.04f), MaterialPalette.PortalVioletGlow, false);
            CreatePart("RightEye", PrimitiveType.Cube, headPivot, new Vector3(0.085f, 0.21f, 0.19f), new Vector3(0f, 0f, 14f), new Vector3(0.095f, 0.045f, 0.04f), MaterialPalette.PortalVioletGlow, false);
            CreateMeshPart("LeftSovereignHorn", GetConeMesh(0.075f, 0.01f, 0.48f, 5), headPivot, new Vector3(-0.22f, 0.44f, -0.02f), new Vector3(-14f, 0f, 34f), Vector3.one, MaterialPalette.GoldChestTrim);
            CreateMeshPart("RightSovereignHorn", GetConeMesh(0.075f, 0.01f, 0.48f, 5), headPivot, new Vector3(0.22f, 0.44f, -0.02f), new Vector3(-14f, 0f, -34f), Vector3.one, MaterialPalette.GoldChestTrim);

            Transform sinCrownPivot = CreatePivot("SevenSinsCrownGems", headPivot, new Vector3(0f, 0.62f, 0f));
            Material[] sevenSinGemMats = new Material[]
            {
                MaterialPalette.BloodGlow,           // Wrath
                MaterialPalette.GoldChestTrim,       // Greed
                MaterialPalette.HealGreenGlow,       // Gluttony
                MaterialPalette.LustMagentaGlow,     // Lust
                MaterialPalette.FrostIceGlow,        // Sloth
                MaterialPalette.ShrineTealGlow,      // Envy
                MaterialPalette.HolyGoldGlow         // Pride
            };
            CreateMeshPart("SinCrownRing", CreateDoubleSidedRingMesh(0.32f, 0.38f, 21), sinCrownPivot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.GoldChestTrim);
            for (int g = 0; g < 7; g++)
            {
                float a = g * Mathf.PI * 2f / 7f;
                Vector3 gPos = new Vector3(Mathf.Cos(a) * 0.42f, 0.08f, Mathf.Sin(a) * 0.42f);
                CreateMeshPart("SinCrownGem_" + g, CreateCrystalMesh(0.085f, 0.26f, 6), sinCrownPivot, gPos, Vector3.zero, Vector3.one, sevenSinGemMats[g], false);
            }
            AttachPropAnimator(sinCrownPivot.gameObject, 0.05f, 2.8f, 0f, 75f, 0f);

            // Arms + Titanic Twin Eclipse Blades
            Transform leftArm = CreatePivot("LeftArmPivot", archonFrame, new Vector3(-0.56f, 1.34f, 0.02f));
            Transform rightArm = CreatePivot("RightArmPivot", archonFrame, new Vector3(0.56f, 1.34f, 0.02f));
            anim.LeftArmPivot = leftArm;
            anim.RightArmPivot = rightArm;

            CreatePart("LeftArmArmor", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.26f, 0.04f), Vector3.zero, new Vector3(0.22f, 0.54f, 0.22f), eclipseArmorMat);
            CreatePart("LeftArmCuff", PrimitiveType.Cube, leftArm, new Vector3(0f, -0.48f, 0.06f), Vector3.zero, new Vector3(0.25f, 0.16f, 0.25f), MaterialPalette.GoldChestTrim);
            Transform leftBladePivot = CreatePivot("LeftEclipseBlade", leftArm, new Vector3(-0.06f, -0.50f, 0.16f));
            BuildEclipseGreatBlade(leftBladePivot, -1f);

            CreatePart("RightArmArmor", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.26f, 0.04f), Vector3.zero, new Vector3(0.22f, 0.54f, 0.22f), eclipseArmorMat);
            CreatePart("RightArmCuff", PrimitiveType.Cube, rightArm, new Vector3(0f, -0.48f, 0.06f), Vector3.zero, new Vector3(0.25f, 0.16f, 0.25f), MaterialPalette.GoldChestTrim);
            Transform weaponPivot = CreatePivot("WeaponPivot", rightArm, new Vector3(0.06f, -0.50f, 0.16f));
            anim.WeaponPivot = weaponPivot;
            BuildEclipseGreatBlade(weaponPivot, 1f);

            anim.CacheRenderers();
            return root;
        }

        private static void BuildEclipseGreatBlade(Transform bladePivot, float sideSign)
        {
            CreatePart("BladeHilt", PrimitiveType.Cylinder, bladePivot, new Vector3(0f, 0f, 0.18f), new Vector3(76f, 0f, 0f), new Vector3(0.08f, 0.34f, 0.08f), MaterialPalette.ObsidianStone);
            CreatePart("BladeCrossguard", PrimitiveType.Cube, bladePivot, new Vector3(0f, 0.10f, 0.48f), new Vector3(76f, 0f, 0f), new Vector3(0.46f, 0.12f, 0.12f), MaterialPalette.GoldChestTrim);
            CreatePart("BladeSpine", PrimitiveType.Cube, bladePivot, new Vector3(0f, 0.26f, 1.18f), new Vector3(-14f, 0f, 0f), new Vector3(0.07f, 0.16f, 1.38f), MaterialPalette.ObsidianStone);
            CreateMeshPart("BladeEclipseEdge", CreateCrescentBladeMesh(1.12f, 0.72f, 132f, 0.07f, 14), bladePivot, new Vector3(sideSign * 0.18f, 0.28f, 1.14f), new Vector3(0f, sideSign * 65f, -sideSign * 78f), Vector3.one, MaterialPalette.PortalVioletGlow, false);
            CreateMeshPart("BladeTipSpear", GetConeMesh(0.11f, 0.01f, 0.58f, 4), bladePivot, new Vector3(0f, 0.44f, 1.96f), new Vector3(76f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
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

        public static GameObject CreateBloodChainVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("BloodChain_Visual", parent);

            // Glowing magenta-crimson barbed hook spearhead pointing along +Z
            CreateMeshPart("ChainSpearhead", CreateCrystalMesh(0.16f, 0.88f, 5), root.transform, new Vector3(0f, 0f, 0.12f), new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.LustMagentaGlow, false);
            CreateMeshPart("LeftHookBarb", GetConeMesh(0.068f, 0.008f, 0.44f, 4), root.transform, new Vector3(-0.18f, 0f, -0.04f), new Vector3(-126f, 34f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("RightHookBarb", GetConeMesh(0.068f, 0.008f, 0.44f, 4), root.transform, new Vector3(0.18f, 0f, -0.04f), new Vector3(-126f, -34f, 0f), Vector3.one, MaterialPalette.BloodGlow, false);
            CreateMeshPart("TailChainLink", CreateDoubleSidedRingMesh(0.11f, 0.17f, 14), root.transform, new Vector3(0f, 0f, -0.34f), new Vector3(0f, 0f, 90f), Vector3.one, MaterialPalette.GoldChestTrim, false);
            CreatePart("CoreSpark", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0.16f), Vector3.zero, new Vector3(0.15f, 0.15f, 0.30f), MaterialPalette.HolyGoldGlow, false);

            return root;
        }

        public static GameObject CreateFrostMireVisual(float radius, Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("FrostMire_Visual", parent);
            float r = Mathf.Max(0.5f, radius);

            // Translucent ice-cyan octagonal rune disk on ground
            Material frostDiscMat = GetCachedTransparentTexturedMaterial(
                "FrostMire_OctagonDisc",
                new Color(0.56f, 1.38f, 1.75f, 0.48f),
                MaterialPalette.GetRadialGlowTexture(),
                true,
                3001);
            CreateMeshPart("FrostOctagonSlab", GetConeMesh(r * 0.96f, r * 0.92f, 0.04f, 8), root.transform, new Vector3(0f, 0.025f, 0f), Vector3.zero, Vector3.one, frostDiscMat, false);

            Material frostRuneMat = GetCachedTransparentTexturedMaterial(
                "FrostMire_RuneDecal",
                new Color(0.62f, 1.55f, 1.95f, 0.88f),
                MaterialPalette.GetRuneRingTexture(),
                true,
                3002);
            CreateGroundDecal("FrostRuneDecal", root.transform, r * 2.02f, 0.045f, frostRuneMat);

            // Crisp octagonal glowing glacier perimeter rim
            CreateMeshPart("FrostOctagonRim", CreateDoubleSidedRingMesh(r * 0.88f, r * 1.00f, 8), root.transform, new Vector3(0f, 0.055f, 0f), Vector3.zero, Vector3.one, MaterialPalette.FrostIceGlow, false);
            CreateMeshPart("FrostInnerRing", CreateDoubleSidedRingMesh(r * 0.42f, r * 0.49f, 8), root.transform, new Vector3(0f, 0.052f, 0f), new Vector3(0f, 22.5f, 0f), Vector3.one, MaterialPalette.SoulCyanGlow, false);

            // Crystalline frost spikes erupting around the octagonal rim
            const int spikeCount = 8;
            for (int i = 0; i < spikeCount; i++)
            {
                float angle = (i / (float)spikeCount) * Mathf.PI * 2f;
                float dist = r * 0.92f;
                float spikeH = 0.46f + (i % 2) * 0.24f;
                float spikeR = 0.12f + (i % 2) * 0.04f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, spikeH * 0.36f, Mathf.Sin(angle) * dist);
                float yawDeg = -angle * Mathf.Rad2Deg + 90f;
                Material spikeMat = (i % 2 == 0) ? MaterialPalette.FrostIceGlow : MaterialPalette.SoulCyanGlow;
                CreateMeshPart("FrostRimSpike_" + i, CreateCrystalMesh(spikeR, spikeH, 5), root.transform, pos, new Vector3(24f, yawDeg, 0f), Vector3.one, spikeMat, false);
            }

            return root;
        }

        // =====================================================================
        // WORLD INTERACTABLES (2.5D SHRINES, TREASURE CHESTS & STAGE PORTALS)
        // =====================================================================

        public static GameObject CreateShrineVisual(ShrineType type, Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("Shrine_" + type + "_Visual", parent);

            Color primaryColor;
            Color coreColor;
            Material primaryGlow;
            Material secondaryGlow;
            float ringRadius;

            switch (type)
            {
                case ShrineType.Charge:
                    primaryColor = MaterialPalette.ShrineTealColor;
                    coreColor = MaterialPalette.HolyGoldColor;
                    primaryGlow = MaterialPalette.ShrineTealGlow;
                    secondaryGlow = MaterialPalette.GoldChestTrim;
                    ringRadius = 3.8f;
                    break;
                case ShrineType.Succ:
                    primaryColor = MaterialPalette.SoulCyanColor;
                    coreColor = MaterialPalette.ShrineTealColor;
                    primaryGlow = MaterialPalette.SoulCyanGlow;
                    secondaryGlow = MaterialPalette.ShrineTealGlow;
                    ringRadius = 2.6f;
                    break;
                case ShrineType.Challenge:
                    primaryColor = MaterialPalette.BloodGlowColor;
                    coreColor = MaterialPalette.BrimstoneOrangeColor;
                    primaryGlow = MaterialPalette.BloodGlow;
                    secondaryGlow = MaterialPalette.BrimstoneOrangeGlow;
                    ringRadius = 2.6f;
                    break;
                case ShrineType.Greed:
                default:
                    primaryColor = MaterialPalette.HolyGoldColor;
                    coreColor = MaterialPalette.BloodGlowColor;
                    primaryGlow = MaterialPalette.GoldChestTrim;
                    secondaryGlow = MaterialPalette.BloodGlow;
                    ringRadius = 2.6f;
                    break;
            }

            // Ground shadow + bright ground interaction circle ring + rune floor wash
            CreateGroundDecal("ShadowDecal", root.transform, 2.40f, 0.022f, MaterialPalette.ShadowDecal);

            Material ringGlowMat = GetCachedTransparentTexturedMaterial(
                "ShrineFloorWash_" + type,
                new Color(primaryColor.r * 1.45f, primaryColor.g * 1.45f, primaryColor.b * 1.45f, 0.62f),
                MaterialPalette.GetRuneRingTexture(),
                true,
                2997);
            CreateGroundDecal("InteractionRuneWash", root.transform, ringRadius * 2.0f, 0.036f, ringGlowMat);

            float ringInner = Mathf.Max(0.2f, ringRadius - 0.24f);
            CreateMeshPart("InteractionCircleRing", CreateDoubleSidedRingMesh(ringInner, ringRadius, 36), root.transform, new Vector3(0f, 0.055f, 0f), Vector3.zero, Vector3.one, primaryGlow, false);

            // Stepped Gothic Obsidian & Granite Pedestal Base
            CreateMeshPart("PlinthLower", GetConeMesh(1.12f, 0.96f, 0.34f, 8), root.transform, new Vector3(0f, 0.17f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
            CreateMeshPart("PlinthUpper", GetConeMesh(0.84f, 0.72f, 0.26f, 8), root.transform, new Vector3(0f, 0.46f, 0f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            CreateMeshPart("PlinthTrimRing", CreateDoubleSidedRingMesh(0.72f, 0.86f, 8), root.transform, new Vector3(0f, 0.59f, 0f), Vector3.zero, Vector3.one, secondaryGlow, false);

            // Distinct Gothic Obelisk / Altar Silhouette + Animated Floating Idol/Crystal
            if (type == ShrineType.Charge)
            {
                // Teal/Gold Gothic Obelisk with glowing rune strips & levitating crystal
                CreateMeshPart("ObeliskShaft", GetConeMesh(0.54f, 0.32f, 2.20f, 4), root.transform, new Vector3(0f, 1.66f, 0f), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
                CreatePart("GoldBandLow", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.05f, 0f), Vector3.zero, new Vector3(0.74f, 0.12f, 0.74f), MaterialPalette.GoldChestTrim);
                CreatePart("GoldBandHigh", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.22f, 0f), Vector3.zero, new Vector3(0.56f, 0.12f, 0.56f), MaterialPalette.GoldChestTrim);
                CreatePart("TealRuneStripX", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.64f, 0f), Vector3.zero, new Vector3(0.76f, 1.55f, 0.12f), primaryGlow, false);
                CreatePart("TealRuneStripZ", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.64f, 0f), Vector3.zero, new Vector3(0.12f, 1.55f, 0.76f), primaryGlow, false);

                Transform crystalPivot = CreatePivot("FloatingChargeCrystal", root.transform, new Vector3(0f, 3.25f, 0f));
                CreateMeshPart("ChargeCore", CreateCrystalMesh(0.32f, 0.86f, 6), crystalPivot, Vector3.zero, Vector3.zero, Vector3.one, primaryGlow, false);
                CreateMeshPart("ChargeGoldHalo", CreateDoubleSidedRingMesh(0.46f, 0.58f, 20), crystalPivot, Vector3.zero, new Vector3(28f, 0f, 18f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
                AttachPropAnimator(crystalPivot.gameObject, 0.16f, 2.6f, 0f, 68f, 0f);
            }
            else if (type == ShrineType.Succ)
            {
                // Swirling Cyan/Turquoise Vortex Chalice
                CreateMeshPart("ChaliceStem", GetConeMesh(0.42f, 0.24f, 1.05f, 8), root.transform, new Vector3(0f, 1.10f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
                CreateMeshPart("ChaliceBowl", GetConeMesh(0.30f, 0.96f, 0.72f, 8), root.transform, new Vector3(0f, 1.92f, 0f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
                CreateMeshPart("ChaliceLipRing", CreateDoubleSidedRingMesh(0.84f, 1.02f, 16), root.transform, new Vector3(0f, 2.28f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold);

                Transform vortexA = CreatePivot("SwirlingVortexOuter", root.transform, new Vector3(0f, 2.62f, 0f));
                CreateMeshPart("VortexRingA", CreateDoubleSidedRingMesh(0.56f, 0.84f, 24), vortexA, Vector3.zero, new Vector3(20f, 0f, 12f), Vector3.one, primaryGlow, false);
                AttachPropAnimator(vortexA.gameObject, 0.12f, 3.2f, 0f, 185f, 0f);

                Transform vortexB = CreatePivot("SwirlingVortexInner", root.transform, new Vector3(0f, 2.95f, 0f));
                CreateMeshPart("VortexRingB", CreateDoubleSidedRingMesh(0.30f, 0.54f, 20), vortexB, Vector3.zero, new Vector3(-22f, 40f, -15f), Vector3.one, secondaryGlow, false);
                CreateMeshPart("VortexSoulCore", CreateCrystalMesh(0.24f, 0.62f, 6), vortexB, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.SoulCyanGlow, false);
                AttachPropAnimator(vortexB.gameObject, 0.16f, 3.8f, 0f, -220f, 0f);
            }
            else if (type == ShrineType.Challenge)
            {
                // Spiked Crimson War-Monolith with Crossed Blades
                CreateMeshPart("WarMonolith", GetConeMesh(0.64f, 0.36f, 2.35f, 6), root.transform, new Vector3(0f, 1.72f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
                for (int s = 0; s < 4; s++)
                {
                    float a = s * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    Vector3 sp = new Vector3(Mathf.Cos(a) * 0.62f, 1.75f, Mathf.Sin(a) * 0.62f);
                    CreateMeshPart("MonolithSpike_" + s, GetConeMesh(0.11f, 0.01f, 0.58f, 4), root.transform, sp, new Vector3(0f, -a * Mathf.Rad2Deg, -42f), Vector3.one, MaterialPalette.AgedIron);
                }

                // Giant Crossed Blazing Crimson War-Blades across monolith face
                Transform bladesGroup = CreatePivot("CrossedWarBlades", root.transform, new Vector3(0f, 2.02f, 0f));
                for (int side = -1; side <= 1; side += 2)
                {
                    string tag = side < 0 ? "Left" : "Right";
                    Transform blade = CreatePivot(tag + "WarBlade", bladesGroup, new Vector3(0f, 0f, side * 0.08f));
                    blade.localEulerAngles = new Vector3(0f, 0f, side * 42f);
                    CreatePart(tag + "BladeSteel", PrimitiveType.Cube, blade, Vector3.zero, Vector3.zero, new Vector3(0.18f, 2.15f, 0.06f), MaterialPalette.BloodGlow, false);
                    CreatePart(tag + "BladeGuard", PrimitiveType.Cube, blade, new Vector3(0f, -0.68f, 0f), Vector3.zero, new Vector3(0.54f, 0.11f, 0.12f), MaterialPalette.AntiqueGold);
                }

                Transform idolPivot = CreatePivot("FloatingWarShard", root.transform, new Vector3(0f, 3.32f, 0f));
                CreateMeshPart("WarBloodCrystal", CreateCrystalMesh(0.28f, 0.78f, 5), idolPivot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.BloodGlow, false);
                AttachPropAnimator(idolPivot.gameObject, 0.15f, 3.2f, 0f, 95f, 0f);
            }
            else
            {
                // Greed Shrine: Blazing Gold-Crimson Horned Coin Idol
                CreateMeshPart("GreedAltarColumn", GetConeMesh(0.58f, 0.42f, 1.60f, 8), root.transform, new Vector3(0f, 1.36f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
                CreatePart("GreedAltarCap", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 2.18f, 0f), Vector3.zero, new Vector3(1.06f, 0.12f, 1.06f), MaterialPalette.GoldChestTrim);

                Transform idolPivot = CreatePivot("HornedCoinIdol", root.transform, new Vector3(0f, 3.02f, 0f));
                CreatePart("GiantGoldCoin", PrimitiveType.Cylinder, idolPivot, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.96f, 0.10f, 0.96f), MaterialPalette.GoldChestTrim);
                CreateMeshPart("CoinHaloRim", CreateDoubleSidedRingMesh(0.46f, 0.58f, 20), idolPivot, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
                CreateMeshPart("CoinBloodCore", CreateCrystalMesh(0.22f, 0.54f, 6), idolPivot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.BloodGlow, false);
                CreateMeshPart("LeftIdolHorn", GetConeMesh(0.11f, 0.015f, 0.72f, 5), idolPivot, new Vector3(-0.46f, 0.44f, 0f), new Vector3(0f, 0f, 32f), Vector3.one, MaterialPalette.BloodGlow, false);
                CreateMeshPart("RightIdolHorn", GetConeMesh(0.11f, 0.015f, 0.72f, 5), idolPivot, new Vector3(0.46f, 0.44f, 0f), new Vector3(0f, 0f, -32f), Vector3.one, MaterialPalette.BloodGlow, false);
                AttachPropAnimator(idolPivot.gameObject, 0.16f, 2.8f, 0f, 72f, 0f);
            }

            // Tall 9m Translucent 2.5D Light Beacon Column (unmistakable across the 110m map!)
            CreateVerticalLightBeacon(
                root.transform,
                9.0f,
                0.78f,
                primaryColor,
                coreColor,
                "ShrineBeacon_" + type);

            return root;
        }

        public static GameObject CreateTreasureChestVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("TreasureChest_Visual", parent);

            // Ground shadow + vivid golden floor aura ring
            CreateGroundDecal("ShadowDecal", root.transform, 2.10f, 0.022f, MaterialPalette.ShadowDecal);
            Material chestFloorMat = GetCachedTransparentTexturedMaterial(
                "ChestFloorGlow",
                new Color(1.90f, 1.48f, 0.42f, 0.72f),
                MaterialPalette.GetRuneRingTexture(),
                true,
                2997);
            CreateGroundDecal("ChestGroundGlow", root.transform, 2.85f, 0.038f, chestFloorMat);
            CreateMeshPart("ChestGroundRing", CreateDoubleSidedRingMesh(1.18f, 1.42f, 28), root.transform, new Vector3(0f, 0.055f, 0f), Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);

            // Animated Chest Body Pivot (Megabonk playful bouncing bob!)
            Transform chestPivot = CreatePivot("ChestBodyPivot", root.transform, new Vector3(0f, 0.10f, 0f));

            // Ornate Dark-Obsidian Chest Base + Gleaming GoldChestTrim Reinforcements
            CreatePart("ChestLowerBox", PrimitiveType.Cube, chestPivot, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(1.26f, 0.62f, 0.84f), MaterialPalette.ObsidianStone);
            CreatePart("ChestBaseTrim", PrimitiveType.Cube, chestPivot, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(1.36f, 0.12f, 0.94f), MaterialPalette.GoldChestTrim);
            CreatePart("ChestMidTrim", PrimitiveType.Cube, chestPivot, new Vector3(0f, 0.62f, 0f), Vector3.zero, new Vector3(1.32f, 0.09f, 0.90f), MaterialPalette.GoldChestTrim);

            // Glowing Golden Seam between Chest Base and Domed Lid
            CreatePart("GoldenSeamGlow", PrimitiveType.Cube, chestPivot, new Vector3(0f, 0.67f, 0f), Vector3.zero, new Vector3(1.24f, 0.065f, 0.86f), MaterialPalette.HolyGoldGlow, false);

            // Domed Gothic Lid + Gold Strap Ribs
            CreatePart("ChestDomedLid", PrimitiveType.Cylinder, chestPivot, new Vector3(0f, 0.72f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.82f, 0.63f, 0.82f), MaterialPalette.ObsidianStone);
            CreatePart("LidStrapL", PrimitiveType.Cylinder, chestPivot, new Vector3(-0.46f, 0.72f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.88f, 0.07f, 0.88f), MaterialPalette.GoldChestTrim);
            CreatePart("LidStrapR", PrimitiveType.Cylinder, chestPivot, new Vector3(0.46f, 0.72f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.88f, 0.07f, 0.88f), MaterialPalette.GoldChestTrim);
            CreatePart("LidStrapCenter", PrimitiveType.Cylinder, chestPivot, new Vector3(0f, 0.72f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.89f, 0.09f, 0.89f), MaterialPalette.GoldChestTrim);

            // 4 Gilded Corner Posts
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    CreatePart("CornerTrim_" + sx + "_" + sz, PrimitiveType.Cube, chestPivot, new Vector3(sx * 0.62f, 0.34f, sz * 0.41f), Vector3.zero, new Vector3(0.11f, 0.66f, 0.11f), MaterialPalette.GoldChestTrim);
                }
            }

            // Ornate Glowing Golden Keyhole Lockplate (Front + Back so visible from every camera sweep)
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart("LockPlate_" + side, PrimitiveType.Cube, chestPivot, new Vector3(0f, 0.64f, side * 0.45f), new Vector3(0f, 0f, 45f), new Vector3(0.24f, 0.24f, 0.08f), MaterialPalette.GoldChestTrim);
                CreatePart("KeyholeGlow_" + side, PrimitiveType.Sphere, chestPivot, new Vector3(0f, 0.64f, side * 0.49f), Vector3.zero, new Vector3(0.13f, 0.16f, 0.07f), MaterialPalette.HolyGoldGlow, false);
            }

            // Floating Treasure Crown Gem above lid
            Transform gemPivot = CreatePivot("ChestFloatGem", chestPivot, new Vector3(0f, 1.48f, 0f));
            CreateMeshPart("ChestJewel", CreateCrystalMesh(0.20f, 0.46f, 6), gemPivot, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
            AttachPropAnimator(gemPivot.gameObject, 0.10f, 4.2f, 0f, 130f, 0f);

            // Playful bouncing bob on the chest body
            ProceduralPropAnimator chestAnim = chestPivot.gameObject.AddComponent<ProceduralPropAnimator>();
            chestAnim.ConfigureBounce(0.12f, 3.6f, 0.055f, 18f);

            // Towering 10m Golden Light Beacon
            CreateVerticalLightBeacon(
                root.transform,
                10.0f,
                0.76f,
                MaterialPalette.HolyGoldColor,
                new Color(1.00f, 0.96f, 0.76f, 1f),
                "TreasureChestBeacon");

            return root;
        }

        public static GameObject CreateStagePortalVisual(Transform parent = null)
        {
            MaterialPalette.Initialize();

            GameObject root = CreateVisualRoot("StagePortal_Visual", parent);

            // Ground shadow + grand violet-gold Sanctum portal floor sigil
            CreateGroundDecal("ShadowDecal", root.transform, 4.20f, 0.022f, MaterialPalette.ShadowDecal);
            Material portalFloorMat = GetCachedTransparentTexturedMaterial(
                "PortalFloorSigil",
                new Color(1.45f, 0.62f, 2.05f, 0.86f),
                MaterialPalette.GetSanctumFloorDecalTexture(),
                true,
                2997);
            CreateGroundDecal("PortalGroundSigil", root.transform, 4.40f, 0.040f, portalFloorMat);
            CreateMeshPart("PortalPerimeterRing", CreateDoubleSidedRingMesh(2.05f, 2.30f, 36), root.transform, new Vector3(0f, 0.058f, 0f), Vector3.zero, Vector3.one, MaterialPalette.PortalVioletGlow, false);

            // Stepped Circular Obsidian & Gold Portal Dais
            CreateMeshPart("PortalDaisLower", GetConeMesh(2.05f, 1.90f, 0.22f, 12), root.transform, new Vector3(0f, 0.11f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
            CreateMeshPart("PortalDaisTrim", CreateDoubleSidedRingMesh(1.75f, 1.95f, 24), root.transform, new Vector3(0f, 0.225f, 0f), Vector3.zero, Vector3.one, MaterialPalette.GoldChestTrim);

            // Massive 3.6m Tall Gothic Archway
            CreateMeshPart("GothicPortalArch", CreateGothicArchMesh(3.40f, 3.60f, 0.72f), root.transform, new Vector3(0f, 0.18f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
            CreatePart("LeftArchButtress", PrimitiveType.Cube, root.transform, new Vector3(-1.66f, 1.38f, 0f), Vector3.zero, new Vector3(0.44f, 2.36f, 0.88f), MaterialPalette.WeatheredGranite);
            CreatePart("RightArchButtress", PrimitiveType.Cube, root.transform, new Vector3(1.66f, 1.38f, 0f), Vector3.zero, new Vector3(0.44f, 2.36f, 0.88f), MaterialPalette.WeatheredGranite);
            CreateMeshPart("LeftArchSpire", GetConeMesh(0.24f, 0.02f, 1.10f, 6), root.transform, new Vector3(-1.66f, 3.10f, 0f), Vector3.zero, Vector3.one, MaterialPalette.GoldChestTrim);
            CreateMeshPart("RightArchSpire", GetConeMesh(0.24f, 0.02f, 1.10f, 6), root.transform, new Vector3(1.66f, 3.10f, 0f), Vector3.zero, Vector3.one, MaterialPalette.GoldChestTrim);
            CreateMeshPart("ApexCrownFinial", CreateCrystalMesh(0.24f, 0.72f, 6), root.transform, new Vector3(0f, 4.05f, 0f), Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);

            // Spinning Double-Sided Swirling Violet-Gold Vortex Ring inside Archway
            Transform vortexCenter = CreatePivot("PortalVortexCenter", root.transform, new Vector3(0f, 1.82f, 0f));

            Material portalMirrorMat = GetCachedTransparentTexturedMaterial(
                "PortalVortexDisc",
                new Color(1.35f, 0.56f, 2.15f, 0.76f),
                MaterialPalette.GetSanctumFloorDecalTexture(),
                true,
                3005);
            Transform mirrorPivot = CreatePivot("PortalVortexMirror", vortexCenter, Vector3.zero);
            CreatePart("MirrorFront", PrimitiveType.Quad, mirrorPivot, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(2.25f, 2.45f, 1f), portalMirrorMat, false);
            CreatePart("MirrorBack", PrimitiveType.Quad, mirrorPivot, new Vector3(0f, 0f, 0.02f), new Vector3(0f, 180f, 0f), new Vector3(2.25f, 2.45f, 1f), portalMirrorMat, false);
            AttachPropAnimator(mirrorPivot.gameObject, 0f, 0f, 0f, 0f, 62f);

            Transform outerVortex = CreatePivot("OuterSwirlRing", vortexCenter, Vector3.zero);
            CreateMeshPart("VortexVioletRing", CreateDoubleSidedRingMesh(0.84f, 1.16f, 32), outerVortex, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.PortalVioletGlow, false);
            AttachPropAnimator(outerVortex.gameObject, 0f, 0f, 0f, 0f, -110f);

            Transform innerVortex = CreatePivot("InnerSwirlRing", vortexCenter, Vector3.zero);
            CreateMeshPart("VortexGoldRing", CreateDoubleSidedRingMesh(0.42f, 0.74f, 28), innerVortex, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
            CreateMeshPart("VortexCenterCore", CreateCrystalMesh(0.24f, 0.64f, 6), innerVortex, Vector3.zero, Vector3.zero, Vector3.one, MaterialPalette.PortalVioletGlow, false);
            AttachPropAnimator(innerVortex.gameObject, 0f, 0f, 0f, 95f, 155f);

            // 6 Floating Orbiting Rune Stones encircling the archway
            Transform runesOrbit = CreatePivot("PortalFloatingRunes", root.transform, new Vector3(0f, 2.15f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                float ry = (i % 2 == 0) ? 0.35f : -0.35f;
                Vector3 rPos = new Vector3(Mathf.Cos(a) * 2.15f, ry, Mathf.Sin(a) * 2.15f);
                Transform stone = CreatePivot("RuneStone_" + i, runesOrbit, rPos);
                CreatePart("StoneBody", PrimitiveType.Cube, stone, Vector3.zero, new Vector3(12f, a * Mathf.Rad2Deg, 18f), new Vector3(0.26f, 0.56f, 0.22f), MaterialPalette.ObsidianStone);
                CreateMeshPart("StoneGlyph", CreateCrystalMesh(0.10f, 0.32f, 4), stone, Vector3.zero, Vector3.zero, Vector3.one, (i % 2 == 0) ? MaterialPalette.PortalVioletGlow : MaterialPalette.HolyGoldGlow, false);
            }
            AttachPropAnimator(runesOrbit.gameObject, 0.14f, 2.1f, 0f, 44f, 0f);

            // Towering 14m Violet-Gold Dimensional Beacon Pillar
            CreateVerticalLightBeacon(
                root.transform,
                14.0f,
                1.12f,
                MaterialPalette.PortalVioletColor,
                MaterialPalette.HolyGoldColor,
                "StagePortalBeacon");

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

        // =====================================================================
        // 2.5D VERTICAL LIGHT BEACON & SHARED PROP MATERIAL HELPERS
        // =====================================================================

        private static void AttachPropAnimator(GameObject go, float bobAmp, float bobSpeed, float spinX, float spinY, float spinZ)
        {
            ProceduralPropAnimator anim = go.AddComponent<ProceduralPropAnimator>();
            anim.ConfigureOrbitSpin(bobAmp, bobSpeed, new Vector3(spinX, spinY, spinZ));
        }

        private static void CreateVerticalLightBeacon(
            Transform parent,
            float height,
            float baseRadius,
            Color outerColor,
            Color coreColor,
            string cacheKeyPrefix)
        {
            Texture2D beamTex = GetBeaconBeamTexture();

            Material outerMat = GetCachedTransparentTexturedMaterial(
                cacheKeyPrefix + "_Outer",
                new Color(outerColor.r * 1.45f, outerColor.g * 1.45f, outerColor.b * 1.45f, 0.42f),
                beamTex,
                true,
                3004);

            Material coreMat = GetCachedTransparentTexturedMaterial(
                cacheKeyPrefix + "_Core",
                new Color(coreColor.r * 1.75f, coreColor.g * 1.75f, coreColor.b * 1.75f, 0.56f),
                beamTex,
                true,
                3005);

            Mesh outerColMesh = GetBeaconColumnMesh(baseRadius, baseRadius * 0.44f, height, 12);
            Mesh coreColMesh = GetBeaconColumnMesh(baseRadius * 0.36f, baseRadius * 0.16f, height * 0.96f, 10);

            CreateMeshPart("LightBeaconOuter", outerColMesh, parent, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one, outerMat, false);
            CreateMeshPart("LightBeaconCore", coreColMesh, parent, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one, coreMat, false);
        }

        private static Material GetCachedTransparentTexturedMaterial(
            string key,
            Color hdrColor,
            Texture2D tex,
            bool additive,
            int renderQueue)
        {
            Material cached;
            if (PropMaterialCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material mat = MaterialPalette.CreateTransparentTexturedMaterial(hdrColor, tex, additive);
            mat.name = "PropMat_" + key;
            mat.renderQueue = renderQueue;
            PropMaterialCache[key] = mat;
            return mat;
        }

        private static Texture2D GetBeaconBeamTexture()
        {
            if (_beaconBeamTex != null)
            {
                return _beaconBeamTex;
            }

            const int width = 16;
            const int height = 64;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            tex.name = "Procedural_BeaconColumn16x64";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;

                float vAlpha;
                if (v < 0.07f)
                {
                    vAlpha = Mathf.SmoothStep(0f, 1f, v / 0.07f);
                }
                else
                {
                    float decayT = Mathf.Clamp01((v - 0.07f) / 0.93f);
                    vAlpha = Mathf.Pow(1f - decayT, 1.55f);
                }
                if (y == 0 || y == height - 1)
                {
                    vAlpha = 0f;
                }

                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float rib = 0.80f + 0.20f * Mathf.Sin(u * Mathf.PI * 4f);
                    float a = Mathf.Clamp01(vAlpha * rib);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _beaconBeamTex = tex;
            return _beaconBeamTex;
        }

        private static Mesh GetBeaconColumnMesh(float bottomRadius, float topRadius, float height, int sides = 12)
        {
            sides = Mathf.Max(6, sides);
            string key = string.Format("BeaconCol_{0:F2}_{1:F2}_{2:F2}_{3}", bottomRadius, topRadius, height, sides);
            Mesh cached;
            if (CustomMeshCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            int ringVerts = sides + 1;
            int halfVerts = ringVerts * 2;
            Vector3[] verts = new Vector3[halfVerts * 2];
            Vector3[] normals = new Vector3[halfVerts * 2];
            Vector2[] uvs = new Vector2[halfVerts * 2];
            int[] tris = new int[sides * 12];

            for (int i = 0; i <= sides; i++)
            {
                float u = i / (float)sides;
                float a = u * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);

                Vector3 bot = new Vector3(c * bottomRadius, 0f, s * bottomRadius);
                Vector3 top = new Vector3(c * topRadius, height, s * topRadius);
                Vector3 outN = new Vector3(c, 0f, s).normalized;

                int vi = i * 2;
                verts[vi] = bot;
                verts[vi + 1] = top;
                normals[vi] = outN;
                normals[vi + 1] = outN;
                uvs[vi] = new Vector2(u, 0f);
                uvs[vi + 1] = new Vector2(u, 1f);

                int bi = halfVerts + vi;
                verts[bi] = bot;
                verts[bi + 1] = top;
                normals[bi] = -outN;
                normals[bi + 1] = -outN;
                uvs[bi] = new Vector2(u, 0f);
                uvs[bi + 1] = new Vector2(u, 1f);
            }

            for (int i = 0; i < sides; i++)
            {
                int vi = i * 2;
                int ti = i * 6;
                // Outward-facing side
                tris[ti] = vi;
                tris[ti + 1] = vi + 1;
                tris[ti + 2] = vi + 3;
                tris[ti + 3] = vi;
                tris[ti + 4] = vi + 3;
                tris[ti + 5] = vi + 2;

                // Inward-facing side (gives lush double-layered 2.5D translucent column volume)
                int bi = halfVerts + vi;
                int bti = sides * 6 + ti;
                tris[bti] = bi;
                tris[bti + 1] = bi + 3;
                tris[bti + 2] = bi + 1;
                tris[bti + 3] = bi;
                tris[bti + 4] = bi + 2;
                tris[bti + 5] = bi + 3;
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
    }

    /// <summary>
    /// Lightweight zero-GC procedural ornament, shrine idol, treasure chest bounce,
    /// and portal vortex animator attached to procedural world props and hero/boss crests.
    /// </summary>
    public sealed class ProceduralPropAnimator : MonoBehaviour
    {
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale;
        private bool _baseCached;

        private float _bobAmp;
        private float _bobSpeed;
        private Vector3 _spinDegreesPerSec;
        private bool _bounceMode;
        private float _squashAmp;
        private float _phase;
        private float _elapsed;

        public void ConfigureOrbitSpin(float bobAmp, float bobSpeed, Vector3 spinDegreesPerSec)
        {
            _bobAmp = bobAmp;
            _bobSpeed = bobSpeed;
            _spinDegreesPerSec = spinDegreesPerSec;
            _bounceMode = false;
            _squashAmp = 0f;
            _phase = Random.Range(0f, 6.283185f);
            CacheBase();
        }

        public void ConfigureBounce(float bounceHeight, float bounceSpeed, float squashAmp, float yawSpinSpeed)
        {
            _bobAmp = bounceHeight;
            _bobSpeed = bounceSpeed;
            _squashAmp = squashAmp;
            _spinDegreesPerSec = new Vector3(0f, yawSpinSpeed, 0f);
            _bounceMode = true;
            _phase = Random.Range(0f, 6.283185f);
            CacheBase();
        }

        private void Awake()
        {
            CacheBase();
        }

        private void CacheBase()
        {
            if (_baseCached) return;
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _baseCached = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!_baseCached)
            {
                CacheBase();
            }

            _elapsed += dt;
            float t = _elapsed + _phase;

            if (_bounceMode)
            {
                float wave = Mathf.Abs(Mathf.Sin(t * _bobSpeed));
                float hop = Mathf.Pow(wave, 0.85f) * _bobAmp;
                transform.localPosition = _baseLocalPos + new Vector3(0f, hop, 0f);

                if (_squashAmp > 0.0001f)
                {
                    float stretch = (wave - 0.5f) * 2f * _squashAmp;
                    transform.localScale = new Vector3(
                        _baseLocalScale.x * (1f - stretch * 0.55f),
                        _baseLocalScale.y * (1f + stretch),
                        _baseLocalScale.z * (1f - stretch * 0.55f));
                }
            }
            else if (_bobAmp > 0.0001f && _bobSpeed > 0.0001f)
            {
                float offsetY = Mathf.Sin(t * _bobSpeed) * _bobAmp;
                transform.localPosition = _baseLocalPos + new Vector3(0f, offsetY, 0f);
            }

            if (_spinDegreesPerSec.sqrMagnitude > 0.0001f)
            {
                transform.Rotate(_spinDegreesPerSec * dt, Space.Self);
            }
        }
    }
}
