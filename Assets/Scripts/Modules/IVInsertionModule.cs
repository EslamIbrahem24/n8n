using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;
using EslamIdea.Core;
using EslamIdea.AI;

namespace EslamIdea.Modules
{
    public class IVInsertionModule : ModuleBase
    {
        [Header("VR Environment")]
        public GameObject hospitalRoomPrefab;
        public GameObject patientArmPrefab;
        public Transform procedureArea;
        
        [Header("Medical Tools")]
        public GameObject tourniquetPrefab;
        public GameObject alcoholSwabPrefab;
        public GameObject ivCatheterPrefab;
        public GameObject dressingPrefab;
        public GameObject tapePrefab;
        
        [Header("Procedure Steps")]
        public IVProcedureStep[] procedureSteps;
        public int currentStepIndex = 0;
        
        [Header("AI Integration")]
        public ConversationalAI patientAI;
        public AudioSource aiVoiceover;
        
        [Header("Haptic Feedback")]
        public XRBaseController leftController;
        public XRBaseController rightController;
        
        [Header("UI Elements")]
        public GameObject stepIndicator;
        public GameObject progressBar;
        public GameObject instructionPanel;
        
        private GameObject spawnedRoom;
        private GameObject spawnedPatientArm;
        private List<GameObject> spawnedTools;
        private IVProcedureStep currentStep;
        
        private bool procedureStarted = false;
        private bool patientGreeted = false;
        private bool consentObtained = false;
        private bool tourniquetApplied = false;
        private bool sitePrepared = false;
        private bool catheterInserted = false;
        private bool dressingApplied = false;
        
        private float insertionAngle = 0f;
        private float swabDuration = 0f;
        private Vector3 insertionPoint;
        
        protected override void OnModuleStart()
        {
            moduleName = "IV Insertion Procedure";
            moduleDescription = "Perform IV insertion with patient communication";
            
            spawnedTools = new List<GameObject>();
            
            SetupVREnvironment();
            SpawnMedicalTools();
            InitializeProcedureSteps();
            
            LogProgress("Module started - VR hospital environment loaded");
        }
        
        private void SetupVREnvironment()
        {
            // Disable mixed reality, enable full VR
            var oculusSettings = FindObjectOfType<OVRCameraRig>();
            if (oculusSettings != null)
            {
                // Configure for full VR mode
                LogProgress("Full VR mode enabled");
            }
            
            // Spawn hospital room
            if (hospitalRoomPrefab != null)
            {
                spawnedRoom = Instantiate(hospitalRoomPrefab, Vector3.zero, Quaternion.identity);
                LogProgress("Hospital room spawned");
            }
            
            // Spawn patient arm
            if (patientArmPrefab != null && procedureArea != null)
            {
                spawnedPatientArm = Instantiate(patientArmPrefab, procedureArea.position, procedureArea.rotation);
                LogProgress("Patient arm spawned");
            }
        }
        
        private void SpawnMedicalTools()
        {
            Vector3 toolSpawnPosition = procedureArea.position + Vector3.up * 0.5f + Vector3.forward * 0.3f;
            
            // Spawn tourniquet
            if (tourniquetPrefab != null)
            {
                GameObject tourniquet = Instantiate(tourniquetPrefab, toolSpawnPosition, Quaternion.identity);
                SetupToolInteraction(tourniquet, "Tourniquet");
                spawnedTools.Add(tourniquet);
            }
            
            // Spawn alcohol swab
            if (alcoholSwabPrefab != null)
            {
                GameObject swab = Instantiate(alcoholSwabPrefab, toolSpawnPosition + Vector3.right * 0.2f, Quaternion.identity);
                SetupToolInteraction(swab, "Alcohol Swab");
                spawnedTools.Add(swab);
            }
            
            // Spawn IV catheter
            if (ivCatheterPrefab != null)
            {
                GameObject catheter = Instantiate(ivCatheterPrefab, toolSpawnPosition + Vector3.right * 0.4f, Quaternion.identity);
                SetupToolInteraction(catheter, "IV Catheter");
                spawnedTools.Add(catheter);
            }
            
            // Spawn dressing and tape
            if (dressingPrefab != null)
            {
                GameObject dressing = Instantiate(dressingPrefab, toolSpawnPosition + Vector3.right * 0.6f, Quaternion.identity);
                SetupToolInteraction(dressing, "Dressing");
                spawnedTools.Add(dressing);
            }
            
            if (tapePrefab != null)
            {
                GameObject tape = Instantiate(tapePrefab, toolSpawnPosition + Vector3.right * 0.8f, Quaternion.identity);
                SetupToolInteraction(tape, "Tape");
                spawnedTools.Add(tape);
            }
            
            LogProgress($"Spawned {spawnedTools.Count} medical tools");
        }
        
        private void SetupToolInteraction(GameObject tool, string toolName)
        {
            // Add grab interaction
            var interactable = tool.GetComponent<XRGrabInteractable>();
            if (interactable == null)
            {
                interactable = tool.AddComponent<XRGrabInteractable>();
            }
            
            // Add tool-specific behavior
            var toolBehavior = tool.GetComponent<ToolBehavior>();
            if (toolBehavior == null)
            {
                toolBehavior = tool.AddComponent<ToolBehavior>();
            }
            toolBehavior.Initialize(toolName, this);
        }
        
        private void InitializeProcedureSteps()
        {
            if (procedureSteps == null || procedureSteps.Length == 0)
            {
                // Create default procedure steps
                procedureSteps = new IVProcedureStep[]
                {
                    new IVProcedureStep { stepName = "Patient Greeting", description = "Greet the patient and introduce yourself", isCompleted = false },
                    new IVProcedureStep { stepName = "Obtain Consent", description = "Explain the procedure and obtain consent", isCompleted = false },
                    new IVProcedureStep { stepName = "Apply Tourniquet", description = "Apply tourniquet to the patient's arm", isCompleted = false },
                    new IVProcedureStep { stepName = "Prepare Site", description = "Clean the insertion site with alcohol swab", isCompleted = false },
                    new IVProcedureStep { stepName = "Insert Catheter", description = "Insert the IV catheter at the correct angle", isCompleted = false },
                    new IVProcedureStep { stepName = "Apply Dressing", description = "Apply dressing and secure with tape", isCompleted = false }
                };
            }
            
            currentStep = procedureSteps[0];
            UpdateInstructionUI();
        }
        
        protected override void OnModuleUpdate()
        {
            CheckProcedureProgress();
            UpdateProgressUI();
            HandleToolInteractions();
        }
        
        private void CheckProcedureProgress()
        {
            // Check if all required steps are completed
            if (patientGreeted && consentObtained && tourniquetApplied && 
                sitePrepared && catheterInserted && dressingApplied)
            {
                CompleteModule();
                return;
            }
            
            // Check for procedure errors
            if (insertionAngle > 45f || insertionAngle < 15f)
            {
                AddError("Incorrect insertion angle");
            }
            
            if (swabDuration < 2f) // Minimum 2 seconds of swabbing
            {
                AddError("Insufficient site preparation time");
            }
        }
        
        private void HandleToolInteractions()
        {
            // This would handle real-time tool interactions
            // For now, we'll simulate the interactions
        }
        
        public void OnToolUsed(string toolName, bool usedCorrectly)
        {
            switch (toolName.ToLower())
            {
                case "tourniquet":
                    if (usedCorrectly)
                    {
                        tourniquetApplied = true;
                        CompleteStep("Apply Tourniquet");
                        TriggerHapticFeedback("success");
                    }
                    break;
                    
                case "alcohol swab":
                    if (usedCorrectly)
                    {
                        sitePrepared = true;
                        CompleteStep("Prepare Site");
                        TriggerHapticFeedback("success");
                    }
                    break;
                    
                case "iv catheter":
                    if (usedCorrectly)
                    {
                        catheterInserted = true;
                        CompleteStep("Insert Catheter");
                        TriggerHapticFeedback("insertion");
                    }
                    break;
                    
                case "dressing":
                    if (usedCorrectly)
                    {
                        dressingApplied = true;
                        CompleteStep("Apply Dressing");
                        TriggerHapticFeedback("success");
                    }
                    break;
            }
        }
        
        private void CompleteStep(string stepName)
        {
            foreach (var step in procedureSteps)
            {
                if (step.stepName == stepName && !step.isCompleted)
                {
                    step.isCompleted = true;
                    LogProgress($"Step completed: {stepName}");
                    
                    // Move to next step
                    currentStepIndex++;
                    if (currentStepIndex < procedureSteps.Length)
                    {
                        currentStep = procedureSteps[currentStepIndex];
                        UpdateInstructionUI();
                    }
                    break;
                }
            }
        }
        
        private void UpdateInstructionUI()
        {
            if (instructionPanel != null && currentStep != null)
            {
                // Update instruction text
                var instructionText = instructionPanel.GetComponentInChildren<UnityEngine.UI.Text>();
                if (instructionText != null)
                {
                    instructionText.text = $"{currentStep.stepName}: {currentStep.description}";
                }
            }
        }
        
        private void UpdateProgressUI()
        {
            if (progressBar != null)
            {
                int completedSteps = 0;
                foreach (var step in procedureSteps)
                {
                    if (step.isCompleted) completedSteps++;
                }
                
                float progress = (float)completedSteps / procedureSteps.Length;
                progressBar.transform.localScale = new Vector3(progress, 1f, 1f);
            }
        }
        
        private void TriggerHapticFeedback(string feedbackType)
        {
            if (leftController == null || rightController == null) return;
            
            switch (feedbackType)
            {
                case "success":
                    leftController.SendHapticImpulse(0.5f, 0.1f);
                    rightController.SendHapticImpulse(0.5f, 0.1f);
                    break;
                    
                case "insertion":
                    leftController.SendHapticImpulse(0.8f, 0.2f);
                    rightController.SendHapticImpulse(0.8f, 0.2f);
                    break;
                    
                case "error":
                    leftController.SendHapticImpulse(0.3f, 0.3f);
                    rightController.SendHapticImpulse(0.3f, 0.3f);
                    break;
            }
        }
        
        public void OnPatientGreeting(string greeting)
        {
            if (!patientGreeted)
            {
                patientGreeted = true;
                CompleteStep("Patient Greeting");
                
                // Process with AI
                if (patientAI != null)
                {
                    patientAI.ProcessUserSpeech(greeting);
                }
            }
        }
        
        public void OnConsentObtained(string consent)
        {
            if (!consentObtained)
            {
                consentObtained = true;
                CompleteStep("Obtain Consent");
                
                // Process with AI
                if (patientAI != null)
                {
                    patientAI.ProcessUserSpeech(consent);
                }
            }
        }
        
        protected override void OnModuleEnd()
        {
            // Clean up spawned objects
            if (spawnedRoom != null) Destroy(spawnedRoom);
            if (spawnedPatientArm != null) Destroy(spawnedPatientArm);
            
            foreach (GameObject tool in spawnedTools)
            {
                if (tool != null) Destroy(tool);
            }
            
            spawnedTools.Clear();
        }
    }
    
    [System.Serializable]
    public class IVProcedureStep
    {
        public string stepName;
        public string description;
        public bool isCompleted;
        public float timeLimit = 60f; // 60 seconds per step
    }
    
    public class ToolBehavior : MonoBehaviour
    {
        public string toolName;
        private IVInsertionModule module;
        private bool isBeingUsed = false;
        
        public void Initialize(string name, IVInsertionModule ivModule)
        {
            toolName = name;
            module = ivModule;
        }
        
        public void OnToolActivated()
        {
            isBeingUsed = true;
            
            // Notify module that tool is being used
            if (module != null)
            {
                module.OnToolUsed(toolName, true);
            }
        }
        
        public void OnToolDeactivated()
        {
            isBeingUsed = false;
        }
    }
}