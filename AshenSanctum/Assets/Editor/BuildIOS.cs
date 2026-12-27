#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace AshenSanctum.Editor
{
    /// <summary>
    /// iOS Xcode project build entry point, PlayerSettings configurator, and required shader verifier
    /// for Ashen Sanctum. Compiles cleanly on Windows/Linux/macOS even without iOS Build Support installed.
    /// </summary>
    public static class BuildIOS
    {
        private const string DefaultOutputPath = "build/iOS";
        private const string FallbackMainScenePath = "Assets/Scenes/MainArena.unity";
        private const string ProductName = "Ashen Sanctum";
        private const string CompanyName = "AI Game Studio";
        private const string BundleIdentifier = "com.AIGameStudio.AshenSanctum";
        private const string MinimumIOSVersion = "13.0";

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

        /// <summary>
        /// Builds the iOS Xcode project from the Unity Editor menu or CLI batchmode
        /// (<c>-executeMethod AshenSanctum.Editor.BuildIOS.BuildXcodeProject -customBuildPath build/iOS</c>).
        /// </summary>
        [MenuItem("Ashen Sanctum/Build iOS Xcode Project", false, 20)]
        public static void BuildXcodeProject()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                string message =
                    "[Ashen Sanctum] iOS Build Support module is not installed in this Unity Editor. " +
                    "Use the GitHub Actions workflow (.github/workflows/build-ios-ipa.yml) or install iOS Build Support via Unity Hub.";
                Debug.LogError(message);
                if (Application.isBatchMode)
                {
                    throw new BuildFailedException(message);
                }

                EditorUtility.DisplayDialog("iOS Build Support Missing", message, "OK");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                if (!switched)
                {
                    throw new BuildFailedException("[Ashen Sanctum] Failed to switch active build target to iOS.");
                }
            }

            EnsureRequiredShadersIncluded();
            ConfigureIOSSettings();

            string outputPath = ResolveOutputPath();
            string parentDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            string[] scenes = CollectBuildScenes();
            if (scenes.Length == 0)
            {
                throw new BuildFailedException(
                    "[Ashen Sanctum] No enabled scenes found in EditorBuildSettings and fallback scene '" +
                    FallbackMainScenePath + "' is missing.");
            }

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            };

            Debug.Log("[Ashen Sanctum] Starting iOS Xcode project build -> " + outputPath);
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                string errorMessage =
                    "[Ashen Sanctum] iOS Xcode project build failed with result: " + summary.result +
                    " (Errors: " + summary.totalErrors + ").";
                Debug.LogError(errorMessage);
                throw new BuildFailedException(errorMessage);
            }

            Debug.Log(
                "[Ashen Sanctum] iOS Xcode project build SUCCEEDED -> " + summary.outputPath +
                " (" + (summary.totalSize / (1024f * 1024f)).ToString("F2") + " MB, " +
                summary.totalTime.TotalSeconds.ToString("F1") + "s)");
        }

        /// <summary>
        /// Ensures all procedurally referenced Built-in Render Pipeline shaders are registered in
        /// <c>ProjectSettings/GraphicsSettings.asset</c> (<c>m_AlwaysIncludedShaders</c>) so IL2CPP / iOS
        /// builds never strip shaders looked up at runtime via <see cref="Shader.Find"/>.
        /// </summary>
        public static void EnsureRequiredShadersIncluded()
        {
            UnityEngine.Object[] graphicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsAssets == null || graphicsAssets.Length == 0 || graphicsAssets[0] == null)
            {
                Debug.LogWarning("[Ashen Sanctum] Could not load ProjectSettings/GraphicsSettings.asset to verify shaders.");
                return;
            }

            SerializedObject serializedGraphics = new SerializedObject(graphicsAssets[0]);
            SerializedProperty shadersProp = serializedGraphics.FindProperty("m_AlwaysIncludedShaders");
            if (shadersProp == null || !shadersProp.isArray)
            {
                Debug.LogWarning("[Ashen Sanctum] m_AlwaysIncludedShaders property not found in GraphicsSettings.");
                return;
            }

            int addedCount = 0;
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
                    Debug.LogWarning("[Ashen Sanctum] Required built-in shader not found: " + shaderName);
                    continue;
                }

                bool alreadyIncluded = false;
                for (int j = 0; j < shadersProp.arraySize; j++)
                {
                    SerializedProperty element = shadersProp.GetArrayElementAtIndex(j);
                    if (element != null && element.objectReferenceValue == shader)
                    {
                        alreadyIncluded = true;
                        break;
                    }
                }

                if (!alreadyIncluded)
                {
                    int insertIndex = shadersProp.arraySize;
                    shadersProp.InsertArrayElementAtIndex(insertIndex);
                    shadersProp.GetArrayElementAtIndex(insertIndex).objectReferenceValue = shader;
                    addedCount++;
                }
            }

            if (addedCount > 0)
            {
                serializedGraphics.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("[Ashen Sanctum] Added " + addedCount + " required built-in shader(s) to GraphicsSettings Always Included Shaders.");
            }
        }

        /// <summary>
        /// Applies clean, deterministic iOS <see cref="PlayerSettings"/> prior to building.
        /// </summary>
        public static void ConfigureIOSSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;

            PlayerSettings.iOS.targetOSVersionString = MinimumIOSVersion;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.stripEngineCode = false;

#if UNITY_2023_1_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleIdentifier);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Minimal);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleIdentifier);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS, ManagedStrippingLevel.Minimal);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
#endif

            // Note: Modern Unity (2022.3 LTS / Unity 6) targets ARM64 automatically for iOS DeviceSDK,
            // so we intentionally avoid calling SetArchitecture with magic integer enum values.

            if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber) || PlayerSettings.iOS.buildNumber == "0")
            {
                PlayerSettings.iOS.buildNumber = "1";
            }

            Debug.Log(
                "[Ashen Sanctum] iOS PlayerSettings configured (Bundle ID: " + BundleIdentifier +
                ", Min iOS: " + MinimumIOSVersion + ", IL2CPP, Minimal Stripping, Landscape).");
        }

        private static string ResolveOutputPath()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-customBuildPath", StringComparison.OrdinalIgnoreCase))
                {
                    string candidate = args[i + 1];
                    if (!string.IsNullOrEmpty(candidate) && !candidate.StartsWith("-", StringComparison.Ordinal))
                    {
                        return candidate;
                    }
                }
            }

            return DefaultOutputPath;
        }

        private static string[] CollectBuildScenes()
        {
            List<string> enabledScenes = new List<string>();
            EditorBuildSettingsScene[] configuredScenes = EditorBuildSettings.scenes;

            for (int i = 0; i < configuredScenes.Length; i++)
            {
                EditorBuildSettingsScene scene = configuredScenes[i];
                if (scene != null && scene.enabled && !string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
                {
                    enabledScenes.Add(scene.path);
                }
            }

            if (enabledScenes.Count == 0 && File.Exists(FallbackMainScenePath))
            {
                enabledScenes.Add(FallbackMainScenePath);
            }

            return enabledScenes.ToArray();
        }
    }

    /// <summary>
    /// Automatically validates required shaders and applies iOS PlayerSettings whenever an iOS build starts
    /// (including CI builds triggered via game-ci/unity-builder).
    /// </summary>
    public class IOSBuildPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.iOS)
            {
                return;
            }

            Debug.Log("[Ashen Sanctum] Running IOSBuildPreprocessor...");
            BuildIOS.EnsureRequiredShadersIncluded();
            BuildIOS.ConfigureIOSSettings();
        }
    }

    /// <summary>
    /// Automatically patches the generated Xcode project's Info.plist and project.pbxproj after an iOS build.
    /// All UnityEditor.iOS.Xcode calls are strictly guarded under UNITY_IOS so Windows Editors without iOS Build
    /// Support compile with zero errors.
    /// </summary>
    public class IOSBuildPostprocessor : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.iOS)
            {
                return;
            }

#if UNITY_IOS
            string pathToBuiltProject = report.summary.outputPath;
            Debug.Log("[Ashen Sanctum] Running IOSBuildPostprocessor on: " + pathToBuiltProject);
            ConfigureInfoPlist(pathToBuiltProject);
            ConfigureXcodeProject(pathToBuiltProject);
#else
            Debug.LogWarning("[Ashen Sanctum] IOSBuildPostprocessor skipped: UNITY_IOS scripting symbol is not defined.");
#endif
        }

#if UNITY_IOS
        private static void ConfigureInfoPlist(string pathToBuiltProject)
        {
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            if (!File.Exists(plistPath))
            {
                Debug.LogWarning("[Ashen Sanctum] Info.plist not found at: " + plistPath);
                return;
            }

            PlistDocument plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            PlistElementDict rootDict = plist.root;
            rootDict.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            rootDict.SetBoolean("UIRequiresFullScreen", true);
            rootDict.SetBoolean("UIStatusBarHidden", true);
            rootDict.SetBoolean("UIViewControllerBasedStatusBarAppearance", false);
            rootDict.SetString("CFBundleDisplayName", "Ashen Sanctum");

            plist.WriteToFile(plistPath);
            Debug.Log("[Ashen Sanctum] Updated Info.plist for fullscreen landscape iOS gameplay.");
        }

        private static void ConfigureXcodeProject(string pathToBuiltProject)
        {
            string pbxProjectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            if (!File.Exists(pbxProjectPath))
            {
                Debug.LogWarning("[Ashen Sanctum] project.pbxproj not found at: " + pbxProjectPath);
                return;
            }

            PBXProject pbxProject = new PBXProject();
            pbxProject.ReadFromFile(pbxProjectPath);

            string projectGuid = pbxProject.ProjectGuid();
            string mainTargetGuid = pbxProject.GetUnityMainTargetGuid();
            string frameworkTargetGuid = pbxProject.GetUnityFrameworkTargetGuid();

            if (!string.IsNullOrEmpty(projectGuid))
            {
                pbxProject.SetBuildProperty(projectGuid, "ENABLE_BITCODE", "NO");
            }

            if (!string.IsNullOrEmpty(mainTargetGuid))
            {
                pbxProject.SetBuildProperty(mainTargetGuid, "ENABLE_BITCODE", "NO");
            }

            if (!string.IsNullOrEmpty(frameworkTargetGuid))
            {
                pbxProject.SetBuildProperty(frameworkTargetGuid, "ENABLE_BITCODE", "NO");
            }

            pbxProject.WriteToFile(pbxProjectPath);
            Debug.Log("[Ashen Sanctum] Disabled ENABLE_BITCODE across Xcode project, Unity-iPhone, and UnityFramework targets.");
        }
#endif
    }
}
#endif
