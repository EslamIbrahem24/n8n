using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;
using EslamIdea.Interaction;

namespace EslamIdea.Core
{
    public class IVInsertionManager : MonoBehaviour
    {
        [Header("Procedure Steps")]
        public List<ProcedureStep> procedureSteps = new List<ProcedureStep>();
        public int currentStepIndex = 0;
        
        [Header("Patient Interaction")]
        public Transform patientArm;
        public Transform insertionSite;
        public bool patientConsentGiven = false;
        
        [Header("Medical Tools")]
        public InteractableObject tourniquet;
        public InteractableObject alcoholSwab;
        public InteractableObject ivCatheter;
        public InteractableObject tape;
        public InteractableObject dressing;
        
        [Header("Events")]
        public UnityEvent<int> OnStepCompleted;
        public UnityEvent<int> OnStepFailed;
        public UnityEvent OnProcedureCompleted;
        public UnityEvent<string> OnFeedbackProvided;
        
        [Header("Audio Feedback")]
        public AudioClip stepSuccessSound;
        public AudioClip stepErrorSound;
        public AudioClip procedureCompleteSound;
        
        private AudioSource audioSource;
        private bool isProcedureActive = false;
        private float procedureStartTime;
        private List<string> errors = new List<string>();
        
        [System.Serializable]
        public class ProcedureStep
        {
            public string stepName;
            public string description;
            public bool isCompleted = false;
            public bool isRequired = true;
            public float timeLimit = 60f;
            public List<string> requiredActions = new List<string>();
        }
        
        private void Start()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            
            InitializeProcedureSteps();
        }
        
        private void InitializeProcedureSteps()
        {
            procedureSteps.Clear();
            
            // Step 1: Apply tourniquet
            procedureSteps.Add(new ProcedureStep
            {
                stepName = "Apply Tourniquet",
                description = "Apply the tourniquet above the insertion site",
                requiredActions = new List<string> { "Tourniquet applied correctly" }
            });
            
            // Step 2: Clean insertion site
            procedureSteps.Add(new ProcedureStep
            {
                stepName = "Clean Insertion Site",
                description = "Clean the insertion site with alcohol swab for proper duration",
                requiredActions = new List<string> { "Site cleaned for 10-15 seconds" }
            });
            
            // Step 3: Insert IV catheter
            procedureSteps.Add(new ProcedureStep
            {
                stepName = "Insert IV Catheter",
                description = "Insert the IV catheter at the correct angle and depth",
                requiredActions = new List<string> { "Correct angle (15-30 degrees)", "Proper depth", "Blood return confirmed" }
            });
            
            // Step 4: Secure catheter
            procedureSteps.Add(new ProcedureStep
            {
                stepName = "Secure Catheter",
                description = "Apply dressing and secure with tape",
                requiredActions = new List<string> { "Dressing applied", "Tape secured properly" }
            });
            
            Debug.Log($"Initialized {procedureSteps.Count} procedure steps");
        }
        
        public void StartProcedure()
        {
            if (isProcedureActive) return;
            
            isProcedureActive = true;
            currentStepIndex = 0;
            procedureStartTime = Time.time;
            errors.Clear();
            
            // Reset all steps
            foreach (var step in procedureSteps)
            {
                step.isCompleted = false;
            }
            
            Debug.Log("IV Insertion procedure started");
            OnFeedbackProvided?.Invoke("Procedure started. Begin with step 1: Apply tourniquet.");
        }
        
        public void CompleteCurrentStep()
        {
            if (!isProcedureActive || currentStepIndex >= procedureSteps.Count) return;
            
            var currentStep = procedureSteps[currentStepIndex];
            currentStep.isCompleted = true;
            
            // Play success sound
            if (stepSuccessSound != null)
            {
                audioSource.PlayOneShot(stepSuccessSound);
            }
            
            OnStepCompleted?.Invoke(currentStepIndex);
            OnFeedbackProvided?.Invoke($"Step {currentStepIndex + 1} completed: {currentStep.stepName}");
            
            // Move to next step
            currentStepIndex++;
            
            if (currentStepIndex >= procedureSteps.Count)
            {
                CompleteProcedure();
            }
            else
            {
                var nextStep = procedureSteps[currentStepIndex];
                OnFeedbackProvided?.Invoke($"Next step: {nextStep.stepName} - {nextStep.description}");
            }
        }
        
        public void FailCurrentStep(string errorMessage)
        {
            if (!isProcedureActive || currentStepIndex >= procedureSteps.Count) return;
            
            var currentStep = procedureSteps[currentStepIndex];
            
            // Play error sound
            if (stepErrorSound != null)
            {
                audioSource.PlayOneShot(stepErrorSound);
            }
            
            errors.Add($"Step {currentStepIndex + 1}: {errorMessage}");
            OnStepFailed?.Invoke(currentStepIndex);
            OnFeedbackProvided?.Invoke($"Step failed: {errorMessage}. Please try again.");
        }
        
        private void CompleteProcedure()
        {
            isProcedureActive = false;
            float totalTime = Time.time - procedureStartTime;
            
            // Play completion sound
            if (procedureCompleteSound != null)
            {
                audioSource.PlayOneShot(procedureCompleteSound);
            }
            
            OnProcedureCompleted?.Invoke();
            
            // Generate performance report
            string report = GeneratePerformanceReport(totalTime);
            OnFeedbackProvided?.Invoke(report);
            
            Debug.Log("IV Insertion procedure completed");
        }
        
        private string GeneratePerformanceReport(float totalTime)
        {
            int completedSteps = 0;
            foreach (var step in procedureSteps)
            {
                if (step.isCompleted) completedSteps++;
            }
            
            float completionRate = (float)completedSteps / procedureSteps.Count * 100f;
            
            string report = $"Procedure completed!\n";
            report += $"Time: {totalTime:F1} seconds\n";
            report += $"Completion: {completionRate:F0}%\n";
            report += $"Steps completed: {completedSteps}/{procedureSteps.Count}\n";
            
            if (errors.Count > 0)
            {
                report += $"Errors: {errors.Count}\n";
                foreach (var error in errors)
                {
                    report += $"- {error}\n";
                }
            }
            
            return report;
        }
        
        public void CheckTourniquetApplication()
        {
            if (currentStepIndex != 0) return;
            
            // Check if tourniquet is properly applied
            if (tourniquet != null && tourniquet.IsCorrectlyPlaced())
            {
                CompleteCurrentStep();
            }
            else
            {
                FailCurrentStep("Tourniquet not applied correctly");
            }
        }
        
        public void CheckSiteCleaning()
        {
            if (currentStepIndex != 1) return;
            
            // Check if site was cleaned for proper duration
            if (alcoholSwab != null && alcoholSwab.IsCorrectlyPlaced())
            {
                CompleteCurrentStep();
            }
            else
            {
                FailCurrentStep("Insertion site not properly cleaned");
            }
        }
        
        public void CheckCatheterInsertion()
        {
            if (currentStepIndex != 2) return;
            
            // Check if catheter was inserted correctly
            if (ivCatheter != null && ivCatheter.IsCorrectlyPlaced())
            {
                CompleteCurrentStep();
            }
            else
            {
                FailCurrentStep("IV catheter not inserted correctly");
            }
        }
        
        public void CheckCatheterSecuring()
        {
            if (currentStepIndex != 3) return;
            
            // Check if catheter is properly secured
            if (dressing != null && dressing.IsCorrectlyPlaced() && 
                tape != null && tape.IsCorrectlyPlaced())
            {
                CompleteCurrentStep();
            }
            else
            {
                FailCurrentStep("Catheter not properly secured");
            }
        }
        
        public void SetPatientConsent(bool consent)
        {
            patientConsentGiven = consent;
            if (consent)
            {
                OnFeedbackProvided?.Invoke("Patient consent confirmed. You may proceed with the procedure.");
            }
            else
            {
                OnFeedbackProvided?.Invoke("Patient consent required before proceeding.");
            }
        }
        
        public bool IsProcedureActive()
        {
            return isProcedureActive;
        }
        
        public int GetCurrentStepIndex()
        {
            return currentStepIndex;
        }
        
        public ProcedureStep GetCurrentStep()
        {
            if (currentStepIndex < procedureSteps.Count)
            {
                return procedureSteps[currentStepIndex];
            }
            return null;
        }
        
        public void ResetProcedure()
        {
            isProcedureActive = false;
            currentStepIndex = 0;
            errors.Clear();
            
            foreach (var step in procedureSteps)
            {
                step.isCompleted = false;
            }
            
            OnFeedbackProvided?.Invoke("Procedure reset. Ready to start again.");
        }
    }
}