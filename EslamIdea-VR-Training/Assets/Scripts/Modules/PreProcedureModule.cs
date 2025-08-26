using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace EslamIdea.VRTraining.Modules
{
    /// <summary>
    /// Module 1: Pre-Procedure Preparation in Mixed Reality
    /// </summary>
    public class PreProcedureModule : MonoBehaviour
    {
        [Header("MR Setup")]
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;
        [SerializeField] private Camera arCamera;
        
        [Header("Virtual Assets")]
        [SerializeField] private GameObject patientBedPrefab;
        [SerializeField] private GameObject ivStandPrefab;
        [SerializeField] private GameObject supplyCartPrefab;
        [SerializeField] private GameObject patientChartPrefab;
        
        [Header("Asset Placement")]
        [SerializeField] private LayerMask placementLayerMask = 1;
        [SerializeField] private float minimumPlaneSize = 1.0f;
        [SerializeField] private Material placementIndicatorMaterial;
        
        [Header("Interaction Settings")]
        [SerializeField] private float interactionRange = 2.0f;
        [SerializeField] private float taskCompletionRange = 0.5f;
        
        // Instantiated objects
        private GameObject patientBed;
        private GameObject ivStand;
        private GameObject supplyCart;
        private GameObject patientChart;
        private PatientBedController bedController;
        private SupplyCartController cartController;
        private PatientChartController chartController;
        
        // MR tracking
        private List<ARPlane> availablePlanes;
        private Dictionary<PlacementType, Vector3> placementPositions;
        private bool isPlacementMode = true;
        
        // Task tracking
        private List<PreProcedureTask> taskList;
        private int currentTaskIndex = 0;
        private bool moduleCompleted = false;
        
        // Components
        private TrainingManager trainingManager;
        private PerformanceTracker performanceTracker;
        private HandTrackingManager handTrackingManager;
        private AIPatientController aiPatient;
        
        // Events
        public System.Action<PreProcedureTask> OnTaskStarted;
        public System.Action<PreProcedureTask> OnTaskCompleted;
        public System.Action OnModuleCompleted;
        
        public enum PlacementType
        {
            PatientBed,
            IVStand,
            SupplyCart,
            PatientChart
        }
        
        [System.Serializable]
        public class PreProcedureTask
        {
            public string taskName;
            public string description;
            public string instructions;
            public TaskType type;
            public bool isCompleted;
            public float timeStarted;
            public float timeCompleted;
            public int maxScore;
            public int currentScore;
            
            public enum TaskType
            {
                PatientIdentification,
                SupplyGathering,
                SterileFieldSetup,
                PatientConsent
            }
        }
        
        private void Awake()
        {
            InitializeComponents();
            SetupTaskList();
            availablePlanes = new List<ARPlane>();
            placementPositions = new Dictionary<PlacementType, Vector3>();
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
            
            if (planeManager == null)
                planeManager = FindObjectOfType<ARPlaneManager>();
            
            if (anchorManager == null)
                anchorManager = FindObjectOfType<ARAnchorManager>();
        }
        
        private void SetupTaskList()
        {
            taskList = new List<PreProcedureTask>
            {
                new PreProcedureTask
                {
                    taskName = "Patient Identification",
                    description = "Verify patient identity using the chart",
                    instructions = "Walk to the patient bed and read the patient chart to verify their identity",
                    type = PreProcedureTask.TaskType.PatientIdentification,
                    maxScore = 25
                },
                new PreProcedureTask
                {
                    taskName = "Supply Gathering",
                    description = "Collect the correct IV supplies",
                    instructions = "Go to the supply cart and select the appropriate IV catheter, alcohol swabs, and tape",
                    type = PreProcedureTask.TaskType.SupplyGathering,
                    maxScore = 30
                },
                new PreProcedureTask
                {
                    taskName = "Sterile Field Setup",
                    description = "Prepare a sterile workspace",
                    instructions = "Arrange the collected supplies on a sterile tray near the patient",
                    type = PreProcedureTask.TaskType.SterileFieldSetup,
                    maxScore = 25
                },
                new PreProcedureTask
                {
                    taskName = "Patient Consent",
                    description = "Obtain patient consent for the procedure",
                    instructions = "Explain the IV procedure to the patient and obtain their consent",
                    type = PreProcedureTask.TaskType.PatientConsent,
                    maxScore = 20
                }
            };
        }
        
        private IEnumerator InitializeModule()
        {
            Debug.Log("Initializing Pre-Procedure Module (Mixed Reality)");
            
            // Wait for AR to initialize
            yield return new WaitForSeconds(1f);
            
            // Start placement mode
            StartPlacementMode();
            
            // Provide initial instructions
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Welcome to the IV Training simulation. We'll start by setting up your workspace.", FeedbackType.Info);
                yield return new WaitForSeconds(3f);
                trainingManager.ProvideFeedback("Look around and tap on flat surfaces to place the medical equipment.", FeedbackType.Info);
            }
        }
        
        private void StartPlacementMode()
        {
            isPlacementMode = true;
            
            if (planeManager != null)
            {
                planeManager.planesChanged += OnPlanesChanged;
                planeManager.enabled = true;
            }
            
            StartCoroutine(PlacementModeCoroutine());
        }
        
        private IEnumerator PlacementModeCoroutine()
        {
            while (isPlacementMode)
            {
                // Check for hand gestures or controller input for placement
                if (handTrackingManager != null)
                {
                    CheckForPlacementGestures();
                }
                
                yield return null;
            }
        }
        
        private void CheckForPlacementGestures()
        {
            // Check for pointing gesture to place objects
            if (handTrackingManager.IsHandTracked(HandTrackingManager.HandSide.Right))
            {
                Vector3 indexFingerPos = handTrackingManager.GetFingerTipPosition(
                    HandTrackingManager.HandSide.Right, 
                    UnityEngine.XR.Hands.XRHandJointID.IndexTip);
                
                Vector3 rayDirection = (indexFingerPos - arCamera.transform.position).normalized;
                
                if (Physics.Raycast(arCamera.transform.position, rayDirection, out RaycastHit hit, 10f, placementLayerMask))
                {
                    TryPlaceNextObject(hit.point, hit.normal);
                }
            }
        }
        
        private void TryPlaceNextObject(Vector3 position, Vector3 normal)
        {
            if (patientBed == null)
            {
                PlacePatientBed(position, normal);
            }
            else if (ivStand == null)
            {
                PlaceIVStand(position, normal);
            }
            else if (supplyCart == null)
            {
                PlaceSupplyCart(position, normal);
            }
            else if (patientChart == null)
            {
                PlacePatientChart(position, normal);
            }
            else
            {
                FinishPlacementMode();
            }
        }
        
        private void PlacePatientBed(Vector3 position, Vector3 normal)
        {
            patientBed = Instantiate(patientBedPrefab, position, Quaternion.LookRotation(Vector3.ProjectOnPlane(arCamera.transform.forward, normal), normal));
            bedController = patientBed.GetComponent<PatientBedController>();
            
            if (bedController == null)
                bedController = patientBed.AddComponent<PatientBedController>();
            
            placementPositions[PlacementType.PatientBed] = position;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Patient bed placed. Now place the IV stand nearby.", FeedbackType.Success);
            }
        }
        
        private void PlaceIVStand(Vector3 position, Vector3 normal)
        {
            ivStand = Instantiate(ivStandPrefab, position, Quaternion.LookRotation(Vector3.ProjectOnPlane(arCamera.transform.forward, normal), normal));
            placementPositions[PlacementType.IVStand] = position;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("IV stand placed. Now place the supply cart.", FeedbackType.Success);
            }
        }
        
        private void PlaceSupplyCart(Vector3 position, Vector3 normal)
        {
            supplyCart = Instantiate(supplyCartPrefab, position, Quaternion.LookRotation(Vector3.ProjectOnPlane(arCamera.transform.forward, normal), normal));
            cartController = supplyCart.GetComponent<SupplyCartController>();
            
            if (cartController == null)
                cartController = supplyCart.AddComponent<SupplyCartController>();
            
            placementPositions[PlacementType.SupplyCart] = position;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Supply cart placed. Finally, place the patient chart.", FeedbackType.Success);
            }
        }
        
        private void PlacePatientChart(Vector3 position, Vector3 normal)
        {
            patientChart = Instantiate(patientChartPrefab, position, Quaternion.LookRotation(Vector3.ProjectOnPlane(arCamera.transform.forward, normal), normal));
            chartController = patientChart.GetComponent<PatientChartController>();
            
            if (chartController == null)
                chartController = patientChart.AddComponent<PatientChartController>();
            
            placementPositions[PlacementType.PatientChart] = position;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("All equipment placed! Ready to begin training.", FeedbackType.Success);
            }
        }
        
        private void FinishPlacementMode()
        {
            isPlacementMode = false;
            
            if (planeManager != null)
            {
                planeManager.planesChanged -= OnPlanesChanged;
            }
            
            StartTrainingTasks();
        }
        
        private void StartTrainingTasks()
        {
            Debug.Log("Starting pre-procedure training tasks");
            
            if (performanceTracker != null)
            {
                performanceTracker.StartModule(TrainingManager.TrainingModule.PreProcedure);
            }
            
            StartNextTask();
        }
        
        private void StartNextTask()
        {
            if (currentTaskIndex >= taskList.Count)
            {
                CompleteModule();
                return;
            }
            
            var currentTask = taskList[currentTaskIndex];
            currentTask.timeStarted = Time.time;
            
            OnTaskStarted?.Invoke(currentTask);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Task {currentTaskIndex + 1}: {currentTask.taskName}", FeedbackType.Info);
                trainingManager.ProvideFeedback(currentTask.instructions, FeedbackType.Info);
            }
            
            StartCoroutine(MonitorTaskCompletion(currentTask));
        }
        
        private IEnumerator MonitorTaskCompletion(PreProcedureTask task)
        {
            while (!task.isCompleted && !moduleCompleted)
            {
                CheckTaskProgress(task);
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        private void CheckTaskProgress(PreProcedureTask task)
        {
            switch (task.type)
            {
                case PreProcedureTask.TaskType.PatientIdentification:
                    CheckPatientIdentificationProgress(task);
                    break;
                case PreProcedureTask.TaskType.SupplyGathering:
                    CheckSupplyGatheringProgress(task);
                    break;
                case PreProcedureTask.TaskType.SterileFieldSetup:
                    CheckSterileFieldProgress(task);
                    break;
                case PreProcedureTask.TaskType.PatientConsent:
                    CheckPatientConsentProgress(task);
                    break;
            }
        }
        
        private void CheckPatientIdentificationProgress(PreProcedureTask task)
        {
            // Check if user is near patient bed and has interacted with chart
            Vector3 userPosition = arCamera.transform.position;
            float distanceToBed = Vector3.Distance(userPosition, placementPositions[PlacementType.PatientBed]);
            
            if (distanceToBed < interactionRange)
            {
                // Check if chart has been read
                if (chartController != null && chartController.HasBeenRead())
                {
                    CompleteTask(task, "Patient identification completed successfully");
                    
                    if (performanceTracker != null)
                    {
                        performanceTracker.RecordCorrectAction("Patient ID verified", TrainingManager.TrainingModule.PreProcedure);
                    }
                }
            }
        }
        
        private void CheckSupplyGatheringProgress(PreProcedureTask task)
        {
            // Check if user has collected required supplies
            if (cartController != null)
            {
                var collectedSupplies = cartController.GetCollectedSupplies();
                var requiredSupplies = cartController.GetRequiredSupplies();
                
                bool allSuppliesCollected = true;
                foreach (var required in requiredSupplies)
                {
                    if (!collectedSupplies.Contains(required))
                    {
                        allSuppliesCollected = false;
                        break;
                    }
                }
                
                if (allSuppliesCollected)
                {
                    CompleteTask(task, "All required supplies gathered");
                    
                    if (performanceTracker != null)
                    {
                        performanceTracker.RecordCorrectAction($"Collected {collectedSupplies.Count} supplies", TrainingManager.TrainingModule.PreProcedure);
                    }
                }
            }
        }
        
        private void CheckSterileFieldProgress(PreProcedureTask task)
        {
            // Check if supplies have been arranged on sterile tray
            if (cartController != null && cartController.IsSterileFieldSetup())
            {
                CompleteTask(task, "Sterile field prepared correctly");
                
                if (performanceTracker != null)
                {
                    performanceTracker.RecordCorrectAction("Sterile field setup", TrainingManager.TrainingModule.PreProcedure);
                }
            }
        }
        
        private void CheckPatientConsentProgress(PreProcedureTask task)
        {
            // Check if AI patient has given consent
            if (aiPatient != null && aiPatient.HasGivenConsent())
            {
                CompleteTask(task, "Patient consent obtained");
                
                if (performanceTracker != null)
                {
                    performanceTracker.RecordCorrectAction("Patient consent obtained", TrainingManager.TrainingModule.PreProcedure);
                }
            }
        }
        
        private void CompleteTask(PreProcedureTask task, string message)
        {
            task.isCompleted = true;
            task.timeCompleted = Time.time;
            task.currentScore = task.maxScore; // Full score for completion, can be modified based on performance
            
            OnTaskCompleted?.Invoke(task);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback(message, FeedbackType.Success);
            }
            
            if (performanceTracker != null)
            {
                float taskTime = task.timeCompleted - task.timeStarted;
                performanceTracker.RecordTiming(task.taskName.ToLower().Replace(" ", "_"), taskTime, TrainingManager.TrainingModule.PreProcedure);
            }
            
            currentTaskIndex++;
            
            // Start next task after a brief delay
            StartCoroutine(StartNextTaskWithDelay());
        }
        
        private IEnumerator StartNextTaskWithDelay()
        {
            yield return new WaitForSeconds(2f);
            StartNextTask();
        }
        
        private void CompleteModule()
        {
            moduleCompleted = true;
            
            if (performanceTracker != null)
            {
                performanceTracker.CompleteModule(TrainingManager.TrainingModule.PreProcedure);
            }
            
            OnModuleCompleted?.Invoke();
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Pre-procedure preparation completed! Transitioning to IV insertion...", FeedbackType.Success);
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
        
        private void OnPlanesChanged(ARPlanesChangedEventArgs eventArgs)
        {
            foreach (var plane in eventArgs.added)
            {
                if (plane.size.x * plane.size.y >= minimumPlaneSize)
                {
                    availablePlanes.Add(plane);
                }
            }
            
            foreach (var plane in eventArgs.removed)
            {
                availablePlanes.Remove(plane);
            }
        }
        
        public List<PreProcedureTask> GetTaskList()
        {
            return taskList;
        }
        
        public PreProcedureTask GetCurrentTask()
        {
            return currentTaskIndex < taskList.Count ? taskList[currentTaskIndex] : null;
        }
        
        public bool IsModuleCompleted()
        {
            return moduleCompleted;
        }
        
        public float GetModuleProgress()
        {
            return (float)currentTaskIndex / taskList.Count;
        }
        
        private void OnDestroy()
        {
            if (planeManager != null)
            {
                planeManager.planesChanged -= OnPlanesChanged;
            }
        }
    }
}