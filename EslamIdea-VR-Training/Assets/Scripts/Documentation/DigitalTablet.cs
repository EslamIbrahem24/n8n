using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace EslamIdea.VRTraining.Documentation
{
    /// <summary>
    /// Digital tablet for modern electronic documentation
    /// </summary>
    public class DigitalTablet : InteractableObject
    {
        [Header("Tablet Components")]
        [SerializeField] private Canvas tabletScreen;
        [SerializeField] private Button voiceRecordButton;
        [SerializeField] private Button submitButton;
        [SerializeField] private ScrollRect formScrollView;
        [SerializeField] private Transform formContainer;
        
        [Header("UI Elements")]
        [SerializeField] private TMP_InputField patientNameField;
        [SerializeField] private TMP_InputField procedureTimeField;
        [SerializeField] private TMP_Dropdown catheterSizeDropdown;
        [SerializeField] private TMP_Dropdown insertionSiteDropdown;
        [SerializeField] private TMP_InputField attemptsField;
        [SerializeField] private TMP_InputField complicationsField;
        [SerializeField] private TextMeshProUGUI voiceNotesText;
        [SerializeField] private Slider patientComfortSlider;
        [SerializeField] private Toggle consentToggle;
        [SerializeField] private Button performanceReportButton;
        
        [Header("Voice Recording")]
        [SerializeField] private Image recordingIndicator;
        [SerializeField] private TextMeshProUGUI recordingStatusText;
        [SerializeField] private AudioSource audioSource;
        
        [Header("Interaction")]
        [SerializeField] private LayerMask touchLayer = 1;
        [SerializeField] private float touchRange = 0.01f;
        [SerializeField] private Material activeMaterial;
        [SerializeField] private Material inactiveMaterial;
        
        // State tracking
        private bool isTabletActive = false;
        private bool isRecording = false;
        private bool isFormComplete = false;
        private Dictionary<string, object> formData;
        
        // Components
        private Modules.DocumentationModule documentationModule;
        private HandTrackingManager handTrackingManager;
        
        // Touch interaction
        private Vector3 lastTouchPosition;
        private bool isTouching = false;
        
        public void Initialize(Modules.DocumentationModule module)
        {
            documentationModule = module;
            handTrackingManager = FindObjectOfType<HandTrackingManager>();
            
            formData = new Dictionary<string, object>();
            
            SetupTablet();
        }
        
        protected override void Start()
        {
            base.Start();
            SetupUI();
        }
        
        private void SetupTablet()
        {
            // Ensure tablet screen is properly configured
            if (tabletScreen != null)
            {
                tabletScreen.renderMode = RenderMode.WorldSpace;
                tabletScreen.worldCamera = Camera.main;
            }
            
            // Initially inactive
            SetTabletActive(false);
        }
        
        private void SetupUI()
        {
            // Setup button listeners
            if (voiceRecordButton != null)
            {
                voiceRecordButton.onClick.AddListener(ToggleVoiceRecording);
            }
            
            if (submitButton != null)
            {
                submitButton.onClick.AddListener(SubmitForm);
                submitButton.interactable = false;
            }
            
            if (performanceReportButton != null)
            {
                performanceReportButton.onClick.AddListener(GeneratePerformanceReport);
            }
            
            // Setup input field listeners
            SetupInputFieldListeners();
            
            // Setup dropdown options
            SetupDropdowns();
            
            // Pre-fill known data
            PreFillFormData();
        }
        
        private void SetupInputFieldListeners()
        {
            if (patientNameField != null)
            {
                patientNameField.onEndEdit.AddListener(value => OnFieldChanged("PatientName", value));
            }
            
            if (procedureTimeField != null)
            {
                procedureTimeField.onEndEdit.AddListener(value => OnFieldChanged("ProcedureTime", value));
            }
            
            if (attemptsField != null)
            {
                attemptsField.onEndEdit.AddListener(value => OnFieldChanged("Attempts", value));
            }
            
            if (complicationsField != null)
            {
                complicationsField.onEndEdit.AddListener(value => OnFieldChanged("Complications", value));
            }
            
            if (patientComfortSlider != null)
            {
                patientComfortSlider.onValueChanged.AddListener(value => OnFieldChanged("PatientComfort", value.ToString()));
            }
            
            if (consentToggle != null)
            {
                consentToggle.onValueChanged.AddListener(value => OnFieldChanged("ConsentObtained", value.ToString()));
            }
        }
        
        private void SetupDropdowns()
        {
            // Setup catheter size dropdown
            if (catheterSizeDropdown != null)
            {
                catheterSizeDropdown.options.Clear();
                catheterSizeDropdown.options.Add(new TMP_Dropdown.OptionData("18G"));
                catheterSizeDropdown.options.Add(new TMP_Dropdown.OptionData("20G"));
                catheterSizeDropdown.options.Add(new TMP_Dropdown.OptionData("22G"));
                catheterSizeDropdown.options.Add(new TMP_Dropdown.OptionData("24G"));
                catheterSizeDropdown.value = 1; // Default to 20G
                catheterSizeDropdown.onValueChanged.AddListener(value => 
                    OnFieldChanged("CatheterSize", catheterSizeDropdown.options[value].text));
            }
            
            // Setup insertion site dropdown
            if (insertionSiteDropdown != null)
            {
                insertionSiteDropdown.options.Clear();
                insertionSiteDropdown.options.Add(new TMP_Dropdown.OptionData("Right antecubital fossa"));
                insertionSiteDropdown.options.Add(new TMP_Dropdown.OptionData("Left antecubital fossa"));
                insertionSiteDropdown.options.Add(new TMP_Dropdown.OptionData("Right hand"));
                insertionSiteDropdown.options.Add(new TMP_Dropdown.OptionData("Left hand"));
                insertionSiteDropdown.options.Add(new TMP_Dropdown.OptionData("Right forearm"));
                insertionSiteDropdown.options.Add(new TMP_Dropdown.OptionData("Left forearm"));
                insertionSiteDropdown.value = 0; // Default to right antecubital fossa
                insertionSiteDropdown.onValueChanged.AddListener(value => 
                    OnFieldChanged("InsertionSite", insertionSiteDropdown.options[value].text));
            }
        }
        
        private void PreFillFormData()
        {
            // Get data from other modules
            var aiPatient = FindObjectOfType<AIPatientController>();
            var performanceTracker = FindObjectOfType<PerformanceTracker>();
            
            // Patient name
            if (patientNameField != null && aiPatient != null)
            {
                string patientInfo = aiPatient.GetPatientInfo();
                patientNameField.text = ExtractPatientName(patientInfo);
            }
            
            // Procedure time
            if (procedureTimeField != null)
            {
                procedureTimeField.text = System.DateTime.Now.ToString("HH:mm");
            }
            
            // Number of attempts
            if (attemptsField != null && performanceTracker != null)
            {
                var ivData = performanceTracker.GetModuleData(TrainingManager.TrainingModule.IVInsertion);
                int attempts = (ivData?.moduleErrors ?? 0) > 0 ? 2 : 1;
                attemptsField.text = attempts.ToString();
            }
            
            // Patient comfort (based on anxiety level)
            if (patientComfortSlider != null && aiPatient != null)
            {
                float anxiety = aiPatient.GetAnxietyLevel();
                float comfort = 1f - anxiety; // Invert anxiety to get comfort
                patientComfortSlider.value = comfort;
            }
            
            // Consent toggle
            if (consentToggle != null && aiPatient != null)
            {
                consentToggle.isOn = aiPatient.HasGivenConsent();
            }
            
            // Complications
            if (complicationsField != null && performanceTracker != null)
            {
                var ivData = performanceTracker.GetModuleData(TrainingManager.TrainingModule.IVInsertion);
                if (ivData?.moduleErrors > 0)
                {
                    complicationsField.text = "Minor difficulty with initial insertion";
                }
                else
                {
                    complicationsField.text = "None";
                }
            }
        }
        
        protected override void Update()
        {
            base.Update();
            
            if (isTabletActive)
            {
                CheckForTouchInteraction();
                UpdateUI();
            }
        }
        
        private void CheckForTouchInteraction()
        {
            if (handTrackingManager == null) return;
            
            // Check finger tip positions for touch interaction
            Vector3 fingerTip = handTrackingManager.GetFingerTipPosition(
                HandTrackingManager.HandSide.Right, 
                UnityEngine.XR.Hands.XRHandJointID.IndexTip);
            
            // Check if finger is touching the screen
            float distanceToScreen = GetDistanceToScreen(fingerTip);
            
            if (distanceToScreen <= touchRange)
            {
                if (!isTouching)
                {
                    OnTouchStart(fingerTip);
                }
                else
                {
                    OnTouchContinue(fingerTip);
                }
            }
            else if (isTouching)
            {
                OnTouchEnd();
            }
        }
        
        private float GetDistanceToScreen(Vector3 position)
        {
            if (tabletScreen == null) return float.MaxValue;
            
            Vector3 screenPosition = tabletScreen.transform.position;
            Vector3 screenNormal = tabletScreen.transform.forward;
            
            // Calculate distance to screen plane
            float distance = Mathf.Abs(Vector3.Dot(position - screenPosition, screenNormal));
            return distance;
        }
        
        private void OnTouchStart(Vector3 touchPosition)
        {
            isTouching = true;
            lastTouchPosition = touchPosition;
            
            // Haptic feedback for touch
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null)
            {
                hapticManager.TriggerHaptic(HandTrackingManager.HandSide.Right, 0.2f, 0.05f);
            }
            
            // Check if touching UI elements
            CheckUIElementTouch(touchPosition);
        }
        
        private void OnTouchContinue(Vector3 touchPosition)
        {
            lastTouchPosition = touchPosition;
            
            // Light haptic feedback for continued touch
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null)
            {
                hapticManager.TriggerHaptic(HandTrackingManager.HandSide.Right, 0.1f, 0.02f);
            }
        }
        
        private void OnTouchEnd()
        {
            isTouching = false;
        }
        
        private void CheckUIElementTouch(Vector3 touchPosition)
        {
            // Convert world position to screen space and check UI elements
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(
                tabletScreen.worldCamera, touchPosition);
            
            // This is a simplified touch detection - in a real implementation,
            // you would use proper UI raycasting
        }
        
        private void UpdateUI()
        {
            // Update recording indicator
            if (recordingIndicator != null)
            {
                recordingIndicator.gameObject.SetActive(isRecording);
                if (isRecording)
                {
                    // Animate recording indicator
                    float alpha = Mathf.PingPong(Time.time * 2f, 1f);
                    Color color = recordingIndicator.color;
                    color.a = alpha;
                    recordingIndicator.color = color;
                }
            }
            
            // Update recording status text
            if (recordingStatusText != null)
            {
                recordingStatusText.text = isRecording ? "Recording..." : "Ready to record";
            }
            
            // Update submit button state
            if (submitButton != null)
            {
                submitButton.interactable = IsFormComplete();
            }
        }
        
        private void OnFieldChanged(string fieldName, string value)
        {
            formData[fieldName] = value;
            
            if (documentationModule != null)
            {
                documentationModule.OnFieldCompleted(fieldName, value);
            }
            
            // Provide feedback
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Field '{fieldName}' updated", FeedbackType.Info);
            }
        }
        
        private void ToggleVoiceRecording()
        {
            if (isRecording)
            {
                StopVoiceRecording();
            }
            else
            {
                StartVoiceRecording();
            }
        }
        
        private void StartVoiceRecording()
        {
            if (isRecording) return;
            
            isRecording = true;
            
            if (documentationModule != null)
            {
                documentationModule.StartVoiceRecording();
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Voice recording started. Speak your nursing notes.", FeedbackType.Info);
            }
            
            // Start recording timer
            StartCoroutine(VoiceRecordingTimer());
        }
        
        private System.Collections.IEnumerator VoiceRecordingTimer()
        {
            float recordingTime = 0f;
            
            while (isRecording && recordingTime < 30f) // Max 30 seconds
            {
                recordingTime += Time.deltaTime;
                yield return null;
            }
            
            if (isRecording)
            {
                StopVoiceRecording();
            }
        }
        
        private void StopVoiceRecording()
        {
            if (!isRecording) return;
            
            isRecording = false;
            
            if (documentationModule != null)
            {
                documentationModule.StopVoiceRecording();
            }
            
            // Update voice notes display
            string notes = GetVoiceNotes();
            if (voiceNotesText != null)
            {
                voiceNotesText.text = notes;
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Voice recording completed and transcribed.", FeedbackType.Success);
            }
        }
        
        private void GeneratePerformanceReport()
        {
            if (documentationModule != null)
            {
                documentationModule.GeneratePerformanceReport();
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Performance report generated.", FeedbackType.Success);
            }
        }
        
        private void SubmitForm()
        {
            if (!IsFormComplete())
            {
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("Please complete all required fields before submitting.", FeedbackType.Warning);
                }
                return;
            }
            
            isFormComplete = true;
            
            if (documentationModule != null)
            {
                documentationModule.SubmitDocumentation();
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Documentation submitted successfully!", FeedbackType.Success);
            }
            
            // Disable form
            SetFormInteractable(false);
        }
        
        private bool IsFormComplete()
        {
            // Check required fields
            bool hasPatientName = !string.IsNullOrEmpty(patientNameField?.text);
            bool hasProcedureTime = !string.IsNullOrEmpty(procedureTimeField?.text);
            bool hasAttempts = !string.IsNullOrEmpty(attemptsField?.text);
            bool hasComplications = !string.IsNullOrEmpty(complicationsField?.text);
            bool hasConsent = consentToggle?.isOn ?? false;
            
            return hasPatientName && hasProcedureTime && hasAttempts && hasComplications && hasConsent;
        }
        
        private void SetFormInteractable(bool interactable)
        {
            if (patientNameField != null) patientNameField.interactable = interactable;
            if (procedureTimeField != null) procedureTimeField.interactable = interactable;
            if (catheterSizeDropdown != null) catheterSizeDropdown.interactable = interactable;
            if (insertionSiteDropdown != null) insertionSiteDropdown.interactable = interactable;
            if (attemptsField != null) attemptsField.interactable = interactable;
            if (complicationsField != null) complicationsField.interactable = interactable;
            if (patientComfortSlider != null) patientComfortSlider.interactable = interactable;
            if (consentToggle != null) consentToggle.interactable = interactable;
            if (voiceRecordButton != null) voiceRecordButton.interactable = interactable;
        }
        
        private void SetTabletActive(bool active)
        {
            isTabletActive = active;
            
            if (tabletScreen != null)
            {
                tabletScreen.gameObject.SetActive(active);
            }
            
            // Update material
            if (objectRenderer != null)
            {
                objectRenderer.material = active ? activeMaterial : inactiveMaterial;
            }
        }
        
        public override void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            base.OnGrabbed(handSide);
            SetTabletActive(true);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Digital tablet activated. Use touch to interact with the form.", FeedbackType.Info);
            }
        }
        
        public override void OnReleased(HandTrackingManager.HandSide handSide)
        {
            base.OnReleased(handSide);
            // Keep tablet active even when released for continued interaction
        }
        
        // Helper methods
        private string ExtractPatientName(string patientInfo)
        {
            // Extract patient name from patient info string
            var lines = patientInfo.Split('\n');
            foreach (var line in lines)
            {
                if (line.StartsWith("Patient:"))
                {
                    return line.Substring(8).Trim();
                }
            }
            return "Unknown Patient";
        }
        
        private string GetVoiceNotes()
        {
            // Get voice notes from documentation module
            if (documentationModule != null)
            {
                var procedureData = documentationModule.GetProcedureData();
                if (procedureData.ContainsKey("NursingNotes"))
                {
                    return procedureData["NursingNotes"].ToString();
                }
            }
            
            return "No voice notes recorded";
        }
        
        public Dictionary<string, object> GetFormData()
        {
            return new Dictionary<string, object>(formData);
        }
        
        public bool IsActive()
        {
            return isTabletActive;
        }
        
        public bool IsRecording()
        {
            return isRecording;
        }
        
        public bool IsComplete()
        {
            return isFormComplete;
        }
    }
}