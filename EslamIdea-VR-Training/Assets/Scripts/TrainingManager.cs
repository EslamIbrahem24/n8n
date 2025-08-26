using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections;
using System.Collections.Generic;

namespace EslamIdea.VRTraining
{
    /// <summary>
    /// Main training manager that controls the flow between different training modules
    /// </summary>
    public class TrainingManager : MonoBehaviour
    {
        [Header("Training Modules")]
        [SerializeField] private GameObject preProcedureModule;
        [SerializeField] private GameObject ivInsertionModule;
        [SerializeField] private GameObject documentationModule;
        
        [Header("XR Setup")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private Camera vrCamera;
        
        [Header("Mixed Reality Settings")]
        [SerializeField] private OVRPassthroughLayer passthroughLayer;
        [SerializeField] private OVRManager ovrManager;
        
        public enum TrainingModule
        {
            PreProcedure,
            IVInsertion,
            Documentation
        }
        
        [Header("Current State")]
        [SerializeField] private TrainingModule currentModule = TrainingModule.PreProcedure;
        
        private AIPatientController aiPatient;
        private HandTrackingManager handTrackingManager;
        private HapticFeedbackManager hapticManager;
        private PerformanceTracker performanceTracker;
        
        // Events
        public System.Action<TrainingModule> OnModuleChanged;
        public System.Action<string> OnFeedbackMessage;
        public System.Action<float> OnScoreUpdated;
        
        private void Awake()
        {
            InitializeComponents();
            SetupVREnvironment();
        }
        
        private void Start()
        {
            StartTraining();
        }
        
        private void InitializeComponents()
        {
            aiPatient = FindObjectOfType<AIPatientController>();
            handTrackingManager = FindObjectOfType<HandTrackingManager>();
            hapticManager = FindObjectOfType<HapticFeedbackManager>();
            performanceTracker = FindObjectOfType<PerformanceTracker>();
            
            if (performanceTracker == null)
            {
                performanceTracker = gameObject.AddComponent<PerformanceTracker>();
            }
        }
        
        private void SetupVREnvironment()
        {
            // Ensure VR is properly initialized
            if (xrOrigin == null)
            {
                xrOrigin = FindObjectOfType<XROrigin>();
            }
            
            // Setup Oculus specific features
            if (ovrManager == null)
            {
                ovrManager = FindObjectOfType<OVRManager>();
                if (ovrManager == null)
                {
                    GameObject ovrManagerGO = new GameObject("OVRManager");
                    ovrManager = ovrManagerGO.AddComponent<OVRManager>();
                }
            }
            
            // Configure for Quest 3 optimization
            ConfigureForQuest3();
        }
        
        private void ConfigureForQuest3()
        {
            // Set optimal settings for Quest 3
            Application.targetFrameRate = 90;
            QualitySettings.vSyncCount = 0;
            
            // Enable hand tracking
            if (ovrManager != null)
            {
                ovrManager.handTrackingSupport = OVRManager.HandTrackingSupport.ControllersAndHands;
                ovrManager.handTrackingFrequency = OVRManager.HandTrackingFrequency.HIGH;
            }
        }
        
        public void StartTraining()
        {
            Debug.Log("Starting Nurse IV Training Simulation");
            performanceTracker?.StartSession();
            TransitionToModule(TrainingModule.PreProcedure);
        }
        
        public void TransitionToModule(TrainingModule module)
        {
            // Disable current module
            DisableCurrentModule();
            
            // Update current module
            currentModule = module;
            
            // Enable new module and configure environment
            switch (module)
            {
                case TrainingModule.PreProcedure:
                    EnableMixedReality();
                    EnableModule(preProcedureModule);
                    OnFeedbackMessage?.Invoke("Welcome to IV Training. Let's start with pre-procedure preparation.");
                    break;
                    
                case TrainingModule.IVInsertion:
                    EnableFullVR();
                    EnableModule(ivInsertionModule);
                    OnFeedbackMessage?.Invoke("Now we'll practice the IV insertion procedure.");
                    break;
                    
                case TrainingModule.Documentation:
                    EnableMixedReality();
                    EnableModule(documentationModule);
                    OnFeedbackMessage?.Invoke("Finally, let's document the procedure.");
                    break;
            }
            
            OnModuleChanged?.Invoke(currentModule);
        }
        
        private void DisableCurrentModule()
        {
            if (preProcedureModule != null) preProcedureModule.SetActive(false);
            if (ivInsertionModule != null) ivInsertionModule.SetActive(false);
            if (documentationModule != null) documentationModule.SetActive(false);
        }
        
        private void EnableModule(GameObject module)
        {
            if (module != null)
            {
                module.SetActive(true);
            }
        }
        
        private void EnableMixedReality()
        {
            // Enable passthrough for mixed reality
            if (passthroughLayer != null)
            {
                passthroughLayer.enabled = true;
                passthroughLayer.textureOpacity = 0.0f; // Full passthrough
            }
            
            // Configure camera for MR
            if (vrCamera != null)
            {
                vrCamera.clearFlags = CameraClearFlags.SolidColor;
                vrCamera.backgroundColor = Color.clear;
            }
        }
        
        private void EnableFullVR()
        {
            // Disable passthrough for full VR
            if (passthroughLayer != null)
            {
                passthroughLayer.enabled = false;
            }
            
            // Configure camera for VR
            if (vrCamera != null)
            {
                vrCamera.clearFlags = CameraClearFlags.Skybox;
            }
        }
        
        public void CompleteCurrentModule()
        {
            performanceTracker?.CompleteModule(currentModule);
            
            switch (currentModule)
            {
                case TrainingModule.PreProcedure:
                    TransitionToModule(TrainingModule.IVInsertion);
                    break;
                    
                case TrainingModule.IVInsertion:
                    TransitionToModule(TrainingModule.Documentation);
                    break;
                    
                case TrainingModule.Documentation:
                    CompleteTraining();
                    break;
            }
        }
        
        private void CompleteTraining()
        {
            performanceTracker?.CompleteSession();
            OnFeedbackMessage?.Invoke("Training completed! Great job!");
            
            // Show final results
            StartCoroutine(ShowFinalResults());
        }
        
        private IEnumerator ShowFinalResults()
        {
            yield return new WaitForSeconds(2f);
            
            var results = performanceTracker?.GetSessionResults();
            if (results != null)
            {
                OnFeedbackMessage?.Invoke($"Final Score: {results.finalScore:F1}%");
                OnFeedbackMessage?.Invoke($"Time: {results.totalTime:F1} seconds");
                OnFeedbackMessage?.Invoke($"Errors: {results.totalErrors}");
            }
        }
        
        public void ProvideFeedback(string message, FeedbackType type = FeedbackType.Info)
        {
            OnFeedbackMessage?.Invoke(message);
            
            // Add haptic feedback for important messages
            if (type == FeedbackType.Error && hapticManager != null)
            {
                hapticManager.TriggerErrorFeedback();
            }
            else if (type == FeedbackType.Success && hapticManager != null)
            {
                hapticManager.TriggerSuccessFeedback();
            }
        }
        
        public void UpdateScore(float score)
        {
            OnScoreUpdated?.Invoke(score);
        }
        
        public TrainingModule GetCurrentModule()
        {
            return currentModule;
        }
        
        public bool IsInMixedReality()
        {
            return currentModule == TrainingModule.PreProcedure || 
                   currentModule == TrainingModule.Documentation;
        }
        
        public bool IsInFullVR()
        {
            return currentModule == TrainingModule.IVInsertion;
        }
    }
    
    public enum FeedbackType
    {
        Info,
        Warning,
        Error,
        Success
    }
}