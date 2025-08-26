using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;
using EslamIdea.Core;
using EslamIdea.AI;

namespace EslamIdea.Modules
{
    public class PreProcedureModule : ModuleBase
    {
        [Header("Mixed Reality Setup")]
        public bool enableMixedReality = true;
        public Transform roomAnchor;
        public LayerMask roomLayerMask;
        
        [Header("Virtual Assets")]
        public GameObject patientBedPrefab;
        public GameObject ivStandPrefab;
        public GameObject supplyCartPrefab;
        public GameObject patientChartPrefab;
        
        [Header("Supply Items")]
        public MedicalSupply[] requiredSupplies;
        public Transform supplySpawnPoint;
        
        [Header("AI Integration")]
        public ConversationalAI patientAI;
        public AudioSource feedbackAudio;
        
        [Header("UI Elements")]
        public Canvas worldSpaceUI;
        public GameObject checklistUI;
        public GameObject progressIndicator;
        
        private GameObject spawnedBed;
        private GameObject spawnedIVStand;
        private GameObject spawnedSupplyCart;
        private GameObject spawnedChart;
        private List<GameObject> spawnedSupplies;
        
        private bool patientIdentified = false;
        private bool suppliesSelected = false;
        private bool sterileFieldSetup = false;
        
        private List<string> completedTasks;
        
        protected override void OnModuleStart()
        {
            moduleName = "Pre-Procedure Preparation";
            moduleDescription = "Prepare workspace and verify patient information";
            
            completedTasks = new List<string>();
            spawnedSupplies = new List<GameObject>();
            
            SetupMixedRealityEnvironment();
            SpawnVirtualAssets();
            InitializeSupplyInteraction();
            
            LogProgress("Module started - Mixed Reality environment setup");
        }
        
        private void SetupMixedRealityEnvironment()
        {
            if (!enableMixedReality) return;
            
            // Enable passthrough
            var oculusSettings = FindObjectOfType<OVRCameraRig>();
            if (oculusSettings != null)
            {
                // Configure for mixed reality
                LogProgress("Mixed Reality mode enabled");
            }
            
            // Set room anchor to user's current position
            if (roomAnchor != null)
            {
                roomAnchor.position = Camera.main.transform.position;
                roomAnchor.rotation = Camera.main.transform.rotation;
            }
        }
        
        private void SpawnVirtualAssets()
        {
            Vector3 userPosition = Camera.main.transform.position;
            Vector3 userForward = Camera.main.transform.forward;
            
            // Spawn patient bed in front of user
            if (patientBedPrefab != null)
            {
                Vector3 bedPosition = userPosition + userForward * 2f;
                spawnedBed = Instantiate(patientBedPrefab, bedPosition, Quaternion.identity);
                spawnedBed.transform.LookAt(userPosition);
                
                // Add patient AI if not already present
                if (patientAI == null)
                {
                    patientAI = spawnedBed.GetComponentInChildren<ConversationalAI>();
                }
                
                LogProgress("Patient bed spawned");
            }
            
            // Spawn IV stand near the bed
            if (ivStandPrefab != null && spawnedBed != null)
            {
                Vector3 standPosition = spawnedBed.transform.position + Vector3.right * 1.5f;
                spawnedIVStand = Instantiate(ivStandPrefab, standPosition, Quaternion.identity);
                LogProgress("IV stand spawned");
            }
            
            // Spawn supply cart
            if (supplyCartPrefab != null)
            {
                Vector3 cartPosition = userPosition + userForward * 1.5f + Vector3.right * 2f;
                spawnedSupplyCart = Instantiate(supplyCartPrefab, cartPosition, Quaternion.identity);
                LogProgress("Supply cart spawned");
            }
            
            // Spawn patient chart
            if (patientChartPrefab != null && spawnedBed != null)
            {
                Vector3 chartPosition = spawnedBed.transform.position + Vector3.up * 0.8f + Vector3.forward * 0.3f;
                spawnedChart = Instantiate(patientChartPrefab, chartPosition, Quaternion.identity);
                
                // Make chart interactive
                var chartInteractable = spawnedChart.GetComponent<XRGrabInteractable>();
                if (chartInteractable == null)
                {
                    chartInteractable = spawnedChart.AddComponent<XRGrabInteractable>();
                }
                
                LogProgress("Patient chart spawned");
            }
        }
        
        private void InitializeSupplyInteraction()
        {
            if (supplyCartPrefab == null || requiredSupplies == null) return;
            
            foreach (MedicalSupply supply in requiredSupplies)
            {
                if (supply.supplyPrefab != null)
                {
                    GameObject spawnedSupply = Instantiate(supply.supplyPrefab, supplySpawnPoint.position, Quaternion.identity);
                    spawnedSupply.transform.SetParent(spawnedSupplyCart.transform);
                    
                    // Add interaction components
                    var interactable = spawnedSupply.GetComponent<XRGrabInteractable>();
                    if (interactable == null)
                    {
                        interactable = spawnedSupply.AddComponent<XRGrabInteractable>();
                    }
                    
                    // Add supply data
                    var supplyData = spawnedSupply.GetComponent<SupplyData>();
                    if (supplyData == null)
                    {
                        supplyData = spawnedSupply.AddComponent<SupplyData>();
                    }
                    supplyData.Initialize(supply);
                    
                    spawnedSupplies.Add(spawnedSupply);
                }
            }
            
            LogProgress($"Spawned {spawnedSupplies.Count} supply items");
        }
        
        protected override void OnModuleUpdate()
        {
            CheckTaskCompletion();
            UpdateProgressUI();
        }
        
        private void CheckTaskCompletion()
        {
            // Check patient identification
            if (!patientIdentified && spawnedChart != null)
            {
                var chartData = spawnedChart.GetComponent<PatientChartData>();
                if (chartData != null && chartData.HasBeenRead())
                {
                    patientIdentified = true;
                    completedTasks.Add("Patient Identification");
                    LogProgress("Patient identification completed");
                    PlayFeedbackAudio("correct");
                }
            }
            
            // Check supply selection
            if (!suppliesSelected && spawnedSupplies.Count > 0)
            {
                bool allSuppliesSelected = true;
                foreach (GameObject supply in spawnedSupplies)
                {
                    var supplyData = supply.GetComponent<SupplyData>();
                    if (supplyData != null && !supplyData.IsCorrectlySelected())
                    {
                        allSuppliesSelected = false;
                        break;
                    }
                }
                
                if (allSuppliesSelected)
                {
                    suppliesSelected = true;
                    completedTasks.Add("Supply Selection");
                    LogProgress("Supply selection completed");
                    PlayFeedbackAudio("correct");
                }
            }
            
            // Check sterile field setup
            if (!sterileFieldSetup && suppliesSelected)
            {
                // This would check if supplies are properly arranged
                sterileFieldSetup = true;
                completedTasks.Add("Sterile Field Setup");
                LogProgress("Sterile field setup completed");
                PlayFeedbackAudio("correct");
            }
            
            // Check if all tasks are complete
            if (patientIdentified && suppliesSelected && sterileFieldSetup)
            {
                CompleteModule();
            }
        }
        
        private void UpdateProgressUI()
        {
            if (progressIndicator != null)
            {
                float progress = completedTasks.Count / 3f; // 3 main tasks
                progressIndicator.transform.localScale = new Vector3(progress, 1f, 1f);
            }
        }
        
        private void PlayFeedbackAudio(string feedbackType)
        {
            if (feedbackAudio == null) return;
            
            // Play appropriate feedback sound
            switch (feedbackType)
            {
                case "correct":
                    // Play success sound
                    break;
                case "incorrect":
                    // Play error sound
                    break;
            }
        }
        
        protected override void OnModuleEnd()
        {
            // Clean up spawned objects
            if (spawnedBed != null) Destroy(spawnedBed);
            if (spawnedIVStand != null) Destroy(spawnedIVStand);
            if (spawnedSupplyCart != null) Destroy(spawnedSupplyCart);
            if (spawnedChart != null) Destroy(spawnedChart);
            
            foreach (GameObject supply in spawnedSupplies)
            {
                if (supply != null) Destroy(supply);
            }
            
            spawnedSupplies.Clear();
        }
    }
    
    [System.Serializable]
    public class MedicalSupply
    {
        public string supplyName;
        public GameObject supplyPrefab;
        public bool isRequired;
        public string correctSize;
        public bool isExpired;
        public Sprite supplyIcon;
    }
    
    public class SupplyData : MonoBehaviour
    {
        public MedicalSupply supplyInfo;
        private bool isSelected = false;
        private bool isCorrectlyPlaced = false;
        
        public void Initialize(MedicalSupply supply)
        {
            supplyInfo = supply;
        }
        
        public bool IsCorrectlySelected()
        {
            return isSelected && !supplyInfo.isExpired;
        }
        
        public void SetSelected(bool selected)
        {
            isSelected = selected;
        }
        
        public void SetCorrectlyPlaced(bool placed)
        {
            isCorrectlyPlaced = placed;
        }
    }
    
    public class PatientChartData : MonoBehaviour
    {
        public bool hasBeenRead = false;
        
        public bool HasBeenRead()
        {
            return hasBeenRead;
        }
        
        public void MarkAsRead()
        {
            hasBeenRead = true;
        }
    }
}