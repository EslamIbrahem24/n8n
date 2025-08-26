using UnityEngine;
using UnityEditor;
using System.IO;

namespace EslamIdea.Core
{
    public class BuildScript
    {
        [MenuItem("Build/Build APK for Quest 3")]
        public static void BuildAPK()
        {
            Debug.Log("Starting APK build for Meta Quest 3...");
            
            // Configure build settings
            ConfigureBuildSettings();
            
            // Build the APK
            string buildPath = "Builds/Android/EslamIdeaVR.apk";
            BuildPipeline.BuildPlayer(GetEnabledScenes(), buildPath, BuildTarget.Android, BuildOptions.None);
            
            Debug.Log($"APK build completed: {buildPath}");
        }
        
        public static void BuildAPK()
        {
            Debug.Log("Starting automated APK build for Meta Quest 3...");
            
            // Configure build settings
            ConfigureBuildSettings();
            
            // Get build path from command line arguments
            string buildPath = GetBuildPath();
            string apkName = GetAPKName();
            
            string fullBuildPath = Path.Combine(buildPath, apkName);
            
            // Ensure build directory exists
            Directory.CreateDirectory(buildPath);
            
            // Build the APK
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = fullBuildPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"APK build SUCCESS: {fullBuildPath}");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"APK build FAILED: {report.summary.result}");
                EditorApplication.Exit(1);
            }
        }
        
        private static void ConfigureBuildSettings()
        {
            Debug.Log("Configuring build settings for Meta Quest 3...");
            
            // Set Android as target platform
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            
            // Configure Android settings
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.eslamidea.vrtraining");
            PlayerSettings.SetProductName("Eslam Idea VR Training");
            PlayerSettings.SetApplicationName("Eslam Idea VR");
            
            // Set Android version
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // Android 10
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel33; // Android 13
            
            // Configure graphics API
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            
            // Configure XR settings
            PlayerSettings.SetVirtualRealitySDKs(BuildTargetGroup.Android, new[] { "Oculus" });
            PlayerSettings.stereoRenderingPath = StereoRenderingPath.SinglePassInstanced;
            
            // Configure Android manifest
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = "eslam-idea-keystore.keystore";
            PlayerSettings.Android.keyaliasName = "eslam-idea-key";
            
            // Configure build options
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.None;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;
            
            // Configure IL2CPP for better performance
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            
            Debug.Log("Build settings configured successfully.");
        }
        
        private static string[] GetEnabledScenes()
        {
            // Get all enabled scenes from build settings
            int sceneCount = EditorBuildSettings.scenes.Length;
            string[] enabledScenes = new string[sceneCount];
            
            for (int i = 0; i < sceneCount; i++)
            {
                enabledScenes[i] = EditorBuildSettings.scenes[i].path;
            }
            
            return enabledScenes;
        }
        
        private static string GetBuildPath()
        {
            // Get build path from command line arguments or use default
            string[] args = System.Environment.GetCommandLineArgs();
            
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-buildPath")
                {
                    return args[i + 1];
                }
            }
            
            return "Builds/Android";
        }
        
        private static string GetAPKName()
        {
            // Get APK name from command line arguments or use default
            string[] args = System.Environment.GetCommandLineArgs();
            
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-apkName")
                {
                    return args[i + 1];
                }
            }
            
            return "EslamIdeaVR.apk";
        }
        
        [MenuItem("Build/Configure Project for Quest 3")]
        public static void ConfigureProjectForQuest3()
        {
            Debug.Log("Configuring project for Meta Quest 3 development...");
            
            // Configure XR Plugin Management
            ConfigureXRPluginManagement();
            
            // Configure URP settings
            ConfigureURPSettings();
            
            // Configure input system
            ConfigureInputSystem();
            
            Debug.Log("Project configuration completed.");
        }
        
        private static void ConfigureXRPluginManagement()
        {
            // Enable Oculus XR Plugin
            var generalSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (generalSettings != null)
            {
                generalSettings.InitManagerOnStart = true;
                
                var managerSettings = generalSettings.AssignedSettings;
                if (managerSettings != null)
                {
                    // Enable Oculus plugin
                    managerSettings.TryLoadPlugin("com.oculus.xr.oculus");
                }
            }
        }
        
        private static void ConfigureURPSettings()
        {
            // Find URP asset
            var urpAssets = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            if (urpAssets.Length > 0)
            {
                string urpAssetPath = AssetDatabase.GUIDToAssetPath(urpAssets[0]);
                var urpAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(urpAssetPath);
                
                if (urpAsset != null)
                {
                    // Configure URP for mobile VR
                    urpAsset.shadowDistance = 50f;
                    urpAsset.renderScale = 1.0f;
                    urpAsset.shadowCascadeCount = 2;
                    
                    // Optimize for mobile
                    urpAsset.supportsCameraOpaqueTexture = false;
                    urpAsset.supportsCameraDepthTexture = false;
                    
                    EditorUtility.SetDirty(urpAsset);
                }
            }
        }
        
        private static void ConfigureInputSystem()
        {
            // Enable new input system
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        }
    }
}