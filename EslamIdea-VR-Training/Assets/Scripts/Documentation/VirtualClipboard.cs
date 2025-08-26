using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace EslamIdea.VRTraining.Documentation
{
    /// <summary>
    /// Virtual clipboard for paper-style documentation
    /// </summary>
    public class VirtualClipboard : InteractableObject
    {
        [Header("Clipboard Components")]
        [SerializeField] private Canvas clipboardCanvas;
        [SerializeField] private Transform paperSheet;
        [SerializeField] private Transform pen;
        [SerializeField] private Transform checkboxContainer;
        
        [Header("Form Fields")]
        [SerializeField] private List<FormField> formFields;
        [SerializeField] private List<Checkbox> checkboxes;
        [SerializeField] private TextMeshProUGUI timestampText;
        [SerializeField] private TextMeshProUGUI signatureText;
        
        [Header("Interaction")]
        [SerializeField] private LayerMask writingLayer = 1;
        [SerializeField] private float writingRange = 0.02f;
        [SerializeField] private Material writingMaterial;
        [SerializeField] private Material completedMaterial;
        
        // State tracking
        private bool isBeingUsed = false;
        private bool isWriting = false;
        private FormField currentField = null;
        private Vector3 lastPenPosition;
        private LineRenderer currentLine;
        
        // Components
        private Modules.DocumentationModule documentationModule;
        private HandTrackingManager handTrackingManager;
        
        // Form data
        private Dictionary<string, string> fieldValues;
        private List<string> completedFields;
        
        [System.Serializable]
        public class FormField
        {
            public string fieldName;
            public TextMeshProUGUI labelText;
            public RectTransform writingArea;
            public bool isRequired;
            public FieldType type;
            public string defaultValue;
            public bool isCompleted;
        }
        
        [System.Serializable]
        public class Checkbox
        {
            public string optionName;
            public Toggle toggle;
            public TextMeshProUGUI labelText;
            public bool isRequired;
        }
        
        public enum FieldType
        {
            Text,
            Time,
            Number,
            Selection,
            Signature
        }
        
        public void Initialize(Modules.DocumentationModule module)
        {
            documentationModule = module;
            handTrackingManager = FindObjectOfType<HandTrackingManager>();
            
            fieldValues = new Dictionary<string, string>();
            completedFields = new List<string>();
            
            SetupClipboard();
        }
        
        protected override void Start()
        {
            base.Start();
            SetupForm();
        }
        
        private void SetupClipboard()
        {
            // Ensure clipboard is properly oriented
            if (clipboardCanvas != null)
            {
                clipboardCanvas.renderMode = RenderMode.WorldSpace;
                clipboardCanvas.worldCamera = Camera.main;
            }
            
            // Setup pen interaction
            if (pen != null)
            {
                var penInteractable = pen.GetComponent<VirtualPen>();
                if (penInteractable == null)
                {
                    penInteractable = pen.gameObject.AddComponent<VirtualPen>();
                }
                penInteractable.Initialize(this);
            }
        }
        
        private void SetupForm()
        {
            // Initialize IV insertion form
            SetupIVInsertionForm();
            
            // Set timestamp
            if (timestampText != null)
            {
                timestampText.text = System.DateTime.Now.ToString("MM/dd/yyyy HH:mm");
            }
        }
        
        private void SetupIVInsertionForm()
        {
            if (formFields == null) return;
            
            // Setup default IV insertion form fields
            foreach (var field in formFields)
            {
                switch (field.fieldName)
                {
                    case "PatientName":
                        field.defaultValue = GetPatientName();
                        break;
                    case "ProcedureTime":
                        field.defaultValue = System.DateTime.Now.ToString("HH:mm");
                        break;
                    case "CatheterSize":
                        field.defaultValue = "20G";
                        break;
                    case "InsertionSite":
                        field.defaultValue = "Right antecubital fossa";
                        break;
                    case "NumberOfAttempts":
                        field.defaultValue = GetNumberOfAttempts().ToString();
                        break;
                }
                
                if (!string.IsNullOrEmpty(field.defaultValue) && field.labelText != null)
                {
                    field.labelText.text += $": {field.defaultValue}";
                }
            }
        }
        
        protected override void Update()
        {
            base.Update();
            
            if (isBeingUsed)
            {
                CheckForWriting();
                CheckForCheckboxInteraction();
            }
        }
        
        private void CheckForWriting()
        {
            if (pen == null || handTrackingManager == null) return;
            
            // Check if pen is being held
            bool penGrabbed = pen.GetComponent<VirtualPen>()?.IsGrabbed() ?? false;
            
            if (penGrabbed)
            {
                Vector3 penTipPosition = pen.position;
                
                // Check if pen is near any writing area
                FormField nearestField = GetNearestWritingField(penTipPosition);
                
                if (nearestField != null)
                {
                    float distanceToField = GetDistanceToWritingArea(penTipPosition, nearestField);
                    
                    if (distanceToField <= writingRange)
                    {
                        if (!isWriting)
                        {
                            StartWriting(nearestField, penTipPosition);
                        }
                        else
                        {
                            ContinueWriting(penTipPosition);
                        }
                    }
                    else if (isWriting)
                    {
                        StopWriting();
                    }
                }
                else if (isWriting)
                {
                    StopWriting();
                }
                
                lastPenPosition = penTipPosition;
            }
            else if (isWriting)
            {
                StopWriting();
            }
        }
        
        private FormField GetNearestWritingField(Vector3 position)
        {
            FormField nearest = null;
            float nearestDistance = float.MaxValue;
            
            foreach (var field in formFields)
            {
                if (field.isCompleted) continue;
                
                float distance = GetDistanceToWritingArea(position, field);
                if (distance < nearestDistance)
                {
                    nearest = field;
                    nearestDistance = distance;
                }
            }
            
            return nearest;
        }
        
        private float GetDistanceToWritingArea(Vector3 position, FormField field)
        {
            if (field.writingArea == null) return float.MaxValue;
            
            Vector3 fieldWorldPos = field.writingArea.transform.position;
            return Vector3.Distance(position, fieldWorldPos);
        }
        
        private void StartWriting(FormField field, Vector3 startPosition)
        {
            isWriting = true;
            currentField = field;
            
            // Create line renderer for writing visualization
            GameObject lineObj = new GameObject($"Writing_{field.fieldName}");
            lineObj.transform.SetParent(paperSheet);
            currentLine = lineObj.AddComponent<LineRenderer>();
            
            currentLine.material = writingMaterial;
            currentLine.startWidth = 0.002f;
            currentLine.endWidth = 0.002f;
            currentLine.positionCount = 1;
            currentLine.SetPosition(0, startPosition);
            
            // Provide feedback
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Writing in field: {field.fieldName}", FeedbackType.Info);
            }
            
            // Haptic feedback
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null && handTrackingManager != null)
            {
                var grabbingHand = handTrackingManager.IsHandTracked(HandTrackingManager.HandSide.Right) ?
                                  HandTrackingManager.HandSide.Right : HandTrackingManager.HandSide.Left;
                hapticManager.TriggerHaptic(grabbingHand, 0.1f, 0.05f);
            }
        }
        
        private void ContinueWriting(Vector3 currentPosition)
        {
            if (currentLine == null) return;
            
            // Add point to line
            int pointCount = currentLine.positionCount;
            currentLine.positionCount = pointCount + 1;
            currentLine.SetPosition(pointCount, currentPosition);
            
            // Light haptic feedback for writing sensation
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null && handTrackingManager != null)
            {
                var grabbingHand = handTrackingManager.IsHandTracked(HandTrackingManager.HandSide.Right) ?
                                  HandTrackingManager.HandSide.Right : HandTrackingManager.HandSide.Left;
                hapticManager.TriggerHaptic(grabbingHand, 0.05f, 0.02f);
            }
        }
        
        private void StopWriting()
        {
            if (!isWriting || currentField == null) return;
            
            isWriting = false;
            
            // Complete the field
            CompleteField(currentField);
            
            currentField = null;
            currentLine = null;
        }
        
        private void CompleteField(FormField field)
        {
            if (field.isCompleted) return;
            
            field.isCompleted = true;
            string fieldValue = GenerateFieldValue(field);
            fieldValues[field.fieldName] = fieldValue;
            completedFields.Add(field.fieldName);
            
            // Update visual feedback
            if (field.labelText != null)
            {
                field.labelText.color = Color.green;
            }
            
            // Update writing area appearance
            if (field.writingArea != null)
            {
                var image = field.writingArea.GetComponent<Image>();
                if (image != null && completedMaterial != null)
                {
                    image.material = completedMaterial;
                }
            }
            
            // Notify documentation module
            if (documentationModule != null)
            {
                documentationModule.OnFieldCompleted(field.fieldName, fieldValue);
            }
            
            // Check if all required fields are complete
            CheckFormCompletion();
        }
        
        private string GenerateFieldValue(FormField field)
        {
            // Generate appropriate value based on field type and training data
            switch (field.fieldName)
            {
                case "PatientName":
                    return GetPatientName();
                case "ProcedureTime":
                    return System.DateTime.Now.ToString("HH:mm");
                case "CatheterSize":
                    return "20G";
                case "InsertionSite":
                    return "Right antecubital fossa";
                case "NumberOfAttempts":
                    return GetNumberOfAttempts().ToString();
                case "Complications":
                    return GetComplications();
                case "PatientResponse":
                    return GetPatientResponse();
                case "NurseSignature":
                    return "Student Nurse";
                default:
                    return field.defaultValue ?? "Completed";
            }
        }
        
        private void CheckForCheckboxInteraction()
        {
            if (checkboxes == null || handTrackingManager == null) return;
            
            // Check finger tip positions for checkbox interaction
            Vector3 fingerTip = handTrackingManager.GetFingerTipPosition(
                HandTrackingManager.HandSide.Right, 
                UnityEngine.XR.Hands.XRHandJointID.IndexTip);
            
            foreach (var checkbox in checkboxes)
            {
                if (checkbox.toggle == null) continue;
                
                float distance = Vector3.Distance(fingerTip, checkbox.toggle.transform.position);
                if (distance <= 0.02f) // 2cm range
                {
                    ToggleCheckbox(checkbox);
                }
            }
        }
        
        private void ToggleCheckbox(Checkbox checkbox)
        {
            if (checkbox.toggle.isOn) return; // Already checked
            
            checkbox.toggle.isOn = true;
            
            // Haptic feedback
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null)
            {
                hapticManager.TriggerHaptic(HandTrackingManager.HandSide.Right, 0.3f, 0.1f);
            }
            
            // Notify documentation module
            if (documentationModule != null)
            {
                documentationModule.OnFieldCompleted(checkbox.optionName, "Checked");
            }
        }
        
        private void CheckFormCompletion()
        {
            bool allRequiredComplete = true;
            
            foreach (var field in formFields)
            {
                if (field.isRequired && !field.isCompleted)
                {
                    allRequiredComplete = false;
                    break;
                }
            }
            
            foreach (var checkbox in checkboxes)
            {
                if (checkbox.isRequired && !checkbox.toggle.isOn)
                {
                    allRequiredComplete = false;
                    break;
                }
            }
            
            if (allRequiredComplete)
            {
                CompleteForm();
            }
        }
        
        private void CompleteForm()
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("IV insertion form completed!", FeedbackType.Success);
            }
            
            // Add signature and timestamp
            if (signatureText != null)
            {
                signatureText.text = "Student Nurse - " + System.DateTime.Now.ToString("HH:mm");
                signatureText.gameObject.SetActive(true);
            }
            
            // Disable further editing
            canBeGrabbed = false;
        }
        
        public override void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            base.OnGrabbed(handSide);
            isBeingUsed = true;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Clipboard selected. Use the pen to fill out the form.", FeedbackType.Info);
            }
        }
        
        public override void OnReleased(HandTrackingManager.HandSide handSide)
        {
            base.OnReleased(handSide);
            isBeingUsed = false;
            
            if (isWriting)
            {
                StopWriting();
            }
        }
        
        // Helper methods to get data from other modules
        private string GetPatientName()
        {
            var aiPatient = FindObjectOfType<AIPatientController>();
            return aiPatient?.GetPatientInfo() ?? "Jane Doe";
        }
        
        private int GetNumberOfAttempts()
        {
            var performanceTracker = FindObjectOfType<PerformanceTracker>();
            if (performanceTracker != null)
            {
                var ivData = performanceTracker.GetModuleData(TrainingManager.TrainingModule.IVInsertion);
                return ivData?.moduleErrors > 0 ? 2 : 1;
            }
            return 1;
        }
        
        private string GetComplications()
        {
            var performanceTracker = FindObjectOfType<PerformanceTracker>();
            if (performanceTracker != null)
            {
                var ivData = performanceTracker.GetModuleData(TrainingManager.TrainingModule.IVInsertion);
                return ivData?.moduleErrors > 0 ? "Minor difficulty with initial insertion" : "None";
            }
            return "None";
        }
        
        private string GetPatientResponse()
        {
            var aiPatient = FindObjectOfType<AIPatientController>();
            if (aiPatient != null)
            {
                float anxiety = aiPatient.GetAnxietyLevel();
                if (anxiety < 0.3f)
                    return "Patient remained calm throughout procedure";
                else if (anxiety < 0.6f)
                    return "Patient showed mild anxiety, reassurance provided";
                else
                    return "Patient experienced anxiety, additional support given";
            }
            return "Patient tolerated procedure well";
        }
        
        public Dictionary<string, string> GetFieldValues()
        {
            return new Dictionary<string, string>(fieldValues);
        }
        
        public List<string> GetCompletedFields()
        {
            return new List<string>(completedFields);
        }
        
        public bool IsFormComplete()
        {
            foreach (var field in formFields)
            {
                if (field.isRequired && !field.isCompleted)
                    return false;
            }
            return true;
        }
    }
    
    /// <summary>
    /// Virtual pen for writing on clipboard
    /// </summary>
    public class VirtualPen : InteractableObject
    {
        private VirtualClipboard parentClipboard;
        
        public void Initialize(VirtualClipboard clipboard)
        {
            parentClipboard = clipboard;
        }
        
        public override void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            base.OnGrabbed(handSide);
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Pen selected. Touch form fields to write.", FeedbackType.Info);
            }
        }
        
        public bool IsGrabbed()
        {
            return isGrabbed;
        }
    }
}