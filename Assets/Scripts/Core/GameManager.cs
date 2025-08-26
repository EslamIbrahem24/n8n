using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections;
using System.Collections.Generic;

namespace EslamIdea.Core
{
    public enum SimulationModule
    {
        PreProcedure,
        IVInsertion,
        PostProcedure
    }

    public class GameManager : MonoBehaviour
    {
        [Header("Module Management")]
        [SerializeField] private SimulationModule currentModule = SimulationModule.PreProcedure;
        [SerializeField] private GameObject[] moduleScenes;
        
        [Header("XR Components")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private XRInteractionManager interactionManager;
        
        [Header("AI Integration")]
        [SerializeField] private AIConversationManager conversationManager;
        [SerializeField] private PerformanceTracker performanceTracker;
        
        [Header("UI")]
        [SerializeField] private GameObject mainMenuUI;
        [SerializeField] private GameObject moduleTransitionUI;
        
        private Dictionary<SimulationModule, GameObject> moduleMap;
        private bool isTransitioning = false;
        
        public static GameManager Instance { get; private set; }
        public SimulationModule CurrentModule => currentModule;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeModules();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            SetupXRComponents();
            StartModule(SimulationModule.PreProcedure);
        }
        
        private void InitializeModules()
        {
            moduleMap = new Dictionary<SimulationModule, GameObject>();
            
            for (int i = 0; i < moduleScenes.Length; i++)
            {
                SimulationModule module = (SimulationModule)i;
                moduleMap[module] = moduleScenes[i];
                moduleScenes[i].SetActive(false);
            }
        }
        
        private void SetupXRComponents()
        {
            if (xrOrigin == null)
                xrOrigin = FindObjectOfType<XROrigin>();
                
            if (interactionManager == null)
                interactionManager = FindObjectOfType<XRInteractionManager>();
        }
        
        public void StartModule(SimulationModule module)
        {
            if (isTransitioning) return;
            
            StartCoroutine(TransitionToModule(module));
        }
        
        private IEnumerator TransitionToModule(SimulationModule newModule)
        {
            isTransitioning = true;
            
            // Show transition UI
            if (moduleTransitionUI != null)
                moduleTransitionUI.SetActive(true);
            
            // Deactivate current module
            if (moduleMap.ContainsKey(currentModule))
                moduleMap[currentModule].SetActive(false);
            
            // Wait for transition
            yield return new WaitForSeconds(1f);
            
            // Activate new module
            currentModule = newModule;
            if (moduleMap.ContainsKey(currentModule))
                moduleMap[currentModule].SetActive(true);
            
            // Initialize module-specific components
            InitializeModuleComponents(currentModule);
            
            // Hide transition UI
            if (moduleTransitionUI != null)
                moduleTransitionUI.SetActive(false);
            
            isTransitioning = false;
        }
        
        private void InitializeModuleComponents(SimulationModule module)
        {
            switch (module)
            {
                case SimulationModule.PreProcedure:
                    InitializePreProcedure();
                    break;
                case SimulationModule.IVInsertion:
                    InitializeIVInsertion();
                    break;
                case SimulationModule.PostProcedure:
                    InitializePostProcedure();
                    break;
            }
        }
        
        private void InitializePreProcedure()
        {
            // Initialize MR components and patient setup
            var preProcedureManager = FindObjectOfType<PreProcedureManager>();
            if (preProcedureManager != null)
                preProcedureManager.Initialize();
        }
        
        private void InitializeIVInsertion()
        {
            // Initialize VR scene and patient AI
            var ivManager = FindObjectOfType<IVInsertionManager>();
            if (ivManager != null)
                ivManager.Initialize();
        }
        
        private void InitializePostProcedure()
        {
            // Initialize documentation and performance review
            var postManager = FindObjectOfType<PostProcedureManager>();
            if (postManager != null)
                postManager.Initialize();
        }
        
        public void CompleteModule(SimulationModule module)
        {
            // Record performance data
            if (performanceTracker != null)
                performanceTracker.RecordModuleCompletion(module);
            
            // Auto-advance to next module or show completion
            switch (module)
            {
                case SimulationModule.PreProcedure:
                    StartModule(SimulationModule.IVInsertion);
                    break;
                case SimulationModule.IVInsertion:
                    StartModule(SimulationModule.PostProcedure);
                    break;
                case SimulationModule.PostProcedure:
                    ShowFinalResults();
                    break;
            }
        }
        
        private void ShowFinalResults()
        {
            // Show final performance summary
            if (performanceTracker != null)
                performanceTracker.ShowFinalReport();
        }
        
        public void RestartSimulation()
        {
            StartModule(SimulationModule.PreProcedure);
        }
        
        public void QuitSimulation()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}