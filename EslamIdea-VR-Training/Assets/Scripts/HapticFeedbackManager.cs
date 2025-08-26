using UnityEngine;
using UnityEngine.XR;
using System.Collections;
using System.Collections.Generic;

namespace EslamIdea.VRTraining
{
    /// <summary>
    /// Manages haptic feedback for realistic sensations during VR interactions
    /// </summary>
    public class HapticFeedbackManager : MonoBehaviour
    {
        [Header("Haptic Settings")]
        [SerializeField] private float globalHapticStrength = 1.0f;
        [SerializeField] private bool enableHaptics = true;
        
        [Header("Feedback Intensities")]
        [Range(0f, 1f)]
        [SerializeField] private float hoverIntensity = 0.1f;
        [Range(0f, 1f)]
        [SerializeField] private float grabIntensity = 0.3f;
        [Range(0f, 1f)]
        [SerializeField] private float releaseIntensity = 0.2f;
        [Range(0f, 1f)]
        [SerializeField] private float errorIntensity = 0.8f;
        [Range(0f, 1f)]
        [SerializeField] private float successIntensity = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] private float ivInsertionIntensity = 0.6f;
        [Range(0f, 1f)]
        [SerializeField] private float heartbeatIntensity = 0.3f;
        
        [Header("Feedback Durations")]
        [SerializeField] private float hoverDuration = 0.05f;
        [SerializeField] private float grabDuration = 0.1f;
        [SerializeField] private float releaseDuration = 0.08f;
        [SerializeField] private float errorDuration = 0.3f;
        [SerializeField] private float successDuration = 0.2f;
        [SerializeField] private float ivInsertionDuration = 0.15f;
        
        // Device references
        private InputDevice leftController;
        private InputDevice rightController;
        private bool leftControllerConnected = false;
        private bool rightControllerConnected = false;
        
        // Haptic patterns
        private Dictionary<string, HapticPattern> hapticPatterns;
        
        // Coroutine tracking
        private Coroutine leftHapticCoroutine;
        private Coroutine rightHapticCoroutine;
        
        public struct HapticPattern
        {
            public float[] intensities;
            public float[] durations;
            public bool loop;
            
            public HapticPattern(float[] intensities, float[] durations, bool loop = false)
            {
                this.intensities = intensities;
                this.durations = durations;
                this.loop = loop;
            }
        }
        
        private void Start()
        {
            InitializeControllers();
            SetupHapticPatterns();
            StartCoroutine(MonitorControllerConnections());
        }
        
        private void InitializeControllers()
        {
            RefreshControllerReferences();
        }
        
        private void RefreshControllerReferences()
        {
            // Get left controller
            var leftControllers = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, leftControllers);
            if (leftControllers.Count > 0)
            {
                leftController = leftControllers[0];
                leftControllerConnected = leftController.isValid;
            }
            
            // Get right controller
            var rightControllers = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.RightHand, rightControllers);
            if (rightControllers.Count > 0)
            {
                rightController = rightControllers[0];
                rightControllerConnected = rightController.isValid;
            }
        }
        
        private IEnumerator MonitorControllerConnections()
        {
            while (true)
            {
                RefreshControllerReferences();
                yield return new WaitForSeconds(1f);
            }
        }
        
        private void SetupHapticPatterns()
        {
            hapticPatterns = new Dictionary<string, HapticPattern>();
            
            // Simple patterns
            hapticPatterns["click"] = new HapticPattern(
                new float[] { 0.5f },
                new float[] { 0.05f }
            );
            
            hapticPatterns["doubleClick"] = new HapticPattern(
                new float[] { 0.5f, 0f, 0.5f },
                new float[] { 0.05f, 0.05f, 0.05f }
            );
            
            hapticPatterns["pulse"] = new HapticPattern(
                new float[] { 0.3f, 0.6f, 0.3f },
                new float[] { 0.1f, 0.1f, 0.1f }
            );
            
            // Medical procedure patterns
            hapticPatterns["ivInsertion"] = new HapticPattern(
                new float[] { 0.2f, 0.8f, 0.4f, 0.1f },
                new float[] { 0.05f, 0.05f, 0.05f, 0.05f }
            );
            
            hapticPatterns["heartbeat"] = new HapticPattern(
                new float[] { 0.3f, 0.1f, 0.6f, 0.1f },
                new float[] { 0.1f, 0.2f, 0.1f, 0.6f },
                true // Loop
            );
            
            hapticPatterns["error"] = new HapticPattern(
                new float[] { 0.8f, 0.2f, 0.8f, 0.2f, 0.8f },
                new float[] { 0.1f, 0.05f, 0.1f, 0.05f, 0.1f }
            );
            
            hapticPatterns["success"] = new HapticPattern(
                new float[] { 0.2f, 0.4f, 0.6f, 0.8f, 0.6f, 0.4f, 0.2f },
                new float[] { 0.03f, 0.03f, 0.03f, 0.03f, 0.03f, 0.03f, 0.03f }
            );
        }
        
        public void TriggerHoverFeedback(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHaptic(handSide, hoverIntensity, hoverDuration);
        }
        
        public void TriggerGrabFeedback(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(handSide, "click");
        }
        
        public void TriggerReleaseFeedback(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHaptic(handSide, releaseIntensity, releaseDuration);
        }
        
        public void TriggerErrorFeedback()
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(HandTrackingManager.HandSide.Left, "error");
            TriggerHapticPattern(HandTrackingManager.HandSide.Right, "error");
        }
        
        public void TriggerSuccessFeedback()
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(HandTrackingManager.HandSide.Left, "success");
            TriggerHapticPattern(HandTrackingManager.HandSide.Right, "success");
        }
        
        public void TriggerIVInsertionFeedback(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(handSide, "ivInsertion");
        }
        
        public void TriggerHeartbeatFeedback(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(handSide, "heartbeat");
        }
        
        public void TriggerPulseFeedback(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(handSide, "pulse");
        }
        
        public void TriggerHaptic(HandTrackingManager.HandSide handSide, float intensity, float duration)
        {
            if (!enableHaptics) return;
            
            intensity = Mathf.Clamp01(intensity * globalHapticStrength);
            
            InputDevice targetController = GetController(handSide);
            if (targetController.isValid)
            {
                // Stop any existing haptic feedback on this hand
                StopHaptic(handSide);
                
                // Start new haptic feedback
                Coroutine hapticCoroutine = StartCoroutine(HapticCoroutine(targetController, intensity, duration));
                
                if (handSide == HandTrackingManager.HandSide.Left)
                    leftHapticCoroutine = hapticCoroutine;
                else
                    rightHapticCoroutine = hapticCoroutine;
            }
        }
        
        public void TriggerHapticPattern(HandTrackingManager.HandSide handSide, string patternName)
        {
            if (!enableHaptics || !hapticPatterns.ContainsKey(patternName)) return;
            
            HapticPattern pattern = hapticPatterns[patternName];
            InputDevice targetController = GetController(handSide);
            
            if (targetController.isValid)
            {
                // Stop any existing haptic feedback on this hand
                StopHaptic(handSide);
                
                // Start pattern
                Coroutine hapticCoroutine = StartCoroutine(HapticPatternCoroutine(targetController, pattern));
                
                if (handSide == HandTrackingManager.HandSide.Left)
                    leftHapticCoroutine = hapticCoroutine;
                else
                    rightHapticCoroutine = hapticCoroutine;
            }
        }
        
        public void StopHaptic(HandTrackingManager.HandSide handSide)
        {
            InputDevice targetController = GetController(handSide);
            if (targetController.isValid)
            {
                targetController.StopHaptics();
            }
            
            // Stop coroutine
            if (handSide == HandTrackingManager.HandSide.Left && leftHapticCoroutine != null)
            {
                StopCoroutine(leftHapticCoroutine);
                leftHapticCoroutine = null;
            }
            else if (handSide == HandTrackingManager.HandSide.Right && rightHapticCoroutine != null)
            {
                StopCoroutine(rightHapticCoroutine);
                rightHapticCoroutine = null;
            }
        }
        
        public void StopAllHaptics()
        {
            StopHaptic(HandTrackingManager.HandSide.Left);
            StopHaptic(HandTrackingManager.HandSide.Right);
        }
        
        private InputDevice GetController(HandTrackingManager.HandSide handSide)
        {
            return handSide == HandTrackingManager.HandSide.Left ? leftController : rightController;
        }
        
        private IEnumerator HapticCoroutine(InputDevice controller, float intensity, float duration)
        {
            HapticCapabilities capabilities;
            if (controller.TryGetHapticCapabilities(out capabilities) && capabilities.supportsImpulse)
            {
                controller.SendHapticImpulse(0, intensity, duration);
                yield return new WaitForSeconds(duration);
                controller.StopHaptics();
            }
        }
        
        private IEnumerator HapticPatternCoroutine(InputDevice controller, HapticPattern pattern)
        {
            HapticCapabilities capabilities;
            if (!controller.TryGetHapticCapabilities(out capabilities) || !capabilities.supportsImpulse)
                yield break;
            
            do
            {
                for (int i = 0; i < pattern.intensities.Length; i++)
                {
                    float intensity = Mathf.Clamp01(pattern.intensities[i] * globalHapticStrength);
                    float duration = pattern.durations[i];
                    
                    if (intensity > 0f)
                    {
                        controller.SendHapticImpulse(0, intensity, duration);
                    }
                    
                    yield return new WaitForSeconds(duration);
                }
            } while (pattern.loop);
            
            controller.StopHaptics();
        }
        
        // Specialized medical haptic effects
        public void SimulateVeinPalpation(HandTrackingManager.HandSide handSide, float veinProminence)
        {
            if (!enableHaptics) return;
            
            float intensity = Mathf.Lerp(0.1f, 0.4f, veinProminence);
            TriggerHaptic(handSide, intensity, 0.1f);
        }
        
        public void SimulateNeedleResistance(HandTrackingManager.HandSide handSide, float resistance)
        {
            if (!enableHaptics) return;
            
            float intensity = Mathf.Lerp(0.2f, 0.8f, resistance);
            TriggerHaptic(handSide, intensity, 0.05f);
        }
        
        public void SimulateBloodReturn(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHapticPattern(handSide, "pulse");
        }
        
        public void SimulateTourniquetPressure(HandTrackingManager.HandSide handSide)
        {
            if (!enableHaptics) return;
            TriggerHaptic(handSide, 0.6f, 0.2f);
        }
        
        // Settings
        public void SetGlobalHapticStrength(float strength)
        {
            globalHapticStrength = Mathf.Clamp01(strength);
        }
        
        public void SetHapticsEnabled(bool enabled)
        {
            enableHaptics = enabled;
            if (!enabled)
            {
                StopAllHaptics();
            }
        }
        
        public void CreateCustomPattern(string name, float[] intensities, float[] durations, bool loop = false)
        {
            hapticPatterns[name] = new HapticPattern(intensities, durations, loop);
        }
        
        public bool IsHapticSupported(HandTrackingManager.HandSide handSide)
        {
            InputDevice controller = GetController(handSide);
            if (controller.isValid)
            {
                HapticCapabilities capabilities;
                return controller.TryGetHapticCapabilities(out capabilities) && capabilities.supportsImpulse;
            }
            return false;
        }
        
        private void OnDestroy()
        {
            StopAllHaptics();
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                StopAllHaptics();
            }
        }
    }
}