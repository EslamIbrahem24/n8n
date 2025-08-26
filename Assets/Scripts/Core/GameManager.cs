using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace EslamIdea.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Simulation Settings")]
        public SimulationModule currentModule = SimulationModule.Preparation;
        public bool isMixedRealityMode = true;
        
        [Header("Performance Settings")]
        public int targetFrameRate = 90;
        public bool enableHaptics = true;
        
        [Header("AI Settings")]
        public bool enableConversationalAI = true;
        public string openAIKey = "";
        
        public static GameManager Instance { get; private set; }
        
        public enum SimulationModule
        {
            Preparation,
            IVInsertion,
            Documentation
        }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeSimulation();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            
            // Initialize XR settings
            InitializeXR();
        }
        
        private void InitializeSimulation()
        {
            Debug.Log("Initializing Eslam Idea Nurse Training Simulation");
            
            // Load initial module
            LoadModule(currentModule);
        }
        
        private void InitializeXR()
        {
            // Configure XR settings for Quest 3
            UnityEngine.XR.XRSettings.enabled = true;
            UnityEngine.XR.XRSettings.eyeTextureResolutionScale = 1.0f;
        }
        
        public void LoadModule(SimulationModule module)
        {
            currentModule = module;
            
            switch (module)
            {
                case SimulationModule.Preparation:
                    isMixedRealityMode = true;
                    LoadPreparationScene();
                    break;
                    
                case SimulationModule.IVInsertion:
                    isMixedRealityMode = false;
                    LoadIVInsertionScene();
                    break;
                    
                case SimulationModule.Documentation:
                    isMixedRealityMode = true;
                    LoadDocumentationScene();
                    break;
            }
        }
        
        private void LoadPreparationScene()
        {
            StartCoroutine(LoadSceneAsync("PreparationScene"));
        }
        
        private void LoadIVInsertionScene()
        {
            StartCoroutine(LoadSceneAsync("IVInsertionScene"));
        }
        
        private void LoadDocumentationScene()
        {
            StartCoroutine(LoadSceneAsync("DocumentationScene"));
        }
        
        private IEnumerator LoadSceneAsync(string sceneName)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            
            while (!asyncLoad.isDone)
            {
                yield return null;
            }
            
            Debug.Log($"Loaded scene: {sceneName}");
        }
        
        public void CompleteModule()
        {
            switch (currentModule)
            {
                case SimulationModule.Preparation:
                    LoadModule(SimulationModule.IVInsertion);
                    break;
                    
                case SimulationModule.IVInsertion:
                    LoadModule(SimulationModule.Documentation);
                    break;
                    
                case SimulationModule.Documentation:
                    ShowFinalResults();
                    break;
            }
        }
        
        private void ShowFinalResults()
        {
            Debug.Log("Simulation completed! Showing final results.");
            // TODO: Implement final results display
        }
        
        public void RestartSimulation()
        {
            LoadModule(SimulationModule.Preparation);
        }
        
        public void QuitSimulation()
        {
            Application.Quit();
        }
    }
}