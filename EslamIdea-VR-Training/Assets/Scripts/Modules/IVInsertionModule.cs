using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace EslamIdea.VRTraining.Modules
{
    /// <summary>
    /// Module 2: IV Insertion Procedure in Full VR
    /// </summary>
    public class IVInsertionModule : MonoBehaviour
    {
        [Header("VR Environment")]
        [SerializeField] private GameObject vrHospitalRoom;
        [SerializeField] private GameObject vrPatientBed;
        [SerializeField] private Transform patientArmPosition;
        [SerializeField] private Camera vrCamera;
        
        [Header("Patient Arm")]
        [SerializeField] private GameObject detailedPatientArm;
        [SerializeField] private VeinSystem veinSystem;
        [SerializeField] private Transform ivInsertionSite;
        
        [Header("Medical Tools")]
        [SerializeField] private GameObject tourniquetPrefab;
        [SerializeField] private GameObject alcoholSwabPrefab;
        [SerializeField] private GameObject ivCatheterPrefab;
        [SerializeField] private GameObject tapeStripPrefab;
        [SerializeField] private GameObject gaugePrefab;
        
        [Header("Procedure Settings")]
        [SerializeField] private float procedureTimeLimit = 300f; // 5 minutes
        [SerializeField] private float insertionAccuracyThreshold = 0.02f; // 2cm
        [SerializeField] private float insertionAngleTolerance = 15f; // degrees
        
        // Procedure state
        private IVProcedureState currentState = IVProcedureState.NotStarted;
        private List<IVProcedureStep> procedureSteps;
        private int currentStepIndex = 0;
        private bool moduleCompleted = false;
        private float procedureStartTime;
        
        // Tool references
        private IVTourniquet activeTourniquet;
        private AlcoholSwab activeSwab;
        private IVCatheter activeCatheter;
        private GameObject appliedTape;
        private bool tourniquetApplied = false;
        private bool siteSwabbed = false;
        private bool ivInserted = false;
        private bool procedureCompleted = false;
        
        // Components
        private TrainingManager trainingManager;
        private PerformanceTracker performanceTracker;
        private HandTrackingManager handTrackingManager;
        private HapticFeedbackManager hapticManager;
        private AIPatientController aiPatient;
        
        // Events
        public System.Action<IVProcedureStep> OnStepStarted;
        public System.Action<IVProcedureStep> OnStepCompleted;
        public System.Action<bool> OnIVInsertionAttempt;
        public System.Action OnModuleCompleted;
        
        public enum IVProcedureState
        {
            NotStarted,
            ConversationPhase,
            TourniquetApplication,
            SiteCleaning,
            IVInsertion,
            SecuringCatheter,
            Completed,
            Failed
        }
        
        [System.Serializable]
        public class IVProcedureStep
        {
            public string stepName;
            public string description;
            public string instructions;
            public IVProcedureState requiredState;
            public bool isCompleted;
            public float timeStarted;
            public float timeCompleted;
            public int maxScore;
            public int currentScore;
            public List<string> commonErrors;
        }
        
        private void Awake()
        {
            InitializeComponents();
            SetupProcedureSteps();
        }
        
        private void Start()
        {
            StartCoroutine(InitializeModule());
        }
        
        private void InitializeComponents()
        {
            trainingManager = FindObjectOfType<TrainingManager>();
            performanceTracker = FindObjectOfType<PerformanceTracker>();
            handTrackingManager = FindObjectOfType<HandTrackingManager>();
            hapticManager = FindObjectOfType<HapticFeedbackManager>();
        }
        
        private void SetupProcedureSteps()
        {
            procedureSteps = new List<IVProcedureStep>
            {
                new IVProcedureStep
                {
                    stepName = "Patient Communication",
                    description = "Communicate with the patient about the procedure",
                    instructions = "Greet the patient, introduce yourself, explain the IV procedure, and obtain consent",
                    requiredState = IVProcedureState.ConversationPhase,
                    maxScore = 25,
                    commonErrors = new List<string> { "Skipped introduction", "Did not explain procedure", "Did not obtain consent" }
                },
                new IVProcedureStep
                {
                    stepName = "Apply Tourniquet",
                    description = "Apply tourniquet to make veins more visible",
                    instructions = "Apply the tourniquet 4-6 inches above the insertion site",
                    requiredState = IVProcedureState.TourniquetApplication,
                    maxScore = 20,
                    commonErrors = new List<string> { "Tourniquet too tight", "Tourniquet too loose", "Wrong placement" }
                },
                new IVProcedureStep
                {
                    stepName = "Clean Insertion Site",
                    description = "Clean the skin with alcohol swab",
                    instructions = "Use alcohol swab to clean the insertion site in a circular motion for 30 seconds",
                    requiredState = IVProcedureState.SiteCleaning,
                    maxScore = 20,
                    commonErrors = new List<string> { "Insufficient cleaning", "Wrong cleaning pattern", "Contaminated site" }
                },
                new IVProcedureStep
                {
                    stepName = "Insert IV Catheter",
                    description = "Insert the IV catheter into the vein",
                    instructions = "Insert catheter at 15-30 degree angle, watch for blood return, advance catheter",
                    requiredState = IVProcedureState.IVInsertion,
                    maxScore = 30,
                    commonErrors = new List<string> { "Wrong angle", "Missed vein", "Advanced needle too far", "No blood return" }
                },
                new IVProcedureStep
                {
                    stepName = "Secure Catheter",
                    description = "Secure the catheter with tape and dressing",
                    instructions = "Remove needle, secure catheter with tape, apply sterile dressing",
                    requiredState = IVProcedureState.SecuringCatheter,
                    maxScore = 15,
                    commonErrors = new List<string> { "Catheter not secured", "Improper taping", "Contamination" }
                }
            };
        }
        
        private IEnumerator InitializeModule()
        {
            Debug.Log("Initializing IV Insertion Module (Full VR)");
            
            // Setup VR environment
            SetupVREnvironment();
            
            // Spawn patient arm
            SpawnPatientArm();
            
            // Spawn medical tools
            SpawnMedicalTools();
            
            yield return new WaitForSeconds(2f);
            
            // Start AI patient interaction
            StartPatientInteraction();
        }
        
        private void SetupVREnvironment()
        {
            if (vrHospitalRoom != null)
            {
                vrHospitalRoom.SetActive(true);
            }
            
            if (vrPatientBed != null)
            {
                vrPatientBed.SetActive(true);
            }
        }
        
        private void SpawnPatientArm()
        {
            if (detailedPatientArm != null && patientArmPosition != null)
            {
                GameObject arm = Instantiate(detailedPatientArm, patientArmPosition.position, patientArmPosition.rotation);
                
                veinSystem = arm.GetComponent<VeinSystem>();
                if (veinSystem == null)
                {
                    veinSystem = arm.AddComponent<VeinSystem>();
                }
                
                // Find insertion site
                ivInsertionSite = arm.transform.Find("InsertionSite");
                if (ivInsertionSite == null)
                {
                    GameObject insertionSiteObj = new GameObject("InsertionSite");
                    insertionSiteObj.transform.SetParent(arm.transform);
                    insertionSiteObj.transform.localPosition = new Vector3(0, 0, 0);
                    ivInsertionSite = insertionSiteObj.transform;
                }
            }
        }
        
        private void SpawnMedicalTools()
        {
            Vector3 toolsPosition = vrCamera.transform.position + vrCamera.transform.forward * 0.5f + vrCamera.transform.right * -0.3f;
            
            // Spawn tourniquet
            if (tourniquetPrefab != null)
            {
                GameObject tourniquetObj = Instantiate(tourniquetPrefab, toolsPosition, Quaternion.identity);
                activeTourniquet = tourniquetObj.GetComponent<IVTourniquet>();
                if (activeTourniquet == null)
                {
                    activeTourniquet = tourniquetObj.AddComponent<IVTourniquet>();
                }
                activeTourniquet.Initialize(this);
            }
            
            // Spawn alcohol swab
            if (alcoholSwabPrefab != null)
            {
                GameObject swabObj = Instantiate(alcoholSwabPrefab, toolsPosition + Vector3.right * 0.1f, Quaternion.identity);
                activeSwab = swabObj.GetComponent<AlcoholSwab>();
                if (activeSwab == null)
                {
                    activeSwab = swabObj.AddComponent<AlcoholSwab>();
                }
                activeSwab.Initialize(this);
            }
            
            // Spawn IV catheter
            if (ivCatheterPrefab != null)
            {
                GameObject catheterObj = Instantiate(ivCatheterPrefab, toolsPosition + Vector3.right * 0.2f, Quaternion.identity);
                activeCatheter = catheterObj.GetComponent<IVCatheter>();
                if (activeCatheter == null)
                {
                    activeCatheter = catheterObj.AddComponent<IVCatheter>();
                }
                activeCatheter.Initialize(this, veinSystem);
            }
        }
        
        private void StartPatientInteraction()
        {
            currentState = IVProcedureState.ConversationPhase;
            procedureStartTime = Time.time;
            
            if (performanceTracker != null)
            {
                performanceTracker.StartModule(TrainingManager.TrainingModule.IVInsertion);
            }
            
            // Spawn AI patient
            aiPatient = FindObjectOfType<AIPatientController>();
            if (aiPatient == null)
            {
                // Create AI patient if not found
                GameObject patientObj = new GameObject("AI Patient");
                aiPatient = patientObj.AddComponent<AIPatientController>();
            }
            
            StartCoroutine(InitialPatientGreeting());
        }
        
        private IEnumerator InitialPatientGreeting()
        {
            yield return new WaitForSeconds(1f);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("The patient is waiting. Start by greeting them and explaining the procedure.", FeedbackType.Info);
            }
            
            // AI patient shows nervous behavior
            if (aiPatient != null)
            {
                // Patient will respond to user speech
            }
            
            StartNextStep();
        }
        
        private void StartNextStep()
        {
            if (currentStepIndex >= procedureSteps.Count)
            {
                CompleteModule();
                return;
            }
            
            var currentStep = procedureSteps[currentStepIndex];
            currentStep.timeStarted = Time.time;
            currentState = currentStep.requiredState;
            
            OnStepStarted?.Invoke(currentStep);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Step {currentStepIndex + 1}: {currentStep.stepName}", FeedbackType.Info);
                trainingManager.ProvideFeedback(currentStep.instructions, FeedbackType.Info);
            }
            
            StartCoroutine(MonitorStepCompletion(currentStep));
        }
        
        private IEnumerator MonitorStepCompletion(IVProcedureStep step)
        {
            while (!step.isCompleted && !moduleCompleted)
            {
                CheckStepProgress(step);
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        private void CheckStepProgress(IVProcedureStep step)
        {
            switch (step.requiredState)
            {
                case IVProcedureState.ConversationPhase:
                    CheckConversationProgress(step);
                    break;
                case IVProcedureState.TourniquetApplication:
                    CheckTourniquetProgress(step);
                    break;
                case IVProcedureState.SiteCleaning:
                    CheckCleaningProgress(step);
                    break;
                case IVProcedureState.IVInsertion:
                    CheckInsertionProgress(step);
                    break;
                case IVProcedureState.SecuringCatheter:
                    CheckSecuringProgress(step);
                    break;
            }
        }
        
        private void CheckConversationProgress(IVProcedureStep step)
        {
            // Check if AI patient has given consent
            if (aiPatient != null && aiPatient.HasGivenConsent())
            {
                CompleteStep(step, "Patient communication completed successfully");
            }
        }
        
        private void CheckTourniquetProgress(IVProcedureStep step)
        {
            if (tourniquetApplied && activeTourniquet != null && activeTourniquet.IsProperlyApplied())
            {
                CompleteStep(step, "Tourniquet applied correctly");
                
                // Make veins more visible
                if (veinSystem != null)
                {
                    veinSystem.SetVisibility(true);
                }
            }
        }
        
        private void CheckCleaningProgress(IVProcedureStep step)
        {
            if (siteSwabbed && activeSwab != null && activeSwab.IsCleaningComplete())
            {
                CompleteStep(step, "Insertion site cleaned properly");
            }
        }
        
        private void CheckInsertionProgress(IVProcedureStep step)
        {
            if (ivInserted && activeCatheter != null && activeCatheter.IsSuccessfullyInserted())
            {
                CompleteStep(step, "IV catheter inserted successfully");
            }
        }
        
        private void CheckSecuringProgress(IVProcedureStep step)
        {
            if (procedureCompleted && appliedTape != null)
            {
                CompleteStep(step, "Catheter secured properly");
            }
        }
        
        private void CompleteStep(IVProcedureStep step, string message)
        {
            step.isCompleted = true;
            step.timeCompleted = Time.time;
            step.currentScore = step.maxScore; // Can be modified based on performance
            
            OnStepCompleted?.Invoke(step);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback(message, FeedbackType.Success);
            }
            
            if (performanceTracker != null)
            {
                float stepTime = step.timeCompleted - step.timeStarted;
                performanceTracker.RecordTiming(step.stepName.ToLower().Replace(" ", "_"), stepTime, TrainingManager.TrainingModule.IVInsertion);
                performanceTracker.RecordCorrectAction(step.stepName, TrainingManager.TrainingModule.IVInsertion);
            }
            
            currentStepIndex++;
            
            // Start next step after a brief delay
            StartCoroutine(StartNextStepWithDelay());
        }
        
        private IEnumerator StartNextStepWithDelay()
        {
            yield return new WaitForSeconds(2f);
            StartNextStep();
        }
        
        // Called by medical tools
        public void OnTourniquetApplied(bool success)
        {
            tourniquetApplied = success;
            
            if (success)
            {
                if (hapticManager != null)
                {
                    hapticManager.SimulateTourniquetPressure(HandTrackingManager.HandSide.Right);
                }
                
                if (aiPatient != null)
                {
                    aiPatient.OnTourniquetApplied();
                }
            }
            else
            {
                if (performanceTracker != null)
                {
                    performanceTracker.RecordError("Tourniquet application failed", TrainingManager.TrainingModule.IVInsertion);
                }
            }
        }
        
        public void OnSiteCleaned(bool success)
        {
            siteSwabbed = success;
            
            if (!success)
            {
                if (performanceTracker != null)
                {
                    performanceTracker.RecordError("Inadequate site cleaning", TrainingManager.TrainingModule.IVInsertion);
                }
            }
        }
        
        public void OnIVInserted(bool success, Vector3 insertionPoint, float angle)
        {
            ivInserted = success;
            OnIVInsertionAttempt?.Invoke(success);
            
            if (success)
            {
                // Check insertion accuracy
                float distance = Vector3.Distance(insertionPoint, ivInsertionSite.position);
                bool accuracyGood = distance <= insertionAccuracyThreshold;
                bool angleGood = Mathf.Abs(angle - 20f) <= insertionAngleTolerance; // Ideal angle 15-30 degrees
                
                if (accuracyGood && angleGood)
                {
                    if (hapticManager != null)
                    {
                        hapticManager.TriggerIVInsertionFeedback(HandTrackingManager.HandSide.Right);
                    }
                    
                    if (aiPatient != null)
                    {
                        aiPatient.OnIVInserted(true);
                    }
                }
                else
                {
                    if (performanceTracker != null)
                    {
                        string error = !accuracyGood ? "Insertion not accurate enough" : "Insertion angle incorrect";
                        performanceTracker.RecordError(error, TrainingManager.TrainingModule.IVInsertion);
                    }
                }
            }
            else
            {
                if (performanceTracker != null)
                {
                    performanceTracker.RecordError("IV insertion failed", TrainingManager.TrainingModule.IVInsertion);
                }
                
                if (aiPatient != null)
                {
                    aiPatient.OnIVInserted(false);
                }
            }
        }
        
        public void OnCatheterSecured(bool success)
        {
            procedureCompleted = success;
            
            if (success)
            {
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("IV insertion procedure completed!", FeedbackType.Success);
                }
            }
        }
        
        private void CompleteModule()
        {
            moduleCompleted = true;
            currentState = IVProcedureState.Completed;
            
            if (performanceTracker != null)
            {
                performanceTracker.CompleteModule(TrainingManager.TrainingModule.IVInsertion);
            }
            
            OnModuleCompleted?.Invoke();
            
            if (aiPatient != null)
            {
                aiPatient.OnProcedureCompleted(true);
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("IV insertion module completed! Transitioning to documentation...", FeedbackType.Success);
                StartCoroutine(TransitionToNextModule());
            }
        }
        
        private IEnumerator TransitionToNextModule()
        {
            yield return new WaitForSeconds(3f);
            
            if (trainingManager != null)
            {
                trainingManager.CompleteCurrentModule();
            }
        }
        
        public IVProcedureState GetCurrentState()
        {
            return currentState;
        }
        
        public IVProcedureStep GetCurrentStep()
        {
            return currentStepIndex < procedureSteps.Count ? procedureSteps[currentStepIndex] : null;
        }
        
        public List<IVProcedureStep> GetAllSteps()
        {
            return procedureSteps;
        }
        
        public float GetModuleProgress()
        {
            return (float)currentStepIndex / procedureSteps.Count;
        }
        
        public bool IsModuleCompleted()
        {
            return moduleCompleted;
        }
        
        public Transform GetInsertionSite()
        {
            return ivInsertionSite;
        }
        
        public VeinSystem GetVeinSystem()
        {
            return veinSystem;
        }
    }
}