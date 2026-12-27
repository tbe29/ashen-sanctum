# Ashen Sanctum v0.3.0 — Seven Deadly Sins & Megabonk Ascension Contract

All runtime scripts MUST reside in `namespace AshenSanctum { ... }` (block-scoped, C# 9.0 max, Unity 6.3 LTS & Unity 2022.3 LTS compatible, Built-in RP, Legacy Input, `UnityEngine.UI` only — NO TMPro, NO Rigidbodies, NO `VerticalOverflow`, always `VerticalWrapMode.Overflow`).

## 1. New Data & Progression Contracts (Agent 1: `sin-heroes-meta-agent`)

### `SinHeroData` (`Assets/Scripts/Progression/SinHeroData.cs`)
- `public struct SinHeroConfig`
  - `public SinHeroType Type;`
  - `public string DisplayName;` (e.g. `"IRA"`, `"AVARITIA"`, `"GULA"`, `"LUXURIA"`, `"ACEDIA"`, `"INVIDIA"`, `"SUPERBIA"`)
  - `public string SinTitle;` (e.g. `"SIN OF WRATH"`, `"SIN OF GREED"`, `"SIN OF GLUTTONY"`, `"SIN OF LUST"`, `"SIN OF SLOTH"`, `"SIN OF ENVY"`, `"SIN OF PRIDE"`)
  - `public WeaponType StartingWeapon;`
  - `public int UnlockSilverCost;` (`Wrath=0`, `Greed=0`, `Gluttony=80`, `Lust=110`, `Sloth=140`, `Envy=180`, `Pride=240`)
  - `public float BaseMaxHealth;`
  - `public float BaseMoveSpeed;`
  - `public float BaseDamageMult;`
  - `public float BaseCooldownMult;`
  - `public float BaseCritChance;`
  - `public float BaseDashCooldown;`
  - `public float BasePickupRadius;`
  - `public float BaseAreaMult;`
  - `public float BaseSilverMult;`
  - `public float BaseLifesteal;`
  - `public int BonusProjectiles;`
  - `public Color PrimaryColor;`
  - `public Color AccentColor;`
  - `public string PassiveName;`
  - `public string PassiveDescription;`
- `public static SinHeroConfig GetConfig(SinHeroType hero)`
- `public static readonly SinHeroType[] AllHeroes` (all 7 in exact order: `Wrath, Greed, Gluttony, Lust, Sloth, Envy, Pride`)

### `MetaProgressionManager` (`Assets/Scripts/Progression/MetaProgressionManager.cs`)
- `public static class MetaProgressionManager` (PlayerPrefs-backed persistent iOS storage!)
- `public static int BankedSilver { get; }`
- `public static SinHeroType SelectedHero { get; }`
- `public static void Initialize()` (loads PlayerPrefs, ensures Wrath & Greed unlocked)
- `public static bool IsHeroUnlocked(SinHeroType hero)`
- `public static bool TryUnlockHero(SinHeroType hero)` (spends `BankedSilver`, saves PlayerPrefs, selects hero, raises `OnSilverChanged` & `OnHeroSelected`, returns true)
- `public static void SelectHero(SinHeroType hero)` (if unlocked, saves & raises `OnHeroSelected`)
- `public static void AddBankedSilver(int amount)` (adds & saves PlayerPrefs)
- `public static int GetUnlockCost(SinHeroType hero)`

### `RareCoreData` (`Assets/Scripts/Progression/RareCoreData.cs`)
- `public struct RareCoreConfig` (`RareCoreType Type`, `string DisplayName`, `string ShortTag`, `string Description`, `Color AccentColor`)
- `public static RareCoreConfig GetConfig(RareCoreType core)`
- `public static readonly RareCoreType[] AllCores`

### `PlayerStats` additions (`Assets/Scripts/Player/PlayerStats.cs`)
- Preserves ALL existing properties/methods!
- Adds:
  - `public SinHeroType ActiveHero { get; private set; }`
  - `public float CritChance { get; private set; }`
  - `public float CritDamageMultiplier { get; private set; }`
  - `public float AreaMultiplier { get; private set; }`
  - `public float SilverMultiplier { get; private set; }`
  - `public float LifestealRatio { get; private set; }`
  - `public float DamageReduction { get; private set; }`
  - `public int BonusProjectiles { get; private set; }`
  - `public float SlothSlowAuraRadius { get; private set; }` (>0 for Sloth!)
  - `public bool HasFullHpKnockbackImmunity { get; private set; }` (Pride!)
  - `public IReadOnlyDictionary<RareCoreType, int> RareCoreCounts { get; }`
  - `public void SetHero(SinHeroType hero)`
  - `public int GetRareCoreCount(RareCoreType core)`
  - `public void AddRareCore(RareCoreType core)` (updates stats, heals if HP core, raises `OnRareCoresChanged`, `OnLoadoutChanged`)
  - `public void ApplyShrineBuff(int shrineBuffId)` (0: +22% DMG, 1: -14% CDR & +15% Area, 2: +45 MaxHP & Heal 50%, 3: +18% MoveSpeed & +10% Crit, 4: +1 Bonus Projectile, 5: +35% Silver & +25% EXP)
  - `public void NotifyDamageDealt(float damage)` (handles Lust Lifesteal cleanly with internal accumulator so small hits sum to real HP heals!)
  - `public void NotifyEnemyKilled(bool isEliteOrBoss)` (handles Gluttony every-15-kills +4 MaxHP & +6 Heal, Wrath dynamic berserk refresh, Envy 2x Elite/Boss bonus EXP!)
  - `public float GetDynamicDamageMultiplier()` (includes Wrath missing-HP up to +60% and Greed live run-Silver scaling up to +45%!)

### `UpgradeOption` & `UpgradeSystem` additions
- `UpgradeOption`: adds `public RareCoreType RareCoreType;`, `public int ShrineBuffId;`, `public bool IsEvolution;`, `public string SubBadge;`
- `UpgradeSystem`:
  - `public List<UpgradeOption> RollShrineBuffOptions(int count = 3)`
  - `public void ApplyShrineOption(int index)`
  - `public RareCoreType RollRandomRareCore()`
  - Level-Up weapon candidates now cover ALL 7 `WeaponType`s and tag `nextLv == 5` with `IsEvolution = true`, `TagLabel = "MAX EVOLUTION!"`, `Title = WeaponData.GetEvolvedName(weapon)`.

## 2. Weapons & Lv 5 Evolutions Contract (Agent 2: `weapons-evolution-agent`)
- `WeaponData`:
  - Supports all 7 `WeaponType` values (`BloodScythe`, `SoulOrbs`, `AbyssalBolts`, `CathedralLightning`, `CursedFlame`, `BloodChains`, `FrostMire`).
  - `public static string GetEvolvedName(WeaponType type)`
  - `public static bool IsEvolvedLevel(int level) => level >= MaxLevel;`
- `WeaponSystem`:
  - `public bool IsWeaponEvolved(WeaponType type) => GetWeaponLevel(type) >= WeaponData.MaxLevel;`
  - Starts each run with `SinHeroData.GetConfig(MetaProgressionManager.SelectedHero).StartingWeapon` at Lv 1!
  - On reaching Lv 5 (`UpgradeWeapon`), fires `GameEvents.RaiseWeaponEvolved(type, WeaponData.GetEvolvedName(type))`, `SfxType.WeaponEvolve`, `VfxType.WeaponEvolve`, and `RaiseArenaLightningFlash`!
  - Respects `PlayerStats.AreaMultiplier`, `PlayerStats.BonusProjectiles`, and `PlayerStats.GetDynamicDamageMultiplier()`.
  - `HazardZone`: adds `public void InitializeFrostMire(float radius, float damagePerTick, float tickInterval, float duration, float slowFactor, bool freezesOnPulse)`.

## 3. World Interactables, 3 Stages + Endless & Multi-Phase Bosses (Agent 3: `world-megabonk-agent`)
- `ArenaInteractableManager` (`Assets/Scripts/World/ArenaInteractableManager.cs`):
  - `public static ArenaInteractableManager Instance { get; private set; }`
  - `public void Initialize()`
  - `public void SetupForStage(int stageNumber, bool isEndless)` (spawns 4 Charge Shrines, 2 Shrine of Succ, 2 Challenge Shrines, 2 Greed Shrines, 2 Wild Chests distributed cleanly across the `110m x 110m` arena away from obstacles!)
  - `public void SpawnTreasureChest(Vector3 worldPos)` (called by Bosses, Challenge Shrines, Elites!)
  - `public void SpawnStagePortal(Vector3 worldPos, int nextStageNumber, bool offersEndless)`
  - `public void ClearAll()`
  - `public bool TryGetPriorityBeacon(out Vector3 worldPos, out string label, out Color color)` (for HUD 2.5D off-screen edge compass pointer: Portal > Unopened Chest > Active Challenge Shrine > Nearest Charge Shrine!)
- `GameManager`:
  - Adds:
    - `public int CurrentStage { get; private set; }` (1, 2, 3, 4+ Endless)
    - `public bool IsEndlessMode { get; private set; }`
    - `public float GlobalDifficultyMultiplier { get; private set; }`
    - `public int GreedStacks { get; private set; }`
    - `public int RunSilverEarned { get; private set; }`
    - `public int ChestsOpened { get; private set; }`
    - `public float StageElapsedTime { get; private set; }`
    - `public float StageBossSpawnTime => IsEndlessMode ? 75f : 120f;` (Stage Boss spawns at `2:00` per stage, Endless Boss every `75s`!)
    - `public void AddRunSilver(int rawAmount)`
    - `public void AddGreedStack()` (+12% difficulty, +25% Silver mult, +15% EXP mult)
    - `public void EnterShrineChoiceState(ShrineType shrineType, List<UpgradeOption> options)`
    - `public void SelectShrineOption(int index)`
    - `public void EnterChestRewardState(RareCoreType coreType)`
    - `public void ClaimChestRewardAndResume()`
    - `public void EnterStageClearChoiceState()` (after Stage 3 Boss portal!)
    - `public void AdvanceToNextStage()` (Stage 1->2, Stage 2->3 cleanly keeping all weapons/relics/cores/level/HP, switching `GothicArenaBuilder.ApplyStageTheme`, resetting stage enemies & respawning fresh Shrines!)
    - `public void EnterEndlessMode()` (advances into Stage 4+ Endless!)
- `WaveDirector`:
  - Adds `public void ResetForNextStage(int stageNumber, bool isEndless)`, `public void VacuumAllExpGems()`, `public void SpawnChallengeSquad(Vector3 aroundPos, Action onSquadCleared)`.
- `EnemyController`:
  - Adds `public void ApplySlow(float factor01, float duration)`, `public void ApplyFreeze(float duration)`, `public void ApplyCharm(float duration)`, `public bool IsElite { get; private set; }`, `public void PromoteToElite(Action onDeathCallback = null)`.

## 4. Bright Hades/Torchlight Palette & 110m Arena (Agent 4: `hades-visuals-arena-agent`)
- `MaterialPalette`:
  - Preserves ALL existing public colors/materials, brightens Gothic stone & ambient readability (Hades/Torchlight vibrancy!), and adds:
    - `public static readonly Color FrostIceColor = new Color(0.42f, 0.88f, 1.00f, 1f);`
    - `public static readonly Color LustMagentaColor = new Color(0.98f, 0.22f, 0.62f, 1f);`
    - `public static readonly Color ShrineTealColor = new Color(0.18f, 0.96f, 0.78f, 1f);`
    - `public static readonly Color PortalVioletColor = new Color(0.76f, 0.36f, 1.00f, 1f);`
    - `public static Material FrostIceGlow { get; private set; }`
    - `public static Material LustMagentaGlow { get; private set; }`
    - `public static Material ShrineTealGlow { get; private set; }`
    - `public static Material PortalVioletGlow { get; private set; }`
    - `public static Material GoldChestTrim { get; private set; }`
    - `public static Material CreateHeroTintedMaterial(Color baseColor, Color emissionColor, float emissionIntensity = 0f)`
- `GothicArenaBuilder`:
  - `public const float ArenaHalfSize = 55f;` (`110m x 110m`!)
  - `public const float PlayableHalfSize = 53.0f;`
  - `public void ApplyStageTheme(StageTheme theme)` (re-tints moonlight, ambient light, fog, floor/rune accent, brazier flames, and weather theme smoothly for Moonlit Cathedral / Golden Ash Crypt / Crimson Eclipse Palace!).
- `IsometricCamera`:
  - `Offset = new Vector3(0f, 23f, -17.5f); FieldOfView = 41f; ClampLimitX = 43f; ClampLimitZ = 43f;`

## 5. 3D Visuals, VFX & Audio Hooks (Agent 5: `vfx-models-audio-agent`)
- `ProceduralMeshFactory`:
  - Keep `CreatePlayerVisual(Transform parent = null)` (calls overload with `MetaProgressionManager.SelectedHero`) AND add `public static GameObject CreatePlayerVisual(SinHeroType sinHero, Transform parent = null)`!
  - Support `EnemyType.BossVaelor` and `EnemyType.BossEclipse` in `CreateEnemyVisual`!
  - Add:
    - `public static GameObject CreateBloodChainVisual(Transform parent = null)`
    - `public static GameObject CreateFrostMireVisual(float radius, Transform parent = null)`
    - `public static GameObject CreateShrineVisual(ShrineType type, Transform parent = null)`
    - `public static GameObject CreateTreasureChestVisual(Transform parent = null)`
    - `public static GameObject CreateStagePortalVisual(Transform parent = null)`
- `VFXManager`:
  - Handle `ChainWhip`, `FrostNova`, `ChestBurst`, `ShrineActivate`, `PortalVortex`, `WeaponEvolve` in `SpawnVfx(...)` + add `public void SpawnChainBeam(Vector3 fromPos, Vector3 toPos, Color color, float duration = 0.24f)`.
- `ProceduralAudioManager`:
  - Map `ChestOpen`, `ShrineCharge`, `PortalOpen`, `WeaponEvolve` to mastered `.wav` clips (`level_up`, `exp_pickup_2`, `wave_thunder`, `victory` with distinct sculpted pitch/volume & ducking!).
