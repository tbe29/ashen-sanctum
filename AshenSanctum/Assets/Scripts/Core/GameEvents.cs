using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public static class GameEvents
    {
        // Lifecycle & State
        public static event Action<GameState> OnGameStateChanged;
        public static event Action OnRunStarted;
        public static event Action<RunSummary> OnRunEnded;

        // Player Vitals & Progression
        public static event Action<float, float> OnPlayerHealthChanged;               // currentHp, maxHp
        public static event Action<float, float, int> OnPlayerExpChanged;             // currentExp, expToNext, level
        public static event Action<float, float> OnPlayerDashCooldownChanged;         // remainingSec, totalSec
        public static event Action<int> OnPlayerDamaged;                              // damageAmount
        public static event Action<int> OnPlayerHealed;                               // healAmount
        public static event Action<int, List<UpgradeOption>> OnLevelUpOffered;        // newLevel, 3 options
        public static event Action<UpgradeOption> OnUpgradeApplied;                   // applied option

        // Combat, Kills & Run Progress
        public static event Action<EnemyType, Vector3, bool> OnEnemyKilled;           // type, worldPos, isBoss
        public static event Action<int> OnKillCountChanged;                           // totalKills
        public static event Action<float, float> OnRunTimerUpdated;                   // elapsedSec, targetSec (300f)

        // Boss Telemetry & Banners
        public static event Action<string, float, float> OnBossSpawned;               // bossName, currentHp, maxHp
        public static event Action<float, float> OnBossHealthChanged;                 // currentHp, maxHp
        public static event Action<string> OnBossDefeated;                            // bossName
        public static event Action<string, float> OnBannerAnnouncement;               // text, durationSec

        // Loadout Sync
        public static event Action OnLoadoutChanged;

        // Cross-System Audio / VFX / FloatingText / Camera
        public static event Action<SfxType, float> OnPlaySfx;                         // type, volumeScale
        public static event Action<VfxType, Vector3, Quaternion, float> OnSpawnVfx;   // type, pos, rot, scale
        public static event Action<Vector3, string, Color, bool> OnSpawnFloatingText; // worldPos, text, color, isCrit
        public static event Action<float, float> OnCameraShake;                       // intensity, duration

        // Sprint 3 Overdrive: Weather, Storm Flash, Hitstop, FOV Punch & Kill Streaks
        public static event Action<int> OnWaveChanged;                                // waveIndex (1..5)
        public static event Action<float, Color> OnArenaLightningFlash;               // intensity01, flashColor
        public static event Action<float> OnHitstopRequested;                         // durationSec
        public static event Action<float, float> OnCameraFovPunch;                    // deltaFovDegrees, durationSec
        public static event Action<int, string> OnKillStreakUpdated;                  // streakCount, tierTitle

        // Safe Raise Helpers
        public static void RaiseGameStateChanged(GameState state) { OnGameStateChanged?.Invoke(state); }
        public static void RaiseRunStarted() { OnRunStarted?.Invoke(); }
        public static void RaiseRunEnded(RunSummary summary) { OnRunEnded?.Invoke(summary); }
        public static void RaisePlayerHealthChanged(float current, float max) { OnPlayerHealthChanged?.Invoke(current, max); }
        public static void RaisePlayerExpChanged(float current, float needed, int level) { OnPlayerExpChanged?.Invoke(current, needed, level); }
        public static void RaisePlayerDashCooldownChanged(float remaining, float total) { OnPlayerDashCooldownChanged?.Invoke(remaining, total); }
        public static void RaisePlayerDamaged(int amount) { OnPlayerDamaged?.Invoke(amount); }
        public static void RaisePlayerHealed(int amount) { OnPlayerHealed?.Invoke(amount); }
        public static void RaiseLevelUpOffered(int level, List<UpgradeOption> options) { OnLevelUpOffered?.Invoke(level, options); }
        public static void RaiseUpgradeApplied(UpgradeOption option) { OnUpgradeApplied?.Invoke(option); }
        public static void RaiseEnemyKilled(EnemyType type, Vector3 pos, bool isBoss) { OnEnemyKilled?.Invoke(type, pos, isBoss); }
        public static void RaiseKillCountChanged(int totalKills) { OnKillCountChanged?.Invoke(totalKills); }
        public static void RaiseRunTimerUpdated(float elapsed, float target) { OnRunTimerUpdated?.Invoke(elapsed, target); }
        public static void RaiseBossSpawned(string bossName, float currentHp, float maxHp) { OnBossSpawned?.Invoke(bossName, currentHp, maxHp); }
        public static void RaiseBossHealthChanged(float currentHp, float maxHp) { OnBossHealthChanged?.Invoke(currentHp, maxHp); }
        public static void RaiseBossDefeated(string bossName) { OnBossDefeated?.Invoke(bossName); }
        public static void RaiseBannerAnnouncement(string message, float duration = 3.0f) { OnBannerAnnouncement?.Invoke(message, duration); }
        public static void RaiseLoadoutChanged() { OnLoadoutChanged?.Invoke(); }
        public static void RaisePlaySfx(SfxType sfx, float volumeScale = 1.0f) { OnPlaySfx?.Invoke(sfx, volumeScale); }
        public static void RaiseSpawnVfx(VfxType vfx, Vector3 pos, Quaternion rot, float scale = 1.0f) { OnSpawnVfx?.Invoke(vfx, pos, rot, scale); }
        public static void RaiseSpawnFloatingText(Vector3 pos, string text, Color color, bool isCrit = false) { OnSpawnFloatingText?.Invoke(pos, text, color, isCrit); }
        public static void RaiseCameraShake(float intensity, float duration) { OnCameraShake?.Invoke(intensity, duration); }
        public static void RaiseWaveChanged(int waveIndex) { OnWaveChanged?.Invoke(waveIndex); }
        public static void RaiseArenaLightningFlash(float intensity01, Color flashColor) { OnArenaLightningFlash?.Invoke(intensity01, flashColor); }
        public static void RaiseHitstopRequested(float durationSec) { OnHitstopRequested?.Invoke(durationSec); }
        public static void RaiseCameraFovPunch(float deltaFovDegrees, float durationSec) { OnCameraFovPunch?.Invoke(deltaFovDegrees, durationSec); }
        public static void RaiseKillStreakUpdated(int streakCount, string tierTitle) { OnKillStreakUpdated?.Invoke(streakCount, tierTitle); }

        public static void ClearAll()
        {
            OnGameStateChanged = null;
            OnRunStarted = null;
            OnRunEnded = null;
            OnPlayerHealthChanged = null;
            OnPlayerExpChanged = null;
            OnPlayerDashCooldownChanged = null;
            OnPlayerDamaged = null;
            OnPlayerHealed = null;
            OnLevelUpOffered = null;
            OnUpgradeApplied = null;
            OnEnemyKilled = null;
            OnKillCountChanged = null;
            OnRunTimerUpdated = null;
            OnBossSpawned = null;
            OnBossHealthChanged = null;
            OnBossDefeated = null;
            OnBannerAnnouncement = null;
            OnLoadoutChanged = null;
            OnPlaySfx = null;
            OnSpawnVfx = null;
            OnSpawnFloatingText = null;
            OnCameraShake = null;
            OnWaveChanged = null;
            OnArenaLightningFlash = null;
            OnHitstopRequested = null;
            OnCameraFovPunch = null;
            OnKillStreakUpdated = null;
        }
    }
}
