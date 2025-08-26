using UnityEngine;
using UnityEditor;
using System.IO;

namespace EslamIdea.VRTraining.Build
{
    /// <summary>
    /// Build configuration for Meta Quest 3 APK generation
    /// </summary>
    public class BuildConfiguration
    {
        public const string BUILD_TARGET = "Quest3";
        public const string COMPANY_NAME = "EslamIdea";
        public const string PRODUCT_NAME = "Nurse IV Training VR";
        public const string BUNDLE_IDENTIFIER = "com.eslamidea.nurseivtraining";
        public const string VERSION = "1.0.0";
        public const int VERSION_CODE = 1;
        
        // Build settings
        public const BuildTarget TARGET_PLATFORM = BuildTarget.Android;
        public const AndroidSdkVersions MIN_SDK_VERSION = AndroidSdkVersions.AndroidApiLevel23;
        public const AndroidSdkVersions TARGET_SDK_VERSION = AndroidSdkVersions.AndroidApiLevel30;
        public const ScriptingImplementation SCRIPTING_BACKEND = ScriptingImplementation.IL2CPP;
        public const AndroidArchitecture TARGET_ARCHITECTURE = AndroidArchitecture.ARM64;
        
        // VR settings
        public const string XR_PLUGIN = "Oculus";
        public const bool ENABLE_HAND_TRACKING = true;
        public const bool ENABLE_PASSTHROUGH = true;
        public const bool ENABLE_MIXED_REALITY = true;
        
        // Performance settings
        public const int TARGET_FRAME_RATE = 90;
        public const bool ENABLE_MULTITHREADED_RENDERING = true;
        public const bool ENABLE_GPU_SKINNING = true;
        public const bool ENABLE_INSTANCING = true;
        public const bool ENABLE_SRP_BATCHER = true;
        
        // Security settings
        public const bool ALLOW_UNKNOWN_SOURCES = false;
        public const bool REQUIRE_SIGNED_BUILD = true;
        
        #if UNITY_EDITOR
        [MenuItem("EslamIdea/Build Quest 3 APK")]
        public static void BuildQuest3APK()
        {
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
            
            // Configure build settings
            ConfigureBuildSettings();
            
            // Set scenes to build
            buildPlayerOptions.scenes = GetScenesToBuild();
            
            // Set build location
            string buildPath = GetBuildPath();
            buildPlayerOptions.locationPathName = buildPath;
            
            // Set target platform
            buildPlayerOptions.target = TARGET_PLATFORM;
            buildPlayerOptions.targetGroup = BuildTargetGroup.Android;
            
            // Build options
            buildPlayerOptions.options = BuildOptions.None;
            
            Debug.Log($"Starting build for {PRODUCT_NAME} v{VERSION}");
            Debug.Log($"Output path: {buildPath}");
            
            // Execute build
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Build succeeded! APK size: {report.summary.totalSize} bytes");
                EditorUtility.RevealInFinder(buildPath);
            }
            else
            {
                Debug.LogError($"Build failed with result: {report.summary.result}");
                
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error)
                        {
                            Debug.LogError($"Build error: {message.content}");
                        }
                    }
                }
            }
        }
        
        private static void ConfigureBuildSettings()
        {
            // Player settings
            PlayerSettings.companyName = COMPANY_NAME;
            PlayerSettings.productName = PRODUCT_NAME;
            PlayerSettings.bundleVersion = VERSION;
            
            // Android settings
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BUNDLE_IDENTIFIER);
            PlayerSettings.Android.bundleVersionCode = VERSION_CODE;
            PlayerSettings.Android.minSdkVersion = MIN_SDK_VERSION;
            PlayerSettings.Android.targetSdkVersion = TARGET_SDK_VERSION;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, SCRIPTING_BACKEND);
            PlayerSettings.Android.targetArchitectures = TARGET_ARCHITECTURE;
            
            // VR settings
            PlayerSettings.virtualRealitySupported = true;
            
            // XR settings
            var buildTargetSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (buildTargetSettings != null)
            {
                buildTargetSettings.InitManagerOnStart = true;
            }
            
            // Performance settings
            PlayerSettings.Android.useCustomKeystore = false; // Use debug keystore for development
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.Android.enableArmv9SecurityFeatures = false;
            
            // Graphics settings
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.MTRendering = ENABLE_MULTITHREADED_RENDERING;
            PlayerSettings.gpuSkinning = ENABLE_GPU_SKINNING;
            
            // Quality settings
            QualitySettings.vSyncCount = 0; // Important for VR
            QualitySettings.antiAliasing = 0; // Disable for performance
            
            // Configure URP
            ConfigureURP();
            
            Debug.Log("Build settings configured for Quest 3");
        }
        
        private static void ConfigureURP()
        {
            // Find URP asset
            var urpAssets = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            if (urpAssets.Length > 0)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(urpAssets[0]);
                var urpAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(assetPath);
                
                if (urpAsset != null)
                {
                    // Configure URP for VR performance
                    GraphicsSettings.renderPipelineAsset = urpAsset;
                    GraphicsSettings.useScriptableRenderPipelineBatching = ENABLE_SRP_BATCHER;
                    
                    Debug.Log("URP configured for VR");
                }
            }
        }
        
        private static string[] GetScenesToBuild()
        {
            // Get scenes from build settings
            var scenes = new string[EditorBuildSettings.scenes.Length];
            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
            {
                scenes[i] = EditorBuildSettings.scenes[i].path;
            }
            
            // If no scenes in build settings, add main scene
            if (scenes.Length == 0)
            {
                scenes = new string[] { "Assets/Scenes/MainTrainingScene.unity" };
            }
            
            return scenes;
        }
        
        private static string GetBuildPath()
        {
            string buildFolder = Path.Combine(Application.dataPath, "..", "Builds");
            
            if (!Directory.Exists(buildFolder))
            {
                Directory.CreateDirectory(buildFolder);
            }
            
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"{PRODUCT_NAME.Replace(" ", "")}_{VERSION}_{timestamp}.apk";
            
            return Path.Combine(buildFolder, fileName);
        }
        
        [MenuItem("EslamIdea/Configure for Quest 3")]
        public static void ConfigureForQuest3()
        {
            ConfigureBuildSettings();
            Debug.Log("Project configured for Quest 3 development");
        }
        
        [MenuItem("EslamIdea/Validate Build Requirements")]
        public static void ValidateBuildRequirements()
        {
            bool isValid = true;
            
            // Check Android SDK
            if (string.IsNullOrEmpty(EditorPrefs.GetString("AndroidSdkRoot")))
            {
                Debug.LogError("Android SDK path not set");
                isValid = false;
            }
            
            // Check JDK
            if (string.IsNullOrEmpty(EditorPrefs.GetString("JdkPath")))
            {
                Debug.LogError("JDK path not set");
                isValid = false;
            }
            
            // Check target platform
            if (EditorUserBuildSettings.activeBuildTarget != TARGET_PLATFORM)
            {
                Debug.LogWarning($"Build target is not set to {TARGET_PLATFORM}");
            }
            
            // Check VR SDK
            var buildTargetSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (buildTargetSettings == null)
            {
                Debug.LogError("XR Management not configured");
                isValid = false;
            }
            
            if (isValid)
            {
                Debug.Log("Build requirements validation passed");
            }
            else
            {
                Debug.LogError("Build requirements validation failed");
            }
        }
        
        [MenuItem("EslamIdea/Open Build Folder")]
        public static void OpenBuildFolder()
        {
            string buildFolder = Path.Combine(Application.dataPath, "..", "Builds");
            
            if (Directory.Exists(buildFolder))
            {
                EditorUtility.RevealInFinder(buildFolder);
            }
            else
            {
                Debug.LogWarning("Build folder does not exist yet");
            }
        }
        #endif
    }
}