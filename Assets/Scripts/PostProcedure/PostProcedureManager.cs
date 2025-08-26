using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;
using System.Collections;

namespace EslamIdea.PostProcedure
{
    public class PostProcedureManager : MonoBehaviour
    {
        [Header("Documentation UI")]
        [SerializeField] private GameObject virtualClipboard;
        [SerializeField] private Transform clipboardContent;
        [SerializeField] private GameObject checklistPrefab;
        [SerializeField] private GameObject notesFieldPrefab;
        [SerializeField] private GameObject signatureLinePrefab;
        
        [Header("Performance Review")]
        [SerializeField] private GameObject performanceReportUI;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Text timeText;
        [SerializeField] private Text accuracyText;
        [SerializeField] private Text communicationText;
        [SerializeField] private Transform improvementAreasParent;
        
        [Header("Voice-to-Text")]
        [SerializeField] private Button startRecordingButton;
        [SerializeField] private Button stopRecordingButton;
        [SerializeField] private Text transcriptionText;
        [SerializeField] private AudioSource microphoneSource;
        
        [Header("Hand Tracking")]
        [SerializeField] private XRDirectInteractor leftHandInteractor;
        [SerializeField] private XRDirectInteractor rightHandInteractor;
        
        [Header("Haptic Feedback")]
        [SerializeField] private XRController leftController;
        [SerializeField] private XRController rightController;
        
        private bool isInitialized = false;
        private List<ChecklistItem> checklistItems;
        private List<string> procedureNotes;
        private bool signatureComplete = false;
        private bool isRecordingNotes = false;
        private AudioClip recordedNotesClip;
        
        [System.Serializable]
        public class ChecklistItem
        {
            public string itemDescription;
            public bool isCompleted;
            public GameObject checkmarkObject;
            public AudioClip completionAudio;
        }
        
        private void Start()
        {
            if (!isInitialized)
                Initialize();
        }
        
        public void Initialize()
        {
            if (isInitialized) return;
            
            SetupDocumentationUI();
            SetupChecklist();
            SetupVoiceRecording();
            SetupHandTracking();
            SetupHapticFeedback();
            
            isInitialized = true;
            
            Debug.Log("Post-procedure module initialized");
        }
        
        private void SetupDocumentationUI()
        {
            if (virtualClipboard == null)
            {
                // Create virtual clipboard in mixed reality space
                CreateVirtualClipboard();
            }
            
            // Position clipboard in accessible location
            Vector3 userPosition = Camera.main.transform.position;
            Vector3 clipboardPosition = userPosition + Camera.main.transform.forward * 1.5f;
            clipboardPosition.y = 1.2f; // Table height
            virtualClipboard.transform.position = clipboardPosition;
        }
        
        private void CreateVirtualClipboard()
        {
            // This would create a 3D clipboard model
            // For now, we'll use a placeholder
            virtualClipboard = new GameObject("Virtual Clipboard");
            virtualClipboard.AddComponent<Canvas>();
            virtualClipboard.AddComponent<CanvasScaler>();
            virtualClipboard.AddComponent<GraphicRaycaster>();
            
            // Make it follow the user's view
            virtualClipboard.transform.SetParent(Camera.main.transform);
        }
        
        private void SetupChecklist()
        {
            checklistItems = new List<ChecklistItem>();
            
            // Create checklist items based on completed procedure
            var ivManager = FindObjectOfType<IVInsertion.IVInsertionManager>();
            if (ivManager != null)
            {
                AddChecklistItem("Patient identification completed", true);
                AddChecklistItem("Supplies properly selected and organized", true);
                AddChecklistItem("Tourniquet applied correctly", ivManager.GetCompletedSteps() > 1);
                AddChecklistItem("Insertion site cleaned with alcohol", ivManager.GetCompletedSteps() > 2);
                AddChecklistItem("IV catheter inserted successfully", ivManager.GetCompletedSteps() > 3);
                AddChecklistItem("Dressing applied and secured", ivManager.GetCompletedSteps() > 4);
                AddChecklistItem("Patient communication maintained", true);
                AddChecklistItem("Sharps disposed properly", true);
            }
            
            // Create visual checklist in UI
            CreateChecklistUI();
        }
        
        private void AddChecklistItem(string description, bool completed)
        {
            var item = new ChecklistItem
            {
                itemDescription = description,
                isCompleted = completed
            };
            
            checklistItems.Add(item);
        }
        
        private void CreateChecklistUI()
        {
            if (clipboardContent == null || checklistPrefab == null) return;
            
            foreach (var item in checklistItems)
            {
                var checklistEntry = Instantiate(checklistPrefab, clipboardContent);
                var itemText = checklistEntry.GetComponentInChildren<Text>();
                
                if (itemText != null)
                {
                    itemText.text = item.itemDescription;
                }
                
                // Add checkbox functionality
                var toggle = checklistEntry.GetComponentInChildren<Toggle>();
                if (toggle != null)
                {
                    toggle.isOn = item.isCompleted;
                    toggle.onValueChanged.AddListener((value) => OnChecklistItemToggled(item, value));
                }
            }
        }
        
        private void OnChecklistItemToggled(ChecklistItem item, bool value)
        {
            item.isCompleted = value;
            
            // Provide haptic feedback
            TriggerHapticFeedback(0.3f, 0.1f);
            
            // Check if all items are completed
            CheckChecklistCompletion();
        }
        
        private void CheckChecklistCompletion()
        {
            bool allCompleted = true;
            foreach (var item in checklistItems)
            {
                if (!item.isCompleted)
                {
                    allCompleted = false;
                    break;
                }
            }
            
            if (allCompleted)
            {
                Debug.Log("All checklist items completed!");
                EnableNotesSection();
            }
        }
        
        private void EnableNotesSection()
        {
            // Enable notes field for voice input
            if (startRecordingButton != null)
                startRecordingButton.gameObject.SetActive(true);
        }
        
        private void SetupVoiceRecording()
        {
            if (startRecordingButton != null)
                startRecordingButton.onClick.AddListener(StartRecordingNotes);
                
            if (stopRecordingButton != null)
                stopRecordingButton.onClick.AddListener(StopRecordingNotes);
                
            if (microphoneSource == null)
                microphoneSource = gameObject.AddComponent<AudioSource>();
        }
        
        public void StartRecordingNotes()
        {
            if (isRecordingNotes) return;
            
            isRecordingNotes = true;
            startRecordingButton.gameObject.SetActive(false);
            stopRecordingButton.gameObject.SetActive(true);
            
            if (transcriptionText != null)
                transcriptionText.text = "Recording notes... Speak now.";
            
            // Start recording
            recordedNotesClip = Microphone.Start(Microphone.devices[0], false, 10, 16000);
        }
        
        public void StopRecordingNotes()
        {
            if (!isRecordingNotes) return;
            
            isRecordingNotes = false;
            startRecordingButton.gameObject.SetActive(true);
            stopRecordingButton.gameObject.SetActive(false);
            
            // Stop recording
            Microphone.End(Microphone.devices[0]);
            
            // Process recorded notes
            ProcessRecordedNotes();
        }
        
        private void ProcessRecordedNotes()
        {
            if (transcriptionText != null)
                transcriptionText.text = "Processing notes...";
            
            // In a full implementation, this would use OpenAI Whisper for transcription
            // For now, we'll simulate the process
            
            StartCoroutine(SimulateTranscription());
        }
        
        private IEnumerator SimulateTranscription()
        {
            yield return new WaitForSeconds(1f);
            
            // Simulate transcribed text
            string simulatedNotes = "Patient was cooperative throughout the procedure. IV insertion was successful on first attempt. Patient reported minimal discomfort. Dressing applied and secured properly.";
            
            if (transcriptionText != null)
                transcriptionText.text = "Notes: " + simulatedNotes;
            
            // Add to procedure notes
            if (procedureNotes == null)
                procedureNotes = new List<string>();
                
            procedureNotes.Add(simulatedNotes);
            
            // Enable signature section
            EnableSignatureSection();
        }
        
        private void EnableSignatureSection()
        {
            // Show signature line
            if (signatureLinePrefab != null)
            {
                var signatureLine = Instantiate(signatureLinePrefab, clipboardContent);
                
                // Add signature functionality
                var signatureButton = signatureLine.GetComponentInChildren<Button>();
                if (signatureButton != null)
                {
                    signatureButton.onClick.AddListener(CompleteSignature);
                }
            }
        }
        
        public void CompleteSignature()
        {
            signatureComplete = true;
            
            // Provide haptic feedback
            TriggerHapticFeedback(0.5f, 0.2f);
            
            Debug.Log("Documentation signature completed!");
            
            // Complete the post-procedure module
            CompletePostProcedure();
        }
        
        private void CompletePostProcedure()
        {
            // Calculate documentation score
            float score = CalculateDocumentationScore();
            Debug.Log($"Post-procedure documentation completed! Score: {score:F1}%");
            
            // Show performance review
            ShowPerformanceReview();
        }
        
        private float CalculateDocumentationScore()
        {
            float score = 0f;
            
            // Checklist completion (40%)
            int completedItems = 0;
            foreach (var item in checklistItems)
            {
                if (item.isCompleted) completedItems++;
            }
            
            float checklistScore = (float)completedItems / checklistItems.Count * 40f;
            score += checklistScore;
            
            // Notes completion (30%)
            if (procedureNotes != null && procedureNotes.Count > 0)
                score += 30f;
            
            // Signature completion (30%)
            if (signatureComplete)
                score += 30f;
            
            return score;
        }
        
        private void ShowPerformanceReview()
        {
            if (performanceReportUI != null)
            {
                performanceReportUI.SetActive(true);
                PopulatePerformanceReview();
            }
        }
        
        private void PopulatePerformanceReview()
        {
            // Get performance data from tracker
            var performanceTracker = FindObjectOfType<Core.PerformanceTracker>();
            if (performanceTracker != null)
            {
                var metrics = performanceTracker.GetFinalMetrics();
                
                if (finalScoreText != null)
                    finalScoreText.text = $"Final Score: {metrics.finalScore:F1}%";
                    
                if (timeText != null)
                    timeText.text = $"Total Time: {metrics.totalTime:F1}s";
                    
                if (accuracyText != null)
                    accuracyText.text = $"Overall Accuracy: {metrics.overallAccuracy:F1}%";
                    
                if (communicationText != null)
                    communicationText.text = $"Communication Score: {metrics.communicationScore:F1}%";
                
                // Display improvement areas
                if (improvementAreasParent != null)
                {
                    foreach (var area in metrics.improvementAreas)
                    {
                        var areaText = new GameObject("Improvement Area");
                        areaText.transform.SetParent(improvementAreasParent);
                        
                        var textComponent = areaText.AddComponent<Text>();
                        textComponent.text = "• " + area;
                        textComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                        textComponent.fontSize = 14;
                        textComponent.color = Color.white;
                    }
                }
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
        
        private void TriggerHapticFeedback(float intensity, float duration)
        {
            if (leftController != null)
                leftController.SendHapticImpulse(intensity, duration);
                
            if (rightController != null)
                rightController.SendHapticImpulse(intensity, duration);
        }
        
        // Public methods for external access
        public bool IsDocumentationComplete() => signatureComplete;
        public List<ChecklistItem> GetChecklistItems() => new List<ChecklistItem>(checklistItems);
        public List<string> GetProcedureNotes() => new List<string>(procedureNotes);
        public float GetDocumentationScore() => CalculateDocumentationScore();
        
        public void HidePerformanceReview()
        {
            if (performanceReportUI != null)
                performanceReportUI.SetActive(false);
        }
        
        public void ExportDocumentation()
        {
            // Export documentation data
            var exportData = new
            {
                checklistItems = checklistItems,
                procedureNotes = procedureNotes,
                signatureComplete = signatureComplete,
                documentationScore = GetDocumentationScore()
            };
            
            string jsonData = JsonUtility.ToJson(exportData, true);
            Debug.Log("Documentation exported: " + jsonData);
        }
    }
}