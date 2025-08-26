using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;
using EslamIdea.Core;
using EslamIdea.AI;
using UnityEngine.UI;

namespace EslamIdea.Modules
{
    public class PostProcedureModule : ModuleBase
    {
        [Header("Mixed Reality Setup")]
        public bool enableMixedReality = true;
        public Transform documentationArea;
        
        [Header("Documentation UI")]
        public GameObject virtualClipboardPrefab;
        public GameObject checklistPrefab;
        public GameObject notesPanelPrefab;
        public GameObject performanceReportPrefab;
        
        [Header("Voice Recognition")]
        public bool enableVoiceToText = true;
        public float voiceConfidenceThreshold = 0.8f;
        
        [Header("Performance Data")]
        public PerformanceData performanceData;
        public float overallScore = 0f;
        
        [Header("UI Elements")]
        public Canvas worldSpaceCanvas;
        public GameObject progressIndicator;
        public GameObject completionButton;
        
        private GameObject spawnedClipboard;
        private GameObject spawnedChecklist;
        private GameObject spawnedNotesPanel;
        private GameObject spawnedPerformanceReport;
        
        private bool checklistCompleted = false;
        private bool notesDocumented = false;
        private bool performanceReviewed = false;
        
        private List<string> documentedNotes;
        private List<string> completedChecklistItems;
        
        protected override void OnModuleStart()
        {
            moduleName = "Post-Procedure Documentation";
            moduleDescription = "Document the procedure and review performance";
            
            documentedNotes = new List<string>();
            completedChecklistItems = new List<string>();
            
            // Transition back to mixed reality
            SetupMixedRealityEnvironment();
            SpawnDocumentationAssets();
            InitializePerformanceData();
            
            LogProgress("Module started - Mixed Reality documentation setup");
        }
        
        private void SetupMixedRealityEnvironment()
        {
            if (!enableMixedReality) return;
            
            // Re-enable passthrough
            var oculusSettings = FindObjectOfType<OVRCameraRig>();
            if (oculusSettings != null)
            {
                // Configure for mixed reality
                LogProgress("Mixed Reality mode re-enabled");
            }
            
            // Set documentation area in front of user
            if (documentationArea != null)
            {
                Vector3 userPosition = Camera.main.transform.position;
                Vector3 userForward = Camera.main.transform.forward;
                documentationArea.position = userPosition + userForward * 1.5f;
                documentationArea.LookAt(userPosition);
            }
        }
        
        private void SpawnDocumentationAssets()
        {
            Vector3 spawnPosition = documentationArea.position;
            
            // Spawn virtual clipboard
            if (virtualClipboardPrefab != null)
            {
                spawnedClipboard = Instantiate(virtualClipboardPrefab, spawnPosition, Quaternion.identity);
                spawnedClipboard.transform.SetParent(documentationArea);
                
                // Make clipboard interactive
                var clipboardInteractable = spawnedClipboard.GetComponent<XRGrabInteractable>();
                if (clipboardInteractable == null)
                {
                    clipboardInteractable = spawnedClipboard.AddComponent<XRGrabInteractable>();
                }
                
                LogProgress("Virtual clipboard spawned");
            }
            
            // Spawn checklist
            if (checklistPrefab != null)
            {
                Vector3 checklistPosition = spawnPosition + Vector3.up * 0.3f;
                spawnedChecklist = Instantiate(checklistPrefab, checklistPosition, Quaternion.identity);
                spawnedChecklist.transform.SetParent(spawnedClipboard.transform);
                
                SetupChecklistInteraction();
                LogProgress("Checklist spawned");
            }
            
            // Spawn notes panel
            if (notesPanelPrefab != null)
            {
                Vector3 notesPosition = spawnPosition + Vector3.up * 0.6f;
                spawnedNotesPanel = Instantiate(notesPanelPrefab, notesPosition, Quaternion.identity);
                spawnedNotesPanel.transform.SetParent(spawnedClipboard.transform);
                
                SetupNotesInteraction();
                LogProgress("Notes panel spawned");
            }
        }
        
        private void SetupChecklistInteraction()
        {
            if (spawnedChecklist == null) return;
            
            // Find all checklist items
            var checklistItems = spawnedChecklist.GetComponentsInChildren<ChecklistItem>();
            foreach (var item in checklistItems)
            {
                item.Initialize(this);
            }
        }
        
        private void SetupNotesInteraction()
        {
            if (spawnedNotesPanel == null) return;
            
            // Setup voice-to-text functionality
            var voiceInput = spawnedNotesPanel.GetComponent<VoiceInputHandler>();
            if (voiceInput == null)
            {
                voiceInput = spawnedNotesPanel.AddComponent<VoiceInputHandler>();
            }
            voiceInput.Initialize(this);
        }
        
        private void InitializePerformanceData()
        {
            if (performanceData == null)
            {
                performanceData = ScriptableObject.CreateInstance<PerformanceData>();
            }
            
            // Get data from previous modules
            var gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.currentModule != null)
            {
                performanceData.totalTime = gameManager.currentModule.currentTime;
                performanceData.errorCount = gameManager.currentModule.errorCount;
                performanceData.completionScore = gameManager.currentModule.completionScore;
            }
            
            LogProgress("Performance data initialized");
        }
        
        protected override void OnModuleUpdate()
        {
            CheckDocumentationProgress();
            UpdateProgressUI();
        }
        
        private void CheckDocumentationProgress()
        {
            // Check if all documentation tasks are complete
            if (checklistCompleted && notesDocumented && performanceReviewed)
            {
                CompleteModule();
                return;
            }
        }
        
        public void OnChecklistItemCompleted(string itemName)
        {
            if (!completedChecklistItems.Contains(itemName))
            {
                completedChecklistItems.Add(itemName);
                LogProgress($"Checklist item completed: {itemName}");
                
                // Check if all checklist items are complete
                if (completedChecklistItems.Count >= 5) // Assuming 5 main checklist items
                {
                    checklistCompleted = true;
                    LogProgress("Checklist completed");
                }
            }
        }
        
        public void OnNoteAdded(string noteText)
        {
            if (!string.IsNullOrEmpty(noteText))
            {
                documentedNotes.Add(noteText);
                LogProgress($"Note added: {noteText}");
                
                if (documentedNotes.Count >= 2) // Require at least 2 notes
                {
                    notesDocumented = true;
                    LogProgress("Notes documentation completed");
                }
            }
        }
        
        public void GeneratePerformanceReport()
        {
            if (performanceReviewed) return;
            
            // Calculate overall score
            CalculateOverallScore();
            
            // Spawn performance report
            if (performanceReportPrefab != null)
            {
                Vector3 reportPosition = documentationArea.position + Vector3.up * 0.9f;
                spawnedPerformanceReport = Instantiate(performanceReportPrefab, reportPosition, Quaternion.identity);
                spawnedPerformanceReport.transform.SetParent(spawnedClipboard.transform);
                
                // Populate report with data
                PopulatePerformanceReport();
                
                performanceReviewed = true;
                LogProgress("Performance report generated");
            }
        }
        
        private void CalculateOverallScore()
        {
            // Calculate score based on various factors
            float timeScore = Mathf.Clamp01(1f - (performanceData.totalTime / 600f)) * 25f; // 25% for time
            float errorScore = Mathf.Clamp01(1f - (performanceData.errorCount * 0.2f)) * 25f; // 25% for errors
            float completionScore = performanceData.completionScore * 0.5f; // 50% for completion
            
            overallScore = timeScore + errorScore + completionScore;
            overallScore = Mathf.Clamp(overallScore, 0f, 100f);
            
            LogProgress($"Overall performance score: {overallScore:F1}%");
        }
        
        private void PopulatePerformanceReport()
        {
            if (spawnedPerformanceReport == null) return;
            
            // Find text components and populate with data
            var textComponents = spawnedPerformanceReport.GetComponentsInChildren<Text>();
            foreach (var text in textComponents)
            {
                if (text.name.Contains("Score"))
                {
                    text.text = $"Overall Score: {overallScore:F1}%";
                }
                else if (text.name.Contains("Time"))
                {
                    text.text = $"Total Time: {performanceData.totalTime:F1}s";
                }
                else if (text.name.Contains("Errors"))
                {
                    text.text = $"Errors: {performanceData.errorCount}";
                }
                else if (text.name.Contains("Completion"))
                {
                    text.text = $"Completion: {performanceData.completionScore:F1}%";
                }
            }
        }
        
        private void UpdateProgressUI()
        {
            if (progressIndicator != null)
            {
                int completedTasks = 0;
                if (checklistCompleted) completedTasks++;
                if (notesDocumented) completedTasks++;
                if (performanceReviewed) completedTasks++;
                
                float progress = (float)completedTasks / 3f;
                progressIndicator.transform.localScale = new Vector3(progress, 1f, 1f);
            }
        }
        
        protected override void OnModuleEnd()
        {
            // Clean up spawned objects
            if (spawnedClipboard != null) Destroy(spawnedClipboard);
            if (spawnedChecklist != null) Destroy(spawnedChecklist);
            if (spawnedNotesPanel != null) Destroy(spawnedNotesPanel);
            if (spawnedPerformanceReport != null) Destroy(spawnedPerformanceReport);
        }
    }
    
    [System.Serializable]
    public class PerformanceData : ScriptableObject
    {
        public float totalTime;
        public int errorCount;
        public float completionScore;
        public List<string> completedSteps;
        public List<string> errors;
        public float patientSatisfaction;
    }
    
    public class ChecklistItem : MonoBehaviour
    {
        public string itemName;
        public bool isCompleted = false;
        private PostProcedureModule module;
        
        public void Initialize(PostProcedureModule postModule)
        {
            module = postModule;
            
            // Setup interaction
            var toggle = GetComponent<Toggle>();
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(OnToggleChanged);
            }
        }
        
        private void OnToggleChanged(bool isOn)
        {
            if (isOn && !isCompleted)
            {
                isCompleted = true;
                module.OnChecklistItemCompleted(itemName);
            }
        }
    }
    
    public class VoiceInputHandler : MonoBehaviour
    {
        public bool isListening = false;
        private PostProcedureModule module;
        
        public void Initialize(PostProcedureModule postModule)
        {
            module = postModule;
            
            // Setup voice input button
            var button = GetComponentInChildren<Button>();
            if (button != null)
            {
                button.onClick.AddListener(ToggleVoiceInput);
            }
        }
        
        private void ToggleVoiceInput()
        {
            isListening = !isListening;
            
            if (isListening)
            {
                StartVoiceRecognition();
            }
            else
            {
                StopVoiceRecognition();
            }
        }
        
        private void StartVoiceRecognition()
        {
            // Here you would integrate with actual speech recognition
            // For now, we'll simulate it
            Debug.Log("Voice recognition started");
            
            // Simulate voice input after a delay
            Invoke("SimulateVoiceInput", 2f);
        }
        
        private void StopVoiceRecognition()
        {
            Debug.Log("Voice recognition stopped");
        }
        
        private void SimulateVoiceInput()
        {
            if (module != null)
            {
                string simulatedNote = "Patient tolerated procedure well. IV site clean and dry.";
                module.OnNoteAdded(simulatedNote);
            }
        }
    }
}