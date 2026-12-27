#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using AshenSanctum;

namespace AshenSanctum.Editor
{
    public static class AshenSanctumEditorSetup
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string MainArenaScenePath = "Assets/Scenes/MainArena.unity";
        private const string AshenSanctumScenePath = "Assets/Scenes/AshenSanctum.unity";

        private static readonly string[] RequiredBuiltInShaders =
        {
            "Standard",
            "Legacy Shaders/Particles/Additive",
            "Legacy Shaders/Particles/Alpha Blended",
            "Particles/Standard Unlit",
            "Sprites/Default",
            "Unlit/Color",
            "UI/Default",
            "Hidden/AshenSanctum/GothicBloom"
        };

        [InitializeOnLoadMethod]
        private static void RegisterDelayedShaderCheck()
        {
            EditorApplication.delayCall += EnsureBuiltInShadersIncluded;
        }

        [MenuItem("Ashen Sanctum/Setup Main Arena Scene", false, 1)]
        public static void SetupMainArenaScene()
        {
            EnsureBuiltInShadersIncluded();
            BuildAndSaveScene(MainArenaScenePath);
            RegisterSceneInBuildSettings(MainArenaScenePath, true);
            Debug.Log("[Ashen Sanctum] MainArena scene created, opened, and registered at Build Index 0: " + MainArenaScenePath);
        }

        [MenuItem("Ashen Sanctum/Setup & Open Playable Scene", false, 2)]
        public static void SetupAndOpenPlayableScene()
        {
            EnsureBuiltInShadersIncluded();
            BuildAndSaveScene(AshenSanctumScenePath);
            RegisterSceneInBuildSettings(MainArenaScenePath, true);
            RegisterSceneInBuildSettings(AshenSanctumScenePath, false);
            Debug.Log("[Ashen Sanctum] Playable scene created, opened, and registered in Build Settings: " + AshenSanctumScenePath);
        }

        [MenuItem("Ashen Sanctum/Play Ashen Sanctum", false, 3)]
        public static void PlayAshenSanctum()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            if (!File.Exists(MainArenaScenePath))
            {
                SetupMainArenaScene();
            }
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(MainArenaScenePath, OpenSceneMode.Single);
            }
            else
            {
                return;
            }

            EditorApplication.isPlaying = true;
        }

        [MenuItem("Ashen Sanctum/Verify Project Setup", false, 4)]
        public static void VerifyProjectSetup()
        {
            EnsureBuiltInShadersIncluded();
            bool mainArenaExists = File.Exists(MainArenaScenePath);
            bool altSceneExists = File.Exists(AshenSanctumScenePath);

            bool mainArenaInBuild = false;
            bool mainArenaAtIndexZero = false;
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                if (buildScenes[i].path == MainArenaScenePath && buildScenes[i].enabled)
                {
                    mainArenaInBuild = true;
                    if (i == 0)
                    {
                        mainArenaAtIndexZero = true;
                    }
                }
            }

            RenderPipelineAsset activePipeline = GraphicsSettings.defaultRenderPipeline;
            string pipelineStatus = activePipeline == null
                ? "Built-in Render Pipeline (OK)"
                : "Custom RP Active (" + activePipeline.name + ") — WARNING: Built-in RP expected!";

            Scene activeScene = SceneManager.GetActiveScene();
            GameBootstrap bootstrap = FindBootstrapInActiveScene();
            string bootstrapStatus = bootstrap != null
                ? "Found on '" + bootstrap.gameObject.name + "' (OK)"
                : "Not present in active scene (auto-spawner will still launch on Play)";

            string report =
                "=== Ashen Sanctum Project Verification ===\n" +
                "Unity Version       : " + Application.unityVersion + "\n" +
                "Render Pipeline     : " + pipelineStatus + "\n" +
                "MainArena.unity     : " + (mainArenaExists ? "FOUND (OK)" : "MISSING — Run 'Ashen Sanctum/Setup Main Arena Scene'") + "\n" +
                "AshenSanctum.unity  : " + (altSceneExists ? "FOUND (OK)" : "Not created (optional mirror)") + "\n" +
                "Build Settings [0]  : " + (mainArenaAtIndexZero ? "MainArena.unity Enabled at Index 0 (OK)" : (mainArenaInBuild ? "Enabled (not index 0)" : "MISSING")) + "\n" +
                "Active Scene        : " + (string.IsNullOrEmpty(activeScene.path) ? "(Unsaved)" : activeScene.path) + "\n" +
                "GameBootstrap       : " + bootstrapStatus;

            if (mainArenaExists && mainArenaInBuild && activePipeline == null)
            {
                Debug.Log(report);
            }
            else
            {
                Debug.LogWarning(report);
            }
        }

        private static void BuildAndSaveScene(string scenePath)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Ashen Sanctum] Stop Play Mode before running scene setup.");
                return;
            }

            if (!Directory.Exists(ScenesFolder))
            {
                Directory.CreateDirectory(ScenesFolder);
            }

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Configure dark Gothic ambient & fog defaults
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.043f, 0.035f, 0.063f, 1f);
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.157f, 0.133f, 0.208f, 1f);
            RenderSettings.skybox = null;

            // Main Camera configured for Isometric Gothic Arena
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 21f, -16f);
            camObj.transform.rotation = Quaternion.Euler(50f, 0f, 0f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.043f, 0.035f, 0.063f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 120f;
            cam.depth = -1f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            camObj.AddComponent<AudioListener>();

            // GameBootstrap — initializes every system procedurally on Play
            GameObject bootstrapObj = new GameObject("GameBootstrap");
            bootstrapObj.transform.position = Vector3.zero;
            bootstrapObj.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(newScene, scenePath);
            AssetDatabase.Refresh();
        }

        private static void RegisterSceneInBuildSettings(string scenePath, bool placeAtIndexZero)
        {
            if (!File.Exists(scenePath))
            {
                return;
            }

            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;

            if (placeAtIndexZero)
            {
                list.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i].path != scenePath)
                {
                    list.Add(existing[i]);
                }
            }

            if (!placeAtIndexZero)
            {
                list.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        private static GameBootstrap FindBootstrapInActiveScene()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<GameBootstrap>();
#else
            return Object.FindObjectOfType<GameBootstrap>();
#endif
        }

        private static void EnsureBuiltInShadersIncluded()
        {
            Object[] graphicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsAssets == null || graphicsAssets.Length == 0 || graphicsAssets[0] == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(graphicsAssets[0]);
            SerializedProperty shadersProp = so.FindProperty("m_AlwaysIncludedShaders");
            if (shadersProp == null || !shadersProp.isArray)
            {
                return;
            }

            bool modified = false;
            for (int i = 0; i < RequiredBuiltInShaders.Length; i++)
            {
                string shaderName = RequiredBuiltInShaders[i];
                Shader shader = Shader.Find(shaderName);
                if (shader == null && shaderName == "Hidden/AshenSanctum/GothicBloom")
                {
                    shader = Resources.Load<Shader>("Shaders/GothicBloom");
                }
                if (shader == null)
                {
                    continue;
                }

                bool alreadyPresent = false;
                for (int j = 0; j < shadersProp.arraySize; j++)
                {
                    SerializedProperty elem = shadersProp.GetArrayElementAtIndex(j);
                    if (elem != null && elem.objectReferenceValue == shader)
                    {
                        alreadyPresent = true;
                        break;
                    }
                }

                if (!alreadyPresent)
                {
                    int insertIndex = shadersProp.arraySize;
                    shadersProp.InsertArrayElementAtIndex(insertIndex);
                    shadersProp.GetArrayElementAtIndex(insertIndex).objectReferenceValue = shader;
                    modified = true;
                }
            }

            if (modified)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
#endif
