using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace EslamIdea.VRTraining.Core
{
    /// <summary>
    /// Manages scene transitions and module loading
    /// </summary>
    public class SceneManager : MonoBehaviour
    {
        [Header("Scene Configuration")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string trainingScene = "MainTrainingScene";
        [SerializeField] private string calibrationScene = "VRCalibration";
        
        [Header("Loading Screen")]
        [SerializeField] private GameObject loadingScreen;
        [SerializeField] private UnityEngine.UI.Slider loadingProgressBar;
        [SerializeField] private TMPro.TextMeshProUGUI loadingText;
        
        // Singleton pattern
        private static SceneManager instance;
        public static SceneManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<SceneManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("SceneManager");
                        instance = go.AddComponent<SceneManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }
        
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            // Hide loading screen initially
            if (loadingScreen != null)
                loadingScreen.SetActive(false);
        }
        
        public void LoadMainMenu()
        {
            LoadSceneAsync(mainMenuScene);
        }
        
        public void LoadTrainingScene()
        {
            LoadSceneAsync(trainingScene);
        }
        
        public void LoadCalibrationScene()
        {
            LoadSceneAsync(calibrationScene);
        }
        
        public void LoadSceneAsync(string sceneName)
        {
            StartCoroutine(LoadSceneCoroutine(sceneName));
        }
        
        private IEnumerator LoadSceneCoroutine(string sceneName)
        {
            // Show loading screen
            if (loadingScreen != null)
                loadingScreen.SetActive(true);
            
            UpdateLoadingText($"Loading {sceneName}...");
            UpdateLoadingProgress(0f);
            
            // Start loading the scene
            AsyncOperation asyncLoad = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName);
            asyncLoad.allowSceneActivation = false;
            
            // Wait until the scene is almost loaded
            while (asyncLoad.progress < 0.9f)
            {
                float progress = asyncLoad.progress / 0.9f;
                UpdateLoadingProgress(progress);
                yield return null;
            }
            
            UpdateLoadingText("Finalizing...");
            UpdateLoadingProgress(1f);
            
            // Small delay for smooth transition
            yield return new WaitForSeconds(0.5f);
            
            // Activate the scene
            asyncLoad.allowSceneActivation = true;
            
            // Wait for scene to be fully loaded
            yield return new WaitUntil(() => asyncLoad.isDone);
            
            // Hide loading screen
            if (loadingScreen != null)
                loadingScreen.SetActive(false);
        }
        
        private void UpdateLoadingProgress(float progress)
        {
            if (loadingProgressBar != null)
            {
                loadingProgressBar.value = progress;
            }
        }
        
        private void UpdateLoadingText(string text)
        {
            if (loadingText != null)
            {
                loadingText.text = text;
            }
        }
        
        public void QuitApplication()
        {
            Application.Quit();
        }
        
        public void RestartCurrentScene()
        {
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            LoadSceneAsync(currentScene);
        }
    }
}