using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;
using System.Collections;

namespace EslamIdea.PreProcedure
{
    public class PreProcedureManager : MonoBehaviour
    {
        [Header("Mixed Reality Setup")]
        [SerializeField] private GameObject patientBed;
        [SerializeField] private GameObject ivStand;
        [SerializeField] private GameObject supplyCart;
        [SerializeField] private GameObject patientChart;
        
        [Header("Patient Information")]
        [SerializeField] private PatientData patientData;
        [SerializeField] private bool patientIdentified = false;
        
        [Header("Supply Management")]
        [SerializeField] private List<MedicalSupply> availableSupplies;
        [SerializeField] private List<MedicalSupply> selectedSupplies;
        [SerializeField] private GameObject supplyTray;
        
        [Header("Hand Tracking")]
        [SerializeField] private XRDirectInteractor leftHandInteractor;
        [SerializeField] private XRDirectInteractor rightHandInteractor;
        
        [Header("Haptic Feedback")]
        [SerializeField] private XRController leftController;
        [SerializeField] private XRController rightController;
        
        [Header("AI Feedback")]
        [SerializeField] private AudioSource feedbackAudioSource;
        [SerializeField] private AudioClip[] feedbackClips;
        
        private bool isInitialized = false;
        private Vector3 originalBedPosition;
        private Vector3 originalCartPosition;
        
        [System.Serializable]
        public class PatientData
        {
            public string patientName = "Sarah Johnson";
            public string dateOfBirth = "03/15/1978";
            public string medicalRecordNumber = "MRN-2024-001";
            public string primaryDiagnosis = "Dehydration";
            public string doctorOrder = "IV fluids: Normal Saline 1000ml over 8 hours";
            public string allergies = "None known";
            public string lastMeal = "6 hours ago";
        }
        
        [System.Serializable]
        public class MedicalSupply
        {
            public string supplyName;
            public GameObject supplyObject;
            public SupplyType supplyType;
            public bool isRequired;
            public bool isExpired;
            public bool isSelected;
            public AudioClip feedbackAudio;
        }
        
        public enum SupplyType
        {
            IVCatheter,
            Tourniquet,
            AlcoholSwab,
            Dressing,
            Tape,
            SharpsContainer,
            Gloves,
            SalineFlush
        }
        
        private void Start()
        {
            if (!isInitialized)
                Initialize();
        }
        
        public void Initialize()
        {
            if (isInitialized) return;
            
            SetupMixedRealityEnvironment();
            SetupPatientData();
            SetupSupplies();
            SetupHandTracking();
            SetupHapticFeedback();
            
            isInitialized = true;
            
            Debug.Log("Pre-procedure module initialized");
        }
        
        private void SetupMixedRealityEnvironment()
        {
            // Position virtual objects in the user's real environment
            if (patientBed != null)
            {
                // Position bed at a reasonable distance from user
                Vector3 userPosition = Camera.main.transform.position;
                Vector3 bedPosition = userPosition + Camera.main.transform.forward * 2f;
                bedPosition.y = 0f; // Keep on ground level
                patientBed.transform.position = bedPosition;
                originalBedPosition = bedPosition;
            }
            
            if (ivStand != null)
            {
                // Position IV stand near the bed
                Vector3 standPosition = originalBedPosition + Vector3.right * 1.5f;
                ivStand.transform.position = standPosition;
            }
            
            if (supplyCart != null)
            {
                // Position supply cart at an accessible location
                Vector3 cartPosition = userPosition + Camera.main.transform.right * 2f;
                cartPosition.y = 0f;
                supplyCart.transform.position = cartPosition;
                originalCartPosition = cartPosition;
            }
            
            if (patientChart != null)
            {
                // Position chart near the bed for easy access
                Vector3 chartPosition = originalBedPosition + Vector3.forward * 0.5f;
                chartPosition.y = 1.2f; // Table height
                patientChart.transform.position = chartPosition;
            }
        }
        
        private void SetupPatientData()
        {
            if (patientData == null)
            {
                patientData = new PatientData();
            }
            
            // Display patient information on the chart
            UpdatePatientChartDisplay();
        }
        
        private void SetupSupplies()
        {
            if (availableSupplies == null || availableSupplies.Count == 0)
            {
                CreateDefaultSupplies();
            }
            
            // Setup supply interactions
            foreach (var supply in availableSupplies)
            {
                if (supply.supplyObject != null)
                {
                    SetupSupplyInteraction(supply);
                }
            }
        }
        
        private void CreateDefaultSupplies()
        {
            availableSupplies = new List<MedicalSupply>();
            
            // Create required supplies
            AddSupply("18G IV Catheter", SupplyType.IVCatheter, true, false);
            AddSupply("Tourniquet", SupplyType.Tourniquet, true, false);
            AddSupply("Alcohol Swab", SupplyType.AlcoholSwab, true, false);
            AddSupply("Sterile Dressing", SupplyType.Dressing, true, false);
            AddSupply("Medical Tape", SupplyType.Tape, true, false);
            AddSupply("Sharps Container", SupplyType.SharpsContainer, true, false);
            
            // Create optional supplies
            AddSupply("Sterile Gloves", SupplyType.Gloves, false, false);
            AddSupply("Saline Flush", SupplyType.SalineFlush, false, false);
            
            // Add one expired item for training
            AddSupply("Expired Alcohol Swab", SupplyType.AlcoholSwab, false, true);
        }
        
        private void AddSupply(string name, SupplyType type, bool required, bool expired)
        {
            var supply = new MedicalSupply
            {
                supplyName = name,
                supplyType = type,
                isRequired = required,
                isExpired = expired,
                isSelected = false
            };
            
            availableSupplies.Add(supply);
        }
        
        private void SetupSupplyInteraction(MedicalSupply supply)
        {
            var interactable = supply.supplyObject.GetComponent<XRGrabInteractable>();
            if (interactable == null)
            {
                interactable = supply.supplyObject.AddComponent<XRGrabInteractable>();
            }
            
            // Add interaction events
            interactable.selectEntered.AddListener((args) => OnSupplySelected(supply));
            interactable.selectExited.AddListener((args) => OnSupplyDeselected(supply));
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
        
        private void UpdatePatientChartDisplay()
        {
            // This would update the visual display of patient information
            // For now, just log the information
            Debug.Log($"Patient: {patientData.patientName}");
            Debug.Log($"DOB: {patientData.dateOfBirth}");
            Debug.Log($"Diagnosis: {patientData.primaryDiagnosis}");
            Debug.Log($"Doctor's Order: {patientData.doctorOrder}");
        }
        
        public void OnSupplySelected(MedicalSupply supply)
        {
            if (supply.isSelected) return;
            
            supply.isSelected = true;
            selectedSupplies.Add(supply);
            
            // Provide haptic feedback
            TriggerHapticFeedback(0.5f, 0.1f);
            
            // Check if supply is appropriate
            CheckSupplySelection(supply);
            
            // Visual feedback
            HighlightSupply(supply.supplyObject, true);
        }
        
        public void OnSupplyDeselected(MedicalSupply supply)
        {
            if (!supply.isSelected) return;
            
            supply.isSelected = false;
            selectedSupplies.Remove(supply);
            
            // Visual feedback
            HighlightSupply(supply.supplyObject, false);
        }
        
        private void CheckSupplySelection(MedicalSupply supply)
        {
            if (supply.isExpired)
            {
                PlayFeedbackAudio("expired");
                Debug.LogWarning($"Warning: {supply.supplyName} is expired!");
            }
            
            if (!supply.isRequired)
            {
                PlayFeedbackAudio("optional");
                Debug.Log($"Info: {supply.supplyName} is optional");
            }
            
            // Check if all required supplies are selected
            CheckRequiredSuppliesComplete();
        }
        
        private void CheckRequiredSuppliesComplete()
        {
            bool allRequiredSelected = true;
            foreach (var supply in availableSupplies)
            {
                if (supply.isRequired && !supply.isSelected)
                {
                    allRequiredSelected = false;
                    break;
                }
            }
            
            if (allRequiredSelected)
            {
                PlayFeedbackAudio("complete");
                Debug.Log("All required supplies selected!");
                
                // Enable supply tray
                if (supplyTray != null)
                {
                    supplyTray.SetActive(true);
                }
            }
        }
        
        public void OnPatientChartRead()
        {
            patientIdentified = true;
            PlayFeedbackAudio("correct");
            Debug.Log("Patient identification completed");
        }
        
        public void OnSupplyTraySetup()
        {
            // Check if supplies are properly organized on the tray
            bool suppliesOrganized = CheckSupplyOrganization();
            
            if (suppliesOrganized)
            {
                PlayFeedbackAudio("success");
                Debug.Log("Supply tray setup completed successfully!");
                
                // Complete the pre-procedure module
                CompletePreProcedure();
            }
            else
            {
                PlayFeedbackAudio("incomplete");
                Debug.Log("Supply tray setup incomplete. Please organize supplies properly.");
            }
        }
        
        private bool CheckSupplyOrganization()
        {
            // Basic check - ensure all required supplies are selected
            int requiredCount = 0;
            int selectedCount = 0;
            
            foreach (var supply in availableSupplies)
            {
                if (supply.isRequired) requiredCount++;
                if (supply.isSelected) selectedCount++;
            }
            
            return selectedCount >= requiredCount;
        }
        
        private void CompletePreProcedure()
        {
            // Calculate pre-procedure score
            float score = CalculatePreProcedureScore();
            Debug.Log($"Pre-procedure completed! Score: {score:F1}%");
            
            // Notify game manager
            var gameManager = FindObjectOfType<Core.GameManager>();
            if (gameManager != null)
            {
                gameManager.CompleteModule(Core.SimulationModule.PreProcedure);
            }
        }
        
        private float CalculatePreProcedureScore()
        {
            float score = 0f;
            
            // Patient identification (30%)
            if (patientIdentified) score += 30f;
            
            // Supply selection (50%)
            int requiredSupplies = 0;
            int selectedSupplies = 0;
            int expiredSupplies = 0;
            
            foreach (var supply in availableSupplies)
            {
                if (supply.isRequired) requiredSupplies++;
                if (supply.isSelected) selectedSupplies++;
                if (supply.isExpired && supply.isSelected) expiredSupplies++;
            }
            
            float supplyScore = (float)selectedSupplies / requiredSupplies * 50f;
            score += supplyScore;
            
            // Penalty for expired supplies
            score -= expiredSupplies * 10f;
            
            return Mathf.Clamp(score, 0f, 100f);
        }
        
        private void HighlightSupply(GameObject supplyObject, bool highlight)
        {
            var renderer = supplyObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                if (highlight)
                {
                    renderer.material.SetColor("_EmissionColor", Color.green);
                    renderer.material.EnableKeyword("_EMISSION");
                }
                else
                {
                    renderer.material.DisableKeyword("_EMISSION");
                }
            }
        }
        
        private void TriggerHapticFeedback(float intensity, float duration)
        {
            if (leftController != null)
                leftController.SendHapticImpulse(intensity, duration);
                
            if (rightController != null)
                rightController.SendHapticImpulse(intensity, duration);
        }
        
        private void PlayFeedbackAudio(string clipType)
        {
            if (feedbackAudioSource == null || feedbackClips == null) return;
            
            foreach (var clip in feedbackClips)
            {
                if (clip.name.ToLower().Contains(clipType.ToLower()))
                {
                    feedbackAudioSource.PlayOneShot(clip);
                    break;
                }
            }
        }
        
        // Public getters for external access
        public bool IsPatientIdentified() => patientIdentified;
        public List<MedicalSupply> GetSelectedSupplies() => new List<MedicalSupply>(selectedSupplies);
        public PatientData GetPatientData() => patientData;
        public bool IsPreProcedureComplete() => patientIdentified && CheckRequiredSuppliesComplete();
    }
}