using UnityEditor;
using UnityEngine;
using System.IO;

public class BuildScript
{
    [MenuItem("Build/Build Quest 3 APK")]
    public static void BuildQuest3APK()
    {
        // Set build target to Android
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        
        // Configure Android build settings
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
        
        // Configure XR settings
        PlayerSettings.SetVirtualRealitySDKs(BuildTargetGroup.Android, new string[] { "Oculus" });
        PlayerSettings.virtualRealitySupported = true;
        
        // Set application identifier
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.eslamidea.nursetraining");
        
        // Set product name
        PlayerSettings.productName = "Eslam Idea - Nurse Training";
        
        // Configure graphics API
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new UnityEngine.Rendering.GraphicsDeviceType[] { 
            UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 
        });
        
        // Set bundle version
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        
        // Build path
        string buildPath = "Builds/EslamIdea-NurseTraining.apk";
        
        // Ensure build directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(buildPath));
        
        // Build the APK
        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = GetEnabledScenes();
        buildPlayerOptions.locationPathName = buildPath;
        buildPlayerOptions.target = BuildTarget.Android;
        buildPlayerOptions.options = BuildOptions.None;
        
        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildResult result = report.summary.result;
        
        if (result == BuildResult.Succeeded)
        {
            Debug.Log("Build succeeded: " + buildPath);
        }
        else
        {
            Debug.LogError("Build failed");
        }
    }
    
    private static string[] GetEnabledScenes()
    {
        string[] scenes = new string[3];
        scenes[0] = "Assets/Scenes/PreparationScene.unity";
        scenes[1] = "Assets/Scenes/IVInsertionScene.unity";
        scenes[2] = "Assets/Scenes/DocumentationScene.unity";
        return scenes;
    }
}