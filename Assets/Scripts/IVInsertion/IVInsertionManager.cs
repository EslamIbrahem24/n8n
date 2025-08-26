using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using System.Collections;
using System.Collections.Generic;

namespace EslamIdea.IVInsertion
{
    public class IVInsertionManager : MonoBehaviour
    {
        [Header("Patient Setup")]
        [SerializeField] private GameObject patientArm;
        [SerializeField] private Transform insertionSite;
        [SerializeField] private Material armMaterial;
        [SerializeField] private Material veinMaterial;
        
        [Header("Medical Tools")]
        [SerializeField] private GameObject tourniquet;
        [SerializeField] private GameObject alcoholSwab;
        [SerializeField] private GameObject ivCatheter;
        [SerializeField] private GameObject dressing;
        [SerializeField] private GameObject tape;
        
        [Header("Hand Tracking")]
        [SerializeField] private XRDirectInteractor leftHandInteractor;
        [SerializeField] private XRDirectInteractor rightHandInteractor;
        [SerializeField] private Transform leftHandAnchor;
        [SerializeField] private Transform rightHandAnchor;
        
        [Header("Haptic Feedback")]
        [SerializeField] private XRController leftController;
        [SerializeField] private XRController rightController;
        [SerializeField] private float hapticIntensity = 0.5f;
        [SerializeField] private float hapticDuration = 0.1f;
        
        [Header("Procedure Steps")]
        [SerializeField] private IVProcedureStep[] procedureSteps;
        [SerializeField] private int currentStepIndex = 0;
        
        [Header("AI Guidance")]
        [SerializeField] private AIConversationManager conversationManager;
        [SerializeField] private AudioSource guidanceAudioSource;
        [SerializeField] private AudioClip[] guidanceClips;
        
        [Header("Performance Tracking")]
        [SerializeField] private float procedureStartTime;
        [SerializeField] private List<ProcedureError> errors = new List<ProcedureError>();
        [SerializeField] private bool procedureCompleted = false;
        
        private IVProcedureStep currentStep;
        private bool isInitialized = false;
        private Vector3 originalInsertionSite;
        private Color originalVeinColor;
        
        [System.Serializable]
        public class IVProcedureStep
        {
            public string stepName;
            public string description;
            public GameObject requiredTool;
            public bool isCompleted;
            public float timeLimit = 60f;
            public AudioClip guidanceAudio;
        }
        
        [System.Serializable]
        public class ProcedureError
        {
            public string errorDescription;
            public float timeOccurred;
            public ErrorSeverity severity;
        }
        
        public enum ErrorSeverity
        {
            Minor,
            Moderate,
            Critical
        }
        
        private void Start()
        {
            if (!isInitialized)
                Initialize();
        }
        
        public void Initialize()
        {
            if (isInitialized) return;
            
            SetupProcedureSteps();
            SetupHandTracking();
            SetupHapticFeedback();
            SetupPatientArm();
            
            procedureStartTime = Time.time;
            currentStepIndex = 0;
            currentStep = procedureSteps[0];
            
            isInitialized = true;
            
            // Start first step
            StartStep(0);
        }
        
        private void SetupProcedureSteps()
        {
            if (procedureSteps == null || procedureSteps.Length == 0)
            {
                procedureSteps = new IVProcedureStep[]
                {
                    new IVProcedureStep
                    {
                        stepName = "Patient Communication",
                        description = "Greet the patient and explain the procedure",
                        requiredTool = null,
                        guidanceAudio = GetGuidanceClip("communication")
                    },
                    new IVProcedureStep
                    {
                        stepName = "Apply Tourniquet",
                        description = "Apply tourniquet above the insertion site",
                        requiredTool = tourniquet,
                        guidanceAudio = GetGuidanceClip("tourniquet")
                    },
                    new IVProcedureStep
                    {
                        stepName = "Clean Insertion Site",
                        description = "Clean the insertion site with alcohol swab",
                        requiredTool = alcoholSwab,
                        guidanceAudio = GetGuidanceClip("cleaning")
                    },
                    new IVProcedureStep
                    {
                        stepName = "Insert IV Catheter",
                        description = "Insert the IV catheter at the correct angle",
                        requiredTool = ivCatheter,
                        guidanceAudio = GetGuidanceClip("insertion")
                    },
                    new IVProcedureStep
                    {
                        stepName = "Secure Dressing",
                        description = "Apply dressing and secure with tape",
                        requiredTool = dressing,
                        guidanceAudio = GetGuidanceClip("dressing")
                    }
                };
            }
        }
        
        private void SetupHandTracking()
        {
            if (leftHandInteractor == null)
                leftHandInteractor = FindObjectOfType<XRDirectInteractor>();
                
            if (rightHandInteractor == null)
                rightHandInteractor = FindObjectOfType<XRDirectInteractor>();
        }
        
        private void SetupHapticFeedback()
        {
            if (leftController == null)
                leftController = FindObjectOfType<XRController>();
                
            if (rightController == null)
                rightController = FindObjectOfType<XRController>();
        }
        
        private void SetupPatientArm()
        {
            if (patientArm != null)
            {
                originalInsertionSite = insertionSite.position;
                if (veinMaterial != null)
                    originalVeinColor = veinMaterial.color;
            }
        }
        
        private AudioClip GetGuidanceClip(string clipName)
        {
            if (guidanceClips == null) return null;
            
            foreach (var clip in guidanceClips)
            {
                if (clip.name.ToLower().Contains(clipName.ToLower()))
                    return clip;
            }
            return null;
        }
        
        private void StartStep(int stepIndex)
        {
            if (stepIndex >= procedureSteps.Length) return;
            
            currentStepIndex = stepIndex;
            currentStep = procedureSteps[stepIndex];
            
            // Play guidance audio
            if (currentStep.guidanceAudio != null && guidanceAudioSource != null)
            {
                guidanceAudioSource.PlayOneShot(currentStep.guidanceAudio);
            }
            
            // Highlight required tool if any
            if (currentStep.requiredTool != null)
            {
                HighlightTool(currentStep.requiredTool);
            }
            
            // Special handling for communication step
            if (stepIndex == 0)
            {
                StartCommunicationStep();
            }
        }
        
        private void StartCommunicationStep()
        {
            if (conversationManager != null)
            {
                // Enable conversation UI and start recording
                conversationManager.StartRecording();
            }
        }
        
        private void HighlightTool(GameObject tool)
        {
            // Add highlight effect to the tool
            var renderer = tool.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.SetColor("_EmissionColor", Color.yellow);
                renderer.material.EnableKeyword("_EMISSION");
            }
        }
        
        private void UnhighlightTool(GameObject tool)
        {
            var renderer = tool.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.DisableKeyword("_EMISSION");
            }
        }
        
        public void CompleteStep(int stepIndex)
        {
            if (stepIndex != currentStepIndex) return;
            
            currentStep.isCompleted = true;
            UnhighlightTool(currentStep.requiredTool);
            
            // Provide haptic feedback
            TriggerHapticFeedback(hapticIntensity, hapticDuration);
            
            // Move to next step
            if (currentStepIndex < procedureSteps.Length - 1)
            {
                StartStep(currentStepIndex + 1);
            }
            else
            {
                CompleteProcedure();
            }
        }
        
        private void CompleteProcedure()
        {
            procedureCompleted = true;
            float totalTime = Time.time - procedureStartTime;
            
            // Calculate performance score
            int completedSteps = 0;
            foreach (var step in procedureSteps)
            {
                if (step.isCompleted) completedSteps++;
            }
            
            float score = (float)completedSteps / procedureSteps.Length * 100f;
            
            Debug.Log($"Procedure completed! Score: {score:F1}%, Time: {totalTime:F1}s, Errors: {errors.Count}");
            
            // Notify game manager
            var gameManager = FindObjectOfType<Core.GameManager>();
            if (gameManager != null)
            {
                gameManager.CompleteModule(Core.SimulationModule.IVInsertion);
            }
        }
        
        public void RecordError(string errorDescription, ErrorSeverity severity)
        {
            var error = new ProcedureError
            {
                errorDescription = errorDescription,
                timeOccurred = Time.time - procedureStartTime,
                severity = severity
            };
            
            errors.Add(error);
            
            // Provide haptic feedback for errors
            TriggerHapticFeedback(hapticIntensity * 2f, hapticDuration * 2f);
            
            Debug.LogWarning($"Procedure Error: {errorDescription} (Severity: {severity})");
        }
        
        private void TriggerHapticFeedback(float intensity, float duration)
        {
            if (leftController != null)
            {
                leftController.SendHapticImpulse(intensity, duration);
            }
            
            if (rightController != null)
            {
                rightController.SendHapticImpulse(intensity, duration);
            }
        }
        
        // Public methods for external interaction
        public void OnTourniquetApplied()
        {
            if (currentStepIndex == 1) // Tourniquet step
            {
                CompleteStep(1);
            }
        }
        
        public void OnAlcoholSwabUsed()
        {
            if (currentStepIndex == 2) // Cleaning step
            {
                CompleteStep(2);
            }
        }
        
        public void OnCatheterInserted()
        {
            if (currentStepIndex == 3) // Insertion step
            {
                CompleteStep(3);
            }
        }
        
        public void OnDressingApplied()
        {
            if (currentStepIndex == 4) // Dressing step
            {
                CompleteStep(4);
            }
        }
        
        public void OnCommunicationComplete()
        {
            if (currentStepIndex == 0) // Communication step
            {
                CompleteStep(0);
            }
        }
        
        // Getters for performance tracking
        public float GetProcedureTime()
        {
            return Time.time - procedureStartTime;
        }
        
        public int GetCompletedSteps()
        {
            int count = 0;
            foreach (var step in procedureSteps)
            {
                if (step.isCompleted) count++;
            }
            return count;
        }
        
        public List<ProcedureError> GetErrors()
        {
            return new List<ProcedureError>(errors);
        }
        
        public bool IsProcedureCompleted()
        {
            return procedureCompleted;
        }
    }
}