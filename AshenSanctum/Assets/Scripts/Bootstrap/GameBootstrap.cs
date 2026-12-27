using UnityEngine;

namespace AshenSanctum
{
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        public static bool HasInitialized { get; private set; }

        private static GameBootstrap _activeInstance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            HasInitialized = false;
            _activeInstance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapOnSceneLoad()
        {
            if (HasInitialized)
            {
                return;
            }

            GameObject bootstrapObj = new GameObject("GameBootstrap");
            bootstrapObj.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            // 1. Singleton guard
            if (HasInitialized && _activeInstance != null && _activeInstance != this)
            {
                Destroy(gameObject);
                return;
            }

            _activeInstance = this;
            HasInitialized = true;

            // Mobile / iOS runtime configuration
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if UNITY_IOS && !UNITY_EDITOR
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.orientation = ScreenOrientation.AutoRotation;
#endif

            // 2. Clear static event delegates cleanly across play sessions
            GameEvents.ClearAll();

            // 3. Initialize shared procedural materials & textures
            MaterialPalette.Initialize();

            // 3b. Initialize persistent Meta Progression (Banked Silver & 7 Deadly Sins Heroes)
            MetaProgressionManager.Initialize();

            // 4. Ensure Main Camera, AudioListener, IsometricCamera & GothicPostProcessing exist
            Camera mainCam = EnsureMainCamera();
            EnsureAudioListener(mainCam.gameObject);
            IsometricCamera isoCam = mainCam.GetComponent<IsometricCamera>();
            if (isoCam == null)
            {
                isoCam = mainCam.gameObject.AddComponent<IsometricCamera>();
            }

            GothicPostProcessing postProcessing = mainCam.GetComponent<GothicPostProcessing>();
            if (postProcessing == null)
            {
                mainCam.gameObject.AddComponent<GothicPostProcessing>();
            }

            // 5. Build Gothic Arena courtyard, pillars, braziers & lighting
            GameObject arenaObj = new GameObject("GothicArena");
            GothicArenaBuilder arenaBuilder = arenaObj.AddComponent<GothicArenaBuilder>();
            arenaBuilder.BuildArena();

            // 6. Synthesize & initialize Procedural Gothic Audio
            GameObject audioObj = new GameObject("AudioManager");
            ProceduralAudioManager audioManager = audioObj.AddComponent<ProceduralAudioManager>();
            audioManager.Initialize();

            // 7. Initialize VFX & Floating Combat Text pools
            GameObject vfxObj = new GameObject("VFXManager");
            vfxObj.AddComponent<VFXManager>();

            GameObject floatingTextObj = new GameObject("FloatingTextManager");
            FloatingTextManager floatingTextManager = floatingTextObj.AddComponent<FloatingTextManager>();
            floatingTextManager.Initialize();

            // 8. Create GameManager & CombatJuiceManager
            GameObject gameManagerObj = new GameObject("GameManager");
            GameManager gameManager = gameManagerObj.AddComponent<GameManager>();

            GameObject combatJuiceObj = new GameObject("CombatJuiceManager");
            combatJuiceObj.AddComponent<CombatJuiceManager>();

            // 9. Spawn & initialize Player (Selected Sin Champion) at courtyard center
            GameObject playerObj = new GameObject("Player");
            playerObj.transform.position = Vector3.zero;
            playerObj.transform.rotation = Quaternion.identity;
            PlayerController player = playerObj.AddComponent<PlayerController>();
            player.Initialize();

            // 10. Initialize Auto-Attack Weapon System
            GameObject weaponObj = new GameObject("WeaponSystem");
            WeaponSystem weaponSystem = weaponObj.AddComponent<WeaponSystem>();
            weaponSystem.Initialize(player);

            // 11. Initialize Wave Director & Boss Spawner
            GameObject waveObj = new GameObject("WaveDirector");
            WaveDirector waveDirector = waveObj.AddComponent<WaveDirector>();
            waveDirector.Initialize();

            // 11b. Initialize World Arena Interactables (Shrines, Treasure Chests, Boss Portals)
            GameObject interactableObj = new GameObject("ArenaInteractableManager");
            ArenaInteractableManager interactableManager = interactableObj.AddComponent<ArenaInteractableManager>();
            interactableManager.Initialize();

            // 12. Initialize Level-Up Upgrade System
            GameObject upgradeObj = new GameObject("UpgradeSystem");
            UpgradeSystem upgradeSystem = upgradeObj.AddComponent<UpgradeSystem>();
            upgradeSystem.Initialize(player, weaponSystem);

            // 13. Bind Isometric Camera to Player
            IsometricCamera activeCamera = IsometricCamera.Instance != null ? IsometricCamera.Instance : isoCam;
            if (activeCamera != null)
            {
                activeCamera.SetTarget(player.transform);
                activeCamera.SnapToTarget();
            }

            // 14. Ensure EventSystem & build Dark Fantasy Gothic UI
            GothicUIBuilder.EnsureEventSystem();
            GameObject uiObj = new GameObject("UIManager");
            GameUIManager uiManager = uiObj.AddComponent<GameUIManager>();
            uiManager.Initialize();

            // 15. Enter Title Screen state cleanly
            GameManager activeGameManager = GameManager.Instance != null ? GameManager.Instance : gameManager;
            activeGameManager.Initialize();
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
            {
                _activeInstance = null;
                HasInitialized = false;
            }
        }

        private static Camera EnsureMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
#if UNITY_2023_1_OR_NEWER
                cam = Object.FindFirstObjectByType<Camera>();
#else
                cam = Object.FindObjectOfType<Camera>();
#endif
            }

            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                cam = camObj.AddComponent<Camera>();
            }

            cam.tag = "MainCamera";
            return cam;
        }

        private static void EnsureAudioListener(GameObject preferredHost)
        {
#if UNITY_2023_1_OR_NEWER
            AudioListener listener = Object.FindFirstObjectByType<AudioListener>();
#else
            AudioListener listener = Object.FindObjectOfType<AudioListener>();
#endif
            if (listener == null && preferredHost != null)
            {
                preferredHost.AddComponent<AudioListener>();
            }
        }
    }
}
