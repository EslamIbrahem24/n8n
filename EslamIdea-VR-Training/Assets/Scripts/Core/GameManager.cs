using UnityEngine;
using System.Collections;

namespace EslamIdea.VRTraining.Core
{
    /// <summary>
    /// Main game manager that coordinates all systems
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("System References")]
        [SerializeField] private TrainingManager trainingManager;
        [SerializeField] private HandTrackingManager handTrackingManager;
        [SerializeField] private HapticFeedbackManager hapticManager;
        [SerializeField] private PerformanceTracker performanceTracker;
        [SerializeField] private AI.SpeechRecognitionManager speechManager;
        
        [Header("Game Settings")]
        [SerializeField] private bool autoStartTraining = true;
        [SerializeField] private float initializationDelay = 2f;
        
        // Singleton pattern
        private static GameManager instance;
        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<GameManager>();
                }
                return instance;
            }
        }
        
        // System status
        private bool isInitialized = false;
        private bool isTrainingActive = false;
        
        // Events
        public System.Action OnSystemsInitialized;
        public System.Action OnTrainingStarted;
        public System.Action OnTrainingCompleted;
        
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            StartCoroutine(InitializeSystems());
        }
        
        private IEnumerator InitializeSystems()
        {
            Debug.Log("Initializing VR Training Systems...");
            
            yield return new WaitForSeconds(initializationDelay);
            
            // Find system components if not assigned
            FindSystemComponents();
            
            // Initialize systems in order
            yield return InitializeTrainingManager();
            yield return InitializeHandTracking();
            yield return InitializeHaptics();
            yield return InitializePerformanceTracking();
            yield return InitializeSpeechRecognition();
            
            isInitialized = true;
            OnSystemsInitialized?.Invoke();
            
            Debug.Log("All systems initialized successfully!");
            
            if (autoStartTraining)
            {
                StartTraining();
            }
        }
        
        private void FindSystemComponents()
        {
            if (trainingManager == null)
                trainingManager = FindObjectOfType<TrainingManager>();
            
            if (handTrackingManager == null)
                handTrackingManager = FindObjectOfType<HandTrackingManager>();
            
            if (hapticManager == null)
                hapticManager = FindObjectOfType<HapticFeedbackManager>();
            
            if (performanceTracker == null)
                performanceTracker = FindObjectOfType<PerformanceTracker>();
            
            if (speechManager == null)
                speechManager = FindObjectOfType<AI.SpeechRecognitionManager>();
        }
        
        private IEnumerator InitializeTrainingManager()
        {
            if (trainingManager != null)
            {
                Debug.Log("Initializing Training Manager...");
                // Training manager initializes itself
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        private IEnumerator InitializeHandTracking()
        {
            if (handTrackingManager != null)
            {
                Debug.Log("Initializing Hand Tracking...");
                
                // Subscribe to hand tracking events
                handTrackingManager.OnLeftHandTrackingChanged += OnHandTrackingChanged;
                handTrackingManager.OnRightHandTrackingChanged += OnHandTrackingChanged;
                
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        private IEnumerator InitializeHaptics()
        {
            if (hapticManager != null)
            {
                Debug.Log("Initializing Haptic Feedback...");
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        private IEnumerator InitializePerformanceTracking()
        {
            if (performanceTracker != null)
            {
                Debug.Log("Initializing Performance Tracking...");
                
                // Subscribe to performance events
                performanceTracker.OnScoreUpdated += OnScoreUpdated;
                
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        private IEnumerator InitializeSpeechRecognition()
        {
            if (speechManager != null)
            {
                Debug.Log("Initializing Speech Recognition...");
                
                // Subscribe to speech events
                speechManager.OnSpeechRecognized += OnSpeechRecognized;
                speechManager.OnListeningStatusChanged += OnListeningStatusChanged;
                
                yield return new WaitForSeconds(0.3f);
            }
        }
        
        public void StartTraining()
        {
            if (!isInitialized)
            {
                Debug.LogWarning("Cannot start training - systems not initialized yet");
                return;
            }
            
            if (isTrainingActive)
            {
                Debug.LogWarning("Training already active");
                return;
            }
            
            isTrainingActive = true;
            OnTrainingStarted?.Invoke();
            
            if (trainingManager != null)
            {
                trainingManager.StartTraining();
            }
            
            Debug.Log("Training started!");
        }
        
        public void StopTraining()
        {
            if (!isTrainingActive) return;
            
            isTrainingActive = false;
            OnTrainingCompleted?.Invoke();
            
            Debug.Log("Training stopped!");
        }
        
        public void RestartTraining()
        {
            StopTraining();
            StartCoroutine(RestartTrainingCoroutine());
        }
        
        private IEnumerator RestartTrainingCoroutine()
        {
            yield return new WaitForSeconds(1f);
            StartTraining();
        }
        
        public void PauseTraining()
        {
            Time.timeScale = 0f;
            Debug.Log("Training paused");
        }
        
        public void ResumeTraining()
        {
            Time.timeScale = 1f;
            Debug.Log("Training resumed");
        }
        
        // Event handlers
        private void OnHandTrackingChanged(bool isTracked)
        {
            Debug.Log($"Hand tracking status changed: {isTracked}");
        }
        
        private void OnScoreUpdated(float score)
        {
            Debug.Log($"Score updated: {score:F1}%");
        }
        
        private void OnSpeechRecognized(string speech)
        {
            Debug.Log($"Speech recognized: {speech}");
        }
        
        private void OnListeningStatusChanged(bool isListening)
        {
            Debug.Log($"Listening status: {isListening}");
        }
        
        // Public getters
        public TrainingManager GetTrainingManager() => trainingManager;
        public HandTrackingManager GetHandTrackingManager() => handTrackingManager;
        public HapticFeedbackManager GetHapticManager() => hapticManager;
        public PerformanceTracker GetPerformanceTracker() => performanceTracker;
        public AI.SpeechRecognitionManager GetSpeechManager() => speechManager;
        
        public bool IsInitialized() => isInitialized;
        public bool IsTrainingActive() => isTrainingActive;
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            if (handTrackingManager != null)
            {
                handTrackingManager.OnLeftHandTrackingChanged -= OnHandTrackingChanged;
                handTrackingManager.OnRightHandTrackingChanged -= OnHandTrackingChanged;
            }
            
            if (performanceTracker != null)
            {
                performanceTracker.OnScoreUpdated -= OnScoreUpdated;
            }
            
            if (speechManager != null)
            {
                speechManager.OnSpeechRecognized -= OnSpeechRecognized;
                speechManager.OnListeningStatusChanged -= OnListeningStatusChanged;
            }
        }
    }
}