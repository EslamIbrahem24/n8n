using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

namespace EslamIdea.VRTraining.Core
{
    /// <summary>
    /// Optimizes performance for Quest 3 VR experience
    /// </summary>
    public class PerformanceOptimizer : MonoBehaviour
    {
        [Header("Target Performance")]
        [SerializeField] private int targetFrameRate = 90;
        [SerializeField] private bool enableDynamicResolution = true;
        [SerializeField] private float minRenderScale = 0.7f;
        [SerializeField] private float maxRenderScale = 1.0f;
        
        [Header("Quality Settings")]
        [SerializeField] private int textureQuality = 0; // Full resolution
        [SerializeField] private int shadowQuality = 2; // Medium
        [SerializeField] private bool enableAntiAliasing = false; // Performance
        [SerializeField] private int vSyncCount = 0; // Disabled for VR
        
        [Header("URP Settings")]
        [SerializeField] private UniversalRenderPipelineAsset urpAsset;
        [SerializeField] private bool enableOcclusionCulling = true;
        [SerializeField] private bool enableGPUInstancing = true;
        [SerializeField] private bool enableSRPBatcher = true;
        
        [Header("Monitoring")]
        [SerializeField] private bool showPerformanceStats = false;
        [SerializeField] private float targetFrameTime = 0.011f; // ~90 FPS
        
        // Performance monitoring
        private float frameTime = 0f;
        private float averageFrameTime = 0f;
        private int frameCount = 0;
        private float lastFrameTimeCheck = 0f;
        
        // Dynamic resolution
        private float currentRenderScale = 1f;
        private bool isAdjustingResolution = false;
        
        // Components
        private Camera vrCamera;
        private UniversalAdditionalCameraData cameraData;
        
        private void Awake()
        {
            InitializeOptimizer();
        }
        
        private void Start()
        {
            ApplyOptimizations();
            StartCoroutine(MonitorPerformance());
        }
        
        private void InitializeOptimizer()
        {
            // Find VR camera
            vrCamera = Camera.main;
            if (vrCamera == null)
            {
                vrCamera = FindObjectOfType<Camera>();
            }
            
            if (vrCamera != null)
            {
                cameraData = vrCamera.GetComponent<UniversalAdditionalCameraData>();
            }
            
            // Get URP asset if not assigned
            if (urpAsset == null)
            {
                urpAsset = GraphicsSettings.renderPipelineAsset as UniversalRenderPipelineAsset;
            }
        }
        
        private void ApplyOptimizations()
        {
            // Basic Unity settings
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = vSyncCount;
            QualitySettings.masterTextureLimit = textureQuality;
            
            // Shadow quality
            if (urpAsset != null)
            {
                switch (shadowQuality)
                {
                    case 0: // Low
                        urpAsset.shadowDistance = 50f;
                        urpAsset.shadowCascadeCount = 1;
                        break;
                    case 1: // Medium  
                        urpAsset.shadowDistance = 75f;
                        urpAsset.shadowCascadeCount = 2;
                        break;
                    case 2: // High
                        urpAsset.shadowDistance = 100f;
                        urpAsset.shadowCascadeCount = 4;
                        break;
                }
            }
            
            // VR-specific optimizations
            ApplyVROptimizations();
            
            // URP optimizations
            ApplyURPOptimizations();
            
            // Quest 3 specific optimizations
            ApplyQuest3Optimizations();
            
            Debug.Log("Performance optimizations applied for Quest 3");
        }
        
        private void ApplyVROptimizations()
        {
            // Disable unnecessary camera features for VR
            if (vrCamera != null)
            {
                vrCamera.allowHDR = false;
                vrCamera.allowMSAA = enableAntiAliasing;
                
                // Optimize camera rendering
                vrCamera.opaqueSortMode = OpaqueSortMode.FrontToBack;
                vrCamera.transparencySortMode = TransparencySortMode.Orthographic;
            }
            
            // XR specific settings
            XRSettings.eyeTextureResolutionScale = currentRenderScale;
            
            // Occlusion culling
            if (enableOcclusionCulling)
            {
                vrCamera.useOcclusionCulling = true;
            }
        }
        
        private void ApplyURPOptimizations()
        {
            if (urpAsset == null) return;
            
            // Enable SRP Batcher for better draw call batching
            GraphicsSettings.useScriptableRenderPipelineBatching = enableSRPBatcher;
            
            // Configure URP settings for performance
            urpAsset.supportsHDR = false;
            
            // Reduce unnecessary features
            urpAsset.supportsCameraDepthTexture = true; // Needed for some VR effects
            urpAsset.supportsCameraOpaqueTexture = false; // Not needed for this project
            
            // Optimize camera renderer
            if (cameraData != null)
            {
                cameraData.renderShadows = shadowQuality > 0;
                cameraData.requiresColorOption = CameraOverrideOption.Off;
                cameraData.requiresDepthOption = CameraOverrideOption.Off;
            }
        }
        
        private void ApplyQuest3Optimizations()
        {
            // Quest 3 specific optimizations
            
            // Fixed Foveated Rendering (if available)
            if (OVRManager.instance != null)
            {
                OVRManager.instance.fixedFoveatedRenderingLevel = OVRManager.FixedFoveatedRenderingLevel.Medium;
                OVRManager.instance.dynamicFoveatedRendering = true;
            }
            
            // CPU optimizations
            QualitySettings.maxQueuedFrames = 1;
            
            // Memory optimizations
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
            
            // Physics optimizations
            Physics.defaultSolverIterations = 4; // Reduced from default 6
            Physics.defaultSolverVelocityIterations = 1; // Reduced from default 2
            
            // Audio optimizations
            AudioSettings.GetConfiguration().dspBufferSize = 1024; // Optimize for VR
        }
        
        private IEnumerator MonitorPerformance()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);
                
                UpdatePerformanceMetrics();
                
                if (enableDynamicResolution)
                {
                    AdjustDynamicResolution();
                }
                
                if (showPerformanceStats)
                {
                    LogPerformanceStats();
                }
            }
        }
        
        private void UpdatePerformanceMetrics()
        {
            frameTime = Time.unscaledDeltaTime;
            frameCount++;
            
            // Calculate average frame time over the last second
            if (Time.unscaledTime - lastFrameTimeCheck >= 1f)
            {
                averageFrameTime = (Time.unscaledTime - lastFrameTimeCheck) / frameCount;
                frameCount = 0;
                lastFrameTimeCheck = Time.unscaledTime;
            }
        }
        
        private void AdjustDynamicResolution()
        {
            if (isAdjustingResolution) return;
            
            float currentFrameRate = 1f / averageFrameTime;
            bool needsAdjustment = false;
            float newRenderScale = currentRenderScale;
            
            // If frame rate is too low, reduce resolution
            if (currentFrameRate < targetFrameRate - 5f && currentRenderScale > minRenderScale)
            {
                newRenderScale = Mathf.Max(minRenderScale, currentRenderScale - 0.1f);
                needsAdjustment = true;
            }
            // If frame rate is consistently high, increase resolution
            else if (currentFrameRate > targetFrameRate + 10f && currentRenderScale < maxRenderScale)
            {
                newRenderScale = Mathf.Min(maxRenderScale, currentRenderScale + 0.05f);
                needsAdjustment = true;
            }
            
            if (needsAdjustment)
            {
                StartCoroutine(AdjustRenderScale(newRenderScale));
            }
        }
        
        private IEnumerator AdjustRenderScale(float targetScale)
        {
            isAdjustingResolution = true;
            
            float startScale = currentRenderScale;
            float elapsed = 0f;
            float duration = 0.5f; // Smooth transition over 0.5 seconds
            
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                
                currentRenderScale = Mathf.Lerp(startScale, targetScale, t);
                XRSettings.eyeTextureResolutionScale = currentRenderScale;
                
                yield return null;
            }
            
            currentRenderScale = targetScale;
            XRSettings.eyeTextureResolutionScale = currentRenderScale;
            isAdjustingResolution = false;
            
            Debug.Log($"Render scale adjusted to: {currentRenderScale:F2}");
        }
        
        private void LogPerformanceStats()
        {
            float currentFPS = 1f / averageFrameTime;
            float frameTimeMs = averageFrameTime * 1000f;
            
            Debug.Log($"Performance Stats - FPS: {currentFPS:F1}, Frame Time: {frameTimeMs:F1}ms, Render Scale: {currentRenderScale:F2}");
        }
        
        public void SetTargetFrameRate(int fps)
        {
            targetFrameRate = fps;
            targetFrameTime = 1f / fps;
            Application.targetFrameRate = fps;
        }
        
        public void SetDynamicResolution(bool enabled)
        {
            enableDynamicResolution = enabled;
            
            if (!enabled)
            {
                currentRenderScale = maxRenderScale;
                XRSettings.eyeTextureResolutionScale = currentRenderScale;
            }
        }
        
        public void SetShadowQuality(int quality)
        {
            shadowQuality = Mathf.Clamp(quality, 0, 2);
            ApplyOptimizations();
        }
        
        public void ForceGarbageCollection()
        {
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
            Debug.Log("Garbage collection forced");
        }
        
        public float GetCurrentFPS()
        {
            return 1f / averageFrameTime;
        }
        
        public float GetCurrentFrameTime()
        {
            return averageFrameTime * 1000f; // in milliseconds
        }
        
        public float GetCurrentRenderScale()
        {
            return currentRenderScale;
        }
        
        public bool IsPerformanceTarget()
        {
            float currentFPS = GetCurrentFPS();
            return currentFPS >= targetFrameRate - 5f; // 5 FPS tolerance
        }
        
        // Performance profiling methods
        public void StartPerformanceProfile(string profileName)
        {
            UnityEngine.Profiling.Profiler.BeginSample(profileName);
        }
        
        public void EndPerformanceProfile()
        {
            UnityEngine.Profiling.Profiler.EndSample();
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                // Reduce performance when app is paused
                SetTargetFrameRate(30);
            }
            else
            {
                // Restore performance when app resumes
                SetTargetFrameRate(90);
            }
        }
        
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                // Force garbage collection when losing focus
                ForceGarbageCollection();
            }
        }
    }
}