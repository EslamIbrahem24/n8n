using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections;

namespace EslamIdea.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Module Management")]
        public ModuleBase currentModule;
        public ModuleBase[] availableModules;
        
        [Header("XR References")]
        public XROrigin xrOrigin;
        public XRInteractionManager interactionManager;
        
        [Header("Audio")]
        public AudioSource backgroundAudio;
        public AudioSource feedbackAudio;
        
        [Header("UI")]
        public Canvas mainCanvas;
        public Canvas worldSpaceCanvas;
        
        private static GameManager _instance;
        public static GameManager Instance => _instance;
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            InitializeXR();
            StartCoroutine(LoadInitialModule());
        }
        
        private void InitializeXR()
        {
            if (xrOrigin == null)
                xrOrigin = FindObjectOfType<XROrigin>();
                
            if (interactionManager == null)
                interactionManager = FindObjectOfType<XRInteractionManager>();
        }
        
        private IEnumerator LoadInitialModule()
        {
            yield return new WaitForSeconds(1f);
            
            if (availableModules.Length > 0)
            {
                LoadModule(availableModules[0]);
            }
        }
        
        public void LoadModule(ModuleBase module)
        {
            if (currentModule != null)
            {
                currentModule.OnModuleExit();
            }
            
            currentModule = module;
            currentModule.OnModuleEnter();
            
            Debug.Log($"Loaded module: {module.GetType().Name}");
        }
        
        public void LoadModuleByIndex(int index)
        {
            if (index >= 0 && index < availableModules.Length)
            {
                LoadModule(availableModules[index]);
            }
        }
        
        public void LoadNextModule()
        {
            if (currentModule == null) return;
            
            for (int i = 0; i < availableModules.Length; i++)
            {
                if (availableModules[i] == currentModule)
                {
                    int nextIndex = (i + 1) % availableModules.Length;
                    LoadModule(availableModules[nextIndex]);
                    break;
                }
            }
        }
        
        public void RestartCurrentModule()
        {
            if (currentModule != null)
            {
                currentModule.RestartModule();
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