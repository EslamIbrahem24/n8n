using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using EslamIdea.Core;
using EslamIdea.Interaction;
using EslamIdea.AI;

namespace EslamIdea.Modules
{
    public class IVInsertionModule : MonoBehaviour
    {
        [Header("Module Configuration")]
        public bool enableStepValidation = true;
        public float stepTimeout = 30f;
        public bool enableAIcoaching = true;
        
        [Header("Procedure Steps")]
        public List<ProcedureStep> procedureSteps;
        public int currentStepIndex = 0;
        
        [Header("Patient References")]
        public Transform patientArm;
        public Transform insertionSite;
        public Transform tourniquetPosition;
        public Transform swabPosition;
        
        [Header("Medical Tools")]
        public GameObject tourniquet;
        public GameObject alcoholSwab;
        public GameObject ivCatheter;
        public GameObject dressing;
        public GameObject tape;
        
        [Header("AI Feedback")]
        public AudioSource aiCoachAudio;
        public List<AudioClip> stepInstructions;
        public List<AudioClip> correctionFeedback;
        public List<AudioClip> successFeedback;
        
        [Header("Visual Feedback")]
        public Material armMaterial;
        public Material veinMaterial;
        public GameObject bloodEffect;
        public GameObject successEffect;
        
        private HandTrackingManager handTracking;
        private ConversationalAI patientAI;
        private ProcedureStep currentStep;
        private bool moduleActive = false;
        private float stepStartTime;
        private Dictionary<ProcedureStepType, bool> completedSteps;
        
        public enum ProcedureStepType
        {
            TourniquetApplication,
            SitePreparation,
            CatheterInsertion,
            NeedleRemoval,
            DressingApplication,
            TapeApplication
        }
        
        [System.Serializable]
        public class ProcedureStep
        {
            public ProcedureStepType stepType;
            public string description;
            public float requiredDuration;
            public Vector3 targetPosition;
            public float targetAngle;
            public bool requiresHandTracking;
            public AudioClip instructionAudio;
        }
        
        private void Start()
        {
            InitializeModule();
        }
        
        private void InitializeModule()
        {
            // Get required components
            handTracking = FindObjectOfType<HandTrackingManager>();
            patientAI = FindObjectOfType<ConversationalAI>();
            
            // Initialize procedure steps
            SetupProcedureSteps();
            
            // Initialize step completion tracking
            completedSteps = new Dictionary<ProcedureStepType, bool>();
            foreach (ProcedureStepType stepType in System.Enum.GetValues(typeof(ProcedureStepType)))
            {
                completedSteps[stepType] = false;
            }
            
            // Wait for conversation completion before starting procedure
            StartCoroutine(WaitForConversationCompletion());
        }
        
        private void SetupProcedureSteps()
        {
            procedureSteps = new List<ProcedureStep>
            {
                new ProcedureStep
                {
                    stepType = ProcedureStepType.TourniquetApplication,
                    description = "Apply tourniquet above insertion site",
                    requiredDuration = 2.0f,
                    targetPosition = tourniquetPosition.position,
                    targetAngle = 0f,
                    requiresHandTracking = true,
                    instructionAudio = stepInstructions.Count > 0 ? stepInstructions[0] : null
                },
                new ProcedureStep
                {
                    stepType = ProcedureStepType.SitePreparation,
                    description = "Clean insertion site with alcohol swab",
                    requiredDuration = 5.0f,
                    targetPosition = swabPosition.position,
                    targetAngle = 0f,
                    requiresHandTracking = true,
                    instructionAudio = stepInstructions.Count > 1 ? stepInstructions[1] : null
                },
                new ProcedureStep
                {
                    stepType = ProcedureStepType.CatheterInsertion,
                    description = "Insert IV catheter at correct angle",
                    requiredDuration = 3.0f,
                    targetPosition = insertionSite.position,
                    targetAngle = 15f,
                    requiresHandTracking = true,
                    instructionAudio = stepInstructions.Count > 2 ? stepInstructions[2] : null
                },
                new ProcedureStep
                {
                    stepType = ProcedureStepType.NeedleRemoval,
                    description = "Remove needle and advance catheter",
                    requiredDuration = 2.0f,
                    targetPosition = insertionSite.position,
                    targetAngle = 0f,
                    requiresHandTracking = true,
                    instructionAudio = stepInstructions.Count > 3 ? stepInstructions[3] : null
                },
                new ProcedureStep
                {
                    stepType = ProcedureStepType.DressingApplication,
                    description = "Apply sterile dressing",
                    requiredDuration = 3.0f,
                    targetPosition = insertionSite.position,
                    targetAngle = 0f,
                    requiresHandTracking = true,
                    instructionAudio = stepInstructions.Count > 4 ? stepInstructions[4] : null
                },
                new ProcedureStep
                {
                    stepType = ProcedureStepType.TapeApplication,
                    description = "Secure catheter with tape",
                    requiredDuration = 2.0f,
                    targetPosition = insertionSite.position,
                    targetAngle = 0f,
                    requiresHandTracking = true,
                    instructionAudio = stepInstructions.Count > 5 ? stepInstructions[5] : null
                }
            };
        }
        
        private IEnumerator WaitForConversationCompletion()
        {
            while (patientAI == null || !patientAI.IsConversationComplete())
            {
                yield return new WaitForSeconds(0.5f);
            }
            
            // Start the IV insertion procedure
            StartProcedure();
        }
        
        private void StartProcedure()
        {
            moduleActive = true;
            currentStepIndex = 0;
            currentStep = procedureSteps[currentStepIndex];
            
            // Play first step instruction
            PlayStepInstruction(currentStep);
            
            // Start step timer
            stepStartTime = Time.time;
            
            Debug.Log($"Starting IV insertion procedure. Step 1: {currentStep.description}");
        }
        
        private void Update()
        {
            if (!moduleActive || currentStep == null) return;
            
            // Check for step timeout
            if (Time.time - stepStartTime > stepTimeout)
            {
                OnStepTimeout();
                return;
            }
            
            // Update current step
            UpdateCurrentStep();
        }
        
        private void UpdateCurrentStep()
        {
            switch (currentStep.stepType)
            {
                case ProcedureStepType.TourniquetApplication:
                    UpdateTourniquetStep();
                    break;
                case ProcedureStepType.SitePreparation:
                    UpdateSitePreparationStep();
                    break;
                case ProcedureStepType.CatheterInsertion:
                    UpdateCatheterInsertionStep();
                    break;
                case ProcedureStepType.NeedleRemoval:
                    UpdateNeedleRemovalStep();
                    break;
                case ProcedureStepType.DressingApplication:
                    UpdateDressingStep();
                    break;
                case ProcedureStepType.TapeApplication:
                    UpdateTapeStep();
                    break;
            }
        }
        
        private void UpdateTourniquetStep()
        {
            // Check if tourniquet is properly positioned
            if (handTracking != null && handTracking.IsHandTracked(HandTrackingManager.HandSide.Right))
            {
                Vector3 handPosition = handTracking.GetHandPosition(HandTrackingManager.HandSide.Right);
                float distance = Vector3.Distance(handPosition, currentStep.targetPosition);
                
                if (distance < 0.1f && handTracking.GetCurrentGesture(HandTrackingManager.HandSide.Right) == HandTrackingManager.HandGesture.Grab)
                {
                    // Tourniquet applied correctly
                    OnStepCompleted();
                }
            }
        }
        
        private void UpdateSitePreparationStep()
        {
            // Check if alcohol swab is being used correctly
            if (handTracking != null && handTracking.IsHandTracked(HandTrackingManager.HandSide.Right))
            {
                Vector3 handPosition = handTracking.GetHandPosition(HandTrackingManager.HandSide.Right);
                float distance = Vector3.Distance(handPosition, currentStep.targetPosition);
                
                if (distance < 0.05f && handTracking.GetCurrentGesture(HandTrackingManager.HandSide.Right) == HandTrackingManager.HandGesture.Pinch)
                {
                    // Start swabbing timer
                    StartCoroutine(SwabbingTimer());
                }
            }
        }
        
        private IEnumerator SwabbingTimer()
        {
            float swabbingTime = 0f;
            while (swabbingTime < currentStep.requiredDuration)
            {
                // Check if user is still swabbing
                if (handTracking != null && handTracking.IsHandTracked(HandTrackingManager.HandSide.Right))
                {
                    Vector3 handPosition = handTracking.GetHandPosition(HandTrackingManager.HandSide.Right);
                    float distance = Vector3.Distance(handPosition, currentStep.targetPosition);
                    
                    if (distance > 0.1f)
                    {
                        // User stopped swabbing too early
                        OnStepFailed("Please continue swabbing the site for the full duration.");
                        yield break;
                    }
                }
                
                swabbingTime += Time.deltaTime;
                yield return null;
            }
            
            // Swabbing completed successfully
            OnStepCompleted();
        }
        
        private void UpdateCatheterInsertionStep()
        {
            // Check catheter angle and position
            if (handTracking != null && handTracking.IsHandTracked(HandTrackingManager.HandSide.Right))
            {
                Vector3 handPosition = handTracking.GetHandPosition(HandTrackingManager.HandSide.Right);
                float distance = Vector3.Distance(handPosition, currentStep.targetPosition);
                
                if (distance < 0.02f)
                {
                    // Check insertion angle
                    Quaternion handRotation = handTracking.GetHandRotation(HandTrackingManager.HandSide.Right);
                    float currentAngle = Mathf.Abs(handRotation.eulerAngles.z);
                    float targetAngle = currentStep.targetAngle;
                    
                    if (Mathf.Abs(currentAngle - targetAngle) < 10f)
                    {
                        // Correct angle, proceed with insertion
                        StartCoroutine(CatheterInsertionSequence());
                    }
                    else
                    {
                        // Provide angle correction feedback
                        if (enableAIcoaching)
                        {
                            PlayCorrectionFeedback("Adjust the catheter angle to approximately 15 degrees.");
                        }
                    }
                }
            }
        }
        
        private IEnumerator CatheterInsertionSequence()
        {
            // Simulate catheter insertion
            yield return new WaitForSeconds(1.0f);
            
            // Check for successful insertion
            if (Random.Range(0f, 1f) > 0.2f) // 80% success rate
            {
                OnStepCompleted();
            }
            else
            {
                OnStepFailed("Insertion unsuccessful. Please try again with proper technique.");
            }
        }
        
        private void UpdateNeedleRemovalStep()
        {
            // Simulate needle removal
            if (handTracking != null && handTracking.GetCurrentGesture(HandTrackingManager.HandSide.Right) == HandTrackingManager.HandGesture.Pinch)
            {
                StartCoroutine(NeedleRemovalSequence());
            }
        }
        
        private IEnumerator NeedleRemovalSequence()
        {
            yield return new WaitForSeconds(1.0f);
            OnStepCompleted();
        }
        
        private void UpdateDressingStep()
        {
            // Check if dressing is applied
            if (handTracking != null && handTracking.IsHandTracked(HandTrackingManager.HandSide.Right))
            {
                Vector3 handPosition = handTracking.GetHandPosition(HandTrackingManager.HandSide.Right);
                float distance = Vector3.Distance(handPosition, currentStep.targetPosition);
                
                if (distance < 0.05f && handTracking.GetCurrentGesture(HandTrackingManager.HandSide.Right) == HandTrackingManager.HandGesture.Grab)
                {
                    OnStepCompleted();
                }
            }
        }
        
        private void UpdateTapeStep()
        {
            // Check if tape is applied
            if (handTracking != null && handTracking.IsHandTracked(HandTrackingManager.HandSide.Right))
            {
                Vector3 handPosition = handTracking.GetHandPosition(HandTrackingManager.HandSide.Right);
                float distance = Vector3.Distance(handPosition, currentStep.targetPosition);
                
                if (distance < 0.05f && handTracking.GetCurrentGesture(HandTrackingManager.HandSide.Right) == HandTrackingManager.HandGesture.Grab)
                {
                    OnStepCompleted();
                }
            }
        }
        
        private void OnStepCompleted()
        {
            completedSteps[currentStep.stepType] = true;
            
            // Play success feedback
            PlaySuccessFeedback();
            
            // Trigger haptic feedback
            if (handTracking != null)
            {
                handTracking.TriggerHapticFeedback(HandTrackingManager.HandSide.Right, 0.8f, 0.2f);
            }
            
            // Move to next step
            MoveToNextStep();
        }
        
        private void OnStepFailed(string reason)
        {
            Debug.Log($"Step failed: {reason}");
            
            // Play correction feedback
            PlayCorrectionFeedback(reason);
            
            // Reset step timer
            stepStartTime = Time.time;
        }
        
        private void OnStepTimeout()
        {
            OnStepFailed("Step timed out. Please complete the step within the allocated time.");
        }
        
        private void MoveToNextStep()
        {
            currentStepIndex++;
            
            if (currentStepIndex < procedureSteps.Count)
            {
                // Move to next step
                currentStep = procedureSteps[currentStepIndex];
                stepStartTime = Time.time;
                
                // Play next step instruction
                PlayStepInstruction(currentStep);
                
                Debug.Log($"Moving to step {currentStepIndex + 1}: {currentStep.description}");
            }
            else
            {
                // All steps completed
                OnProcedureCompleted();
            }
        }
        
        private void OnProcedureCompleted()
        {
            moduleActive = false;
            Debug.Log("IV insertion procedure completed successfully!");
            
            // Show success effect
            if (successEffect != null)
            {
                successEffect.SetActive(true);
            }
            
            // Notify game manager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CompleteCurrentModule();
            }
        }
        
        private void PlayStepInstruction(ProcedureStep step)
        {
            if (aiCoachAudio != null && step.instructionAudio != null)
            {
                aiCoachAudio.clip = step.instructionAudio;
                aiCoachAudio.Play();
            }
        }
        
        private void PlayCorrectionFeedback(string message)
        {
            if (aiCoachAudio != null && correctionFeedback.Count > 0)
            {
                aiCoachAudio.clip = correctionFeedback[Random.Range(0, correctionFeedback.Count)];
                aiCoachAudio.Play();
            }
            
            Debug.Log($"AI Coach: {message}");
        }
        
        private void PlaySuccessFeedback()
        {
            if (aiCoachAudio != null && successFeedback.Count > 0)
            {
                aiCoachAudio.clip = successFeedback[Random.Range(0, successFeedback.Count)];
                aiCoachAudio.Play();
            }
        }
        
        public bool IsStepCompleted(ProcedureStepType stepType)
        {
            return completedSteps.ContainsKey(stepType) && completedSteps[stepType];
        }
        
        public float GetProcedureProgress()
        {
            int completedCount = 0;
            foreach (bool completed in completedSteps.Values)
            {
                if (completed) completedCount++;
            }
            
            return (float)completedCount / completedSteps.Count;
        }
    }
}