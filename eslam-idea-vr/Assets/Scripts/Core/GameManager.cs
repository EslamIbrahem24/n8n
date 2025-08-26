using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace EslamIdea.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Module Management")]
        public ModuleType currentModule = ModuleType.PreProcedure;
        
        [Header("Scene References")]
        public string preProcedureScene = "PreProcedureScene";
        public string ivInsertionScene = "IVInsertionScene";
        public string postProcedureScene = "PostProcedureScene";
        
        [Header("Performance Settings")]
        public bool enablePerformanceMonitoring = true;
        public float targetFrameRate = 90f;
        
        public static GameManager Instance { get; private set; }
        
        public enum ModuleType
        {
            PreProcedure,
            IVInsertion,
            PostProcedure
        }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeGame();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            Application.targetFrameRate = (int)targetFrameRate;
            QualitySettings.vSyncCount = 0;
        }
        
        private void InitializeGame()
        {
            // Initialize XR settings
            UnityEngine.XR.XRSettings.enabled = true;
            
            // Set up performance monitoring
            if (enablePerformanceMonitoring)
            {
                StartCoroutine(MonitorPerformance());
            }
        }
        
        public void LoadModule(ModuleType moduleType)
        {
            currentModule = moduleType;
            string sceneName = GetSceneNameForModule(moduleType);
            
            if (!string.IsNullOrEmpty(sceneName))
            {
                StartCoroutine(LoadModuleAsync(sceneName));
            }
        }
        
        private string GetSceneNameForModule(ModuleType module)
        {
            switch (module)
            {
                case ModuleType.PreProcedure:
                    return preProcedureScene;
                case ModuleType.IVInsertion:
                    return ivInsertionScene;
                case ModuleType.PostProcedure:
                    return postProcedureScene;
                default:
                    return preProcedureScene;
            }
        }
        
        private IEnumerator LoadModuleAsync(string sceneName)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            
            while (!asyncLoad.isDone)
            {
                yield return null;
            }
            
            // Initialize the loaded module
            InitializeModule(currentModule);
        }
        
        private void InitializeModule(ModuleType module)
        {
            switch (module)
            {
                case ModuleType.PreProcedure:
                    // Initialize pre-procedure setup
                    break;
                case ModuleType.IVInsertion:
                    // Initialize IV insertion simulation
                    break;
                case ModuleType.PostProcedure:
                    // Initialize post-procedure documentation
                    break;
            }
        }
        
        public void CompleteCurrentModule()
        {
            switch (currentModule)
            {
                case ModuleType.PreProcedure:
                    LoadModule(ModuleType.IVInsertion);
                    break;
                case ModuleType.IVInsertion:
                    LoadModule(ModuleType.PostProcedure);
                    break;
                case ModuleType.PostProcedure:
                    // Training complete - return to main menu or restart
                    LoadModule(ModuleType.PreProcedure);
                    break;
            }
        }
        
        private IEnumerator MonitorPerformance()
        {
            while (true)
            {
                float currentFPS = 1.0f / Time.deltaTime;
                
                if (currentFPS < targetFrameRate * 0.8f)
                {
                    Debug.LogWarning($"Performance warning: FPS dropped to {currentFPS:F1}");
                    // Implement performance optimization strategies
                }
                
                yield return new WaitForSeconds(1.0f);
            }
        }
        
        public void QuitApplication()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}