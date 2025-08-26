using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace EslamIdea.VRTraining.Modules
{
    /// <summary>
    /// Module 3: Post-Procedure Documentation in Mixed Reality
    /// </summary>
    public class DocumentationModule : MonoBehaviour
    {
        [Header("Documentation Setup")]
        [SerializeField] private GameObject virtualClipboard;
        [SerializeField] private GameObject digitalTablet;
        [SerializeField] private Transform documentationWorkspace;
        [SerializeField] private Camera arCamera;
        
        [Header("Documentation Forms")]
        [SerializeField] private DocumentTemplate ivInsertionForm;
        [SerializeField] private DocumentTemplate nursingNotesForm;
        [SerializeField] private DocumentTemplate performanceReportForm;
        
        [Header("Voice Recognition")]
        [SerializeField] private bool enableVoiceToText = true;
        [SerializeField] private float voiceRecordingTimeout = 5f;
        
        // Documentation state
        private DocumentationState currentState = DocumentationState.NotStarted;
        private List<DocumentationTask> documentationTasks;
        private int currentTaskIndex = 0;
        private bool moduleCompleted = false;
        
        // Forms and data
        private VirtualClipboard activeClipboard;
        private DigitalTablet activeTablet;
        private Dictionary<string, object> procedureData;
        private List<string> completedSections;
        
        // Components
        private TrainingManager trainingManager;
        private PerformanceTracker performanceTracker;
        private HandTrackingManager handTrackingManager;
        private AIPatientController aiPatient;
        
        // Voice recognition (simulated)
        private bool isRecordingVoice = false;
        private StringBuilder voiceBuffer;
        
        // Events
        public System.Action<DocumentationTask> OnTaskStarted;
        public System.Action<DocumentationTask> OnTaskCompleted;
        public System.Action<string> OnDocumentationCompleted;
        public System.Action OnModuleCompleted;
        
        public enum DocumentationState
        {
            NotStarted,
            FormSelection,
            DataEntry,
            VoiceNotes,
            Review,
            Submission,
            Completed
        }
        
        [System.Serializable]
        public class DocumentationTask
        {
            public string taskName;
            public string description;
            public string instructions;
            public DocumentationType type;
            public bool isCompleted;
            public float timeStarted;
            public float timeCompleted;
            public int maxScore;
            public int currentScore;
            public List<string> requiredFields;
        }
        
        public enum DocumentationType
        {
            IVInsertionRecord,
            NursingNotes,
            PerformanceReport,
            PatientResponse
        }
        
        private void Awake()
        {
            InitializeComponents();
            SetupDocumentationTasks();
            procedureData = new Dictionary<string, object>();
            completedSections = new List<string>();
            voiceBuffer = new StringBuilder();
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
            aiPatient = FindObjectOfType<AIPatientController>();
        }
        
        private void SetupDocumentationTasks()
        {
            documentationTasks = new List<DocumentationTask>
            {
                new DocumentationTask
                {
                    taskName = "Complete IV Insertion Form",
                    description = "Document the IV insertion procedure",
                    instructions = "Fill out the IV insertion form with procedure details",
                    type = DocumentationType.IVInsertionRecord,
                    maxScore = 30,
                    requiredFields = new List<string> { "Time", "Site", "Catheter Size", "Attempts", "Complications", "Patient Response" }
                },
                new DocumentationTask
                {
                    taskName = "Record Nursing Notes",
                    description = "Document nursing observations and patient care",
                    instructions = "Use voice-to-text to record nursing notes about the procedure",
                    type = DocumentationType.NursingNotes,
                    maxScore = 25,
                    requiredFields = new List<string> { "Patient Condition", "Procedure Notes", "Patient Education", "Follow-up Plans" }
                },
                new DocumentationTask
                {
                    taskName = "Performance Review",
                    description = "Review and submit performance report",
                    instructions = "Review the automatically generated performance report and add comments",
                    type = DocumentationType.PerformanceReport,
                    maxScore = 20,
                    requiredFields = new List<string> { "Self-Assessment", "Areas for Improvement", "Comments" }
                }
            };
        }
        
        private IEnumerator InitializeModule()
        {
            Debug.Log("Initializing Documentation Module (Mixed Reality)");
            
            // Setup MR environment
            SetupMREnvironment();
            
            // Spawn documentation tools
            SpawnDocumentationTools();
            
            // Gather procedure data from previous modules
            GatherProcedureData();
            
            yield return new WaitForSeconds(2f);
            
            StartDocumentationTasks();
        }
        
        private void SetupMREnvironment()
        {
            // Enable passthrough for MR
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null && trainingManager.IsInMixedReality())
            {
                // MR environment already set up by training manager
            }
        }
        
        private void SpawnDocumentationTools()
        {
            // Spawn virtual clipboard
            if (virtualClipboard != null && documentationWorkspace != null)
            {
                Vector3 clipboardPosition = documentationWorkspace.position + Vector3.right * 0.3f;
                GameObject clipboard = Instantiate(virtualClipboard, clipboardPosition, documentationWorkspace.rotation);
                
                activeClipboard = clipboard.GetComponent<VirtualClipboard>();
                if (activeClipboard == null)
                {
                    activeClipboard = clipboard.AddComponent<VirtualClipboard>();
                }
                activeClipboard.Initialize(this);
            }
            
            // Spawn digital tablet as alternative
            if (digitalTablet != null && documentationWorkspace != null)
            {
                Vector3 tabletPosition = documentationWorkspace.position + Vector3.left * 0.3f;
                GameObject tablet = Instantiate(digitalTablet, tabletPosition, documentationWorkspace.rotation);
                
                activeTablet = tablet.GetComponent<DigitalTablet>();
                if (activeTablet == null)
                {
                    activeTablet = tablet.AddComponent<DigitalTablet>();
                }
                activeTablet.Initialize(this);
            }
        }
        
        private void GatherProcedureData()
        {
            // Collect data from performance tracker
            if (performanceTracker != null)
            {
                var sessionData = performanceTracker.GetSessionResults();
                if (sessionData != null)
                {
                    procedureData["SessionTime"] = sessionData.totalTime;
                    procedureData["TotalErrors"] = sessionData.totalErrors;
                    procedureData["FinalScore"] = sessionData.finalScore;
                }
                
                // Get module-specific data
                var preProcedureData = performanceTracker.GetModuleData(TrainingManager.TrainingModule.PreProcedure);
                var ivInsertionData = performanceTracker.GetModuleData(TrainingManager.TrainingModule.IVInsertion);
                
                if (preProcedureData != null)
                {
                    procedureData["PreProcedureTime"] = preProcedureData.completionTime;
                    procedureData["PreProcedureErrors"] = preProcedureData.moduleErrors;
                }
                
                if (ivInsertionData != null)
                {
                    procedureData["IVInsertionTime"] = ivInsertionData.completionTime;
                    procedureData["IVInsertionErrors"] = ivInsertionData.moduleErrors;
                }
            }
            
            // Get patient information
            if (aiPatient != null)
            {
                procedureData["PatientName"] = aiPatient.GetPatientInfo();
                procedureData["PatientAnxiety"] = aiPatient.GetAnxietyLevel();
                procedureData["PatientPain"] = aiPatient.GetPainLevel();
                procedureData["ConsentGiven"] = aiPatient.HasGivenConsent();
            }
            
            // Add timestamp
            procedureData["ProcedureDate"] = System.DateTime.Now.ToString("MM/dd/yyyy");
            procedureData["ProcedureTime"] = System.DateTime.Now.ToString("HH:mm");
        }
        
        private void StartDocumentationTasks()
        {
            currentState = DocumentationState.FormSelection;
            
            if (performanceTracker != null)
            {
                performanceTracker.StartModule(TrainingManager.TrainingModule.Documentation);
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Time to document the procedure. Choose between the clipboard or tablet.", FeedbackType.Info);
            }
            
            StartNextTask();
        }
        
        private void StartNextTask()
        {
            if (currentTaskIndex >= documentationTasks.Count)
            {
                CompleteModule();
                return;
            }
            
            var currentTask = documentationTasks[currentTaskIndex];
            currentTask.timeStarted = Time.time;
            
            OnTaskStarted?.Invoke(currentTask);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Task {currentTaskIndex + 1}: {currentTask.taskName}", FeedbackType.Info);
                trainingManager.ProvideFeedback(currentTask.instructions, FeedbackType.Info);
            }
            
            StartCoroutine(MonitorTaskCompletion(currentTask));
        }
        
        private IEnumerator MonitorTaskCompletion(DocumentationTask task)
        {
            while (!task.isCompleted && !moduleCompleted)
            {
                CheckTaskProgress(task);
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        private void CheckTaskProgress(DocumentationTask task)
        {
            switch (task.type)
            {
                case DocumentationType.IVInsertionRecord:
                    CheckIVFormProgress(task);
                    break;
                case DocumentationType.NursingNotes:
                    CheckNursingNotesProgress(task);
                    break;
                case DocumentationType.PerformanceReport:
                    CheckPerformanceReportProgress(task);
                    break;
                case DocumentationType.PatientResponse:
                    CheckPatientResponseProgress(task);
                    break;
            }
        }
        
        private void CheckIVFormProgress(DocumentationTask task)
        {
            // Check if all required fields are completed
            bool allFieldsCompleted = true;
            foreach (string field in task.requiredFields)
            {
                if (!completedSections.Contains(field))
                {
                    allFieldsCompleted = false;
                    break;
                }
            }
            
            if (allFieldsCompleted)
            {
                CompleteTask(task, "IV insertion form completed successfully");
            }
        }
        
        private void CheckNursingNotesProgress(DocumentationTask task)
        {
            // Check if voice notes have been recorded
            bool notesCompleted = completedSections.Contains("NursingNotes") && 
                                 voiceBuffer.Length > 100; // Minimum length requirement
            
            if (notesCompleted)
            {
                CompleteTask(task, "Nursing notes recorded successfully");
            }
        }
        
        private void CheckPerformanceReportProgress(DocumentationTask task)
        {
            // Check if performance review is complete
            bool reviewCompleted = completedSections.Contains("PerformanceReview");
            
            if (reviewCompleted)
            {
                CompleteTask(task, "Performance report reviewed and submitted");
            }
        }
        
        private void CheckPatientResponseProgress(DocumentationTask task)
        {
            // This would be checked if patient response documentation was required
            bool responseDocumented = completedSections.Contains("PatientResponse");
            
            if (responseDocumented)
            {
                CompleteTask(task, "Patient response documented");
            }
        }
        
        private void CompleteTask(DocumentationTask task, string message)
        {
            task.isCompleted = true;
            task.timeCompleted = Time.time;
            task.currentScore = CalculateTaskScore(task);
            
            OnTaskCompleted?.Invoke(task);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback(message, FeedbackType.Success);
            }
            
            if (performanceTracker != null)
            {
                float taskTime = task.timeCompleted - task.timeStarted;
                performanceTracker.RecordTiming(task.taskName.ToLower().Replace(" ", "_"), taskTime, TrainingManager.TrainingModule.Documentation);
                performanceTracker.RecordCorrectAction(task.taskName, TrainingManager.TrainingModule.Documentation);
            }
            
            currentTaskIndex++;
            
            // Start next task after a brief delay
            StartCoroutine(StartNextTaskWithDelay());
        }
        
        private int CalculateTaskScore(DocumentationTask task)
        {
            float completionRatio = (float)completedSections.Count / task.requiredFields.Count;
            float timeBonus = 1f; // Could be adjusted based on completion time
            
            return Mathf.RoundToInt(task.maxScore * completionRatio * timeBonus);
        }
        
        private IEnumerator StartNextTaskWithDelay()
        {
            yield return new WaitForSeconds(2f);
            StartNextTask();
        }
        
        // Called by documentation tools
        public void OnFieldCompleted(string fieldName, string value)
        {
            if (!completedSections.Contains(fieldName))
            {
                completedSections.Add(fieldName);
            }
            
            procedureData[fieldName] = value;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Field '{fieldName}' completed", FeedbackType.Success);
            }
            
            if (performanceTracker != null)
            {
                performanceTracker.RecordCorrectAction($"Completed field: {fieldName}", TrainingManager.TrainingModule.Documentation);
            }
        }
        
        public void StartVoiceRecording()
        {
            if (isRecordingVoice) return;
            
            isRecordingVoice = true;
            voiceBuffer.Clear();
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Voice recording started. Speak your nursing notes.", FeedbackType.Info);
            }
            
            StartCoroutine(VoiceRecordingCoroutine());
        }
        
        private IEnumerator VoiceRecordingCoroutine()
        {
            float recordingTime = 0f;
            
            while (isRecordingVoice && recordingTime < voiceRecordingTimeout)
            {
                // Simulate voice-to-text conversion
                // In a real implementation, this would use speech recognition APIs
                
                recordingTime += Time.deltaTime;
                yield return null;
            }
            
            StopVoiceRecording();
        }
        
        public void StopVoiceRecording()
        {
            if (!isRecordingVoice) return;
            
            isRecordingVoice = false;
            
            // Simulate voice-to-text result
            string simulatedNotes = GenerateSimulatedNotes();
            voiceBuffer.Append(simulatedNotes);
            
            OnFieldCompleted("NursingNotes", voiceBuffer.ToString());
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Voice recording completed. Notes transcribed.", FeedbackType.Success);
            }
        }
        
        private string GenerateSimulatedNotes()
        {
            // Generate realistic nursing notes based on procedure data
            var notes = new StringBuilder();
            
            notes.AppendLine($"IV insertion procedure completed at {System.DateTime.Now:HH:mm}.");
            
            if (procedureData.ContainsKey("IVInsertionErrors"))
            {
                int errors = (int)procedureData["IVInsertionErrors"];
                if (errors == 0)
                {
                    notes.AppendLine("Procedure completed successfully on first attempt.");
                }
                else
                {
                    notes.AppendLine($"Procedure completed with {errors} minor complications.");
                }
            }
            
            if (procedureData.ContainsKey("PatientAnxiety"))
            {
                float anxiety = (float)procedureData["PatientAnxiety"];
                if (anxiety < 0.3f)
                {
                    notes.AppendLine("Patient remained calm throughout procedure.");
                }
                else if (anxiety < 0.6f)
                {
                    notes.AppendLine("Patient showed mild anxiety, provided reassurance.");
                }
                else
                {
                    notes.AppendLine("Patient experienced significant anxiety, required additional support.");
                }
            }
            
            notes.AppendLine("Patient education provided regarding IV care and monitoring.");
            notes.AppendLine("No immediate complications observed. Continue monitoring insertion site.");
            
            return notes.ToString();
        }
        
        public void GeneratePerformanceReport()
        {
            if (performanceTracker == null) return;
            
            string report = performanceTracker.GeneratePerformanceReport();
            
            OnFieldCompleted("PerformanceReport", report);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Performance report generated automatically.", FeedbackType.Info);
            }
        }
        
        public void SubmitDocumentation()
        {
            currentState = DocumentationState.Submission;
            
            // Compile final documentation
            string finalDocumentation = CompileFinalDocumentation();
            
            OnDocumentationCompleted?.Invoke(finalDocumentation);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Documentation submitted successfully!", FeedbackType.Success);
            }
            
            CompleteTask(documentationTasks[currentTaskIndex - 1], "Documentation submission completed");
        }
        
        private string CompileFinalDocumentation()
        {
            var documentation = new StringBuilder();
            
            documentation.AppendLine("=== IV INSERTION TRAINING - FINAL DOCUMENTATION ===");
            documentation.AppendLine($"Date: {procedureData.GetValueOrDefault("ProcedureDate", "Unknown")}");
            documentation.AppendLine($"Time: {procedureData.GetValueOrDefault("ProcedureTime", "Unknown")}");
            documentation.AppendLine();
            
            documentation.AppendLine("PROCEDURE SUMMARY:");
            documentation.AppendLine($"Total Session Time: {procedureData.GetValueOrDefault("SessionTime", 0):F1} seconds");
            documentation.AppendLine($"Final Score: {procedureData.GetValueOrDefault("FinalScore", 0):F1}%");
            documentation.AppendLine($"Total Errors: {procedureData.GetValueOrDefault("TotalErrors", 0)}");
            documentation.AppendLine();
            
            documentation.AppendLine("PATIENT INFORMATION:");
            documentation.AppendLine($"Patient: {procedureData.GetValueOrDefault("PatientName", "Unknown")}");
            documentation.AppendLine($"Consent Obtained: {procedureData.GetValueOrDefault("ConsentGiven", false)}");
            documentation.AppendLine();
            
            documentation.AppendLine("NURSING NOTES:");
            documentation.AppendLine(procedureData.GetValueOrDefault("NursingNotes", "No notes recorded").ToString());
            documentation.AppendLine();
            
            documentation.AppendLine("PERFORMANCE REPORT:");
            documentation.AppendLine(procedureData.GetValueOrDefault("PerformanceReport", "No report generated").ToString());
            
            return documentation.ToString();
        }
        
        private void CompleteModule()
        {
            moduleCompleted = true;
            currentState = DocumentationState.Completed;
            
            if (performanceTracker != null)
            {
                performanceTracker.CompleteModule(TrainingManager.TrainingModule.Documentation);
            }
            
            OnModuleCompleted?.Invoke();
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Documentation module completed! Training session finished.", FeedbackType.Success);
                StartCoroutine(ShowFinalResults());
            }
        }
        
        private IEnumerator ShowFinalResults()
        {
            yield return new WaitForSeconds(2f);
            
            if (trainingManager != null)
            {
                trainingManager.CompleteCurrentModule();
            }
        }
        
        public DocumentationState GetCurrentState()
        {
            return currentState;
        }
        
        public DocumentationTask GetCurrentTask()
        {
            return currentTaskIndex < documentationTasks.Count ? documentationTasks[currentTaskIndex] : null;
        }
        
        public List<DocumentationTask> GetAllTasks()
        {
            return documentationTasks;
        }
        
        public Dictionary<string, object> GetProcedureData()
        {
            return new Dictionary<string, object>(procedureData);
        }
        
        public List<string> GetCompletedSections()
        {
            return new List<string>(completedSections);
        }
        
        public bool IsModuleCompleted()
        {
            return moduleCompleted;
        }
        
        public float GetModuleProgress()
        {
            return (float)currentTaskIndex / documentationTasks.Count;
        }
        
        public bool IsVoiceRecording()
        {
            return isRecordingVoice;
        }
    }
}