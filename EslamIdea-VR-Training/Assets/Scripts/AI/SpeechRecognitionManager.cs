using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace EslamIdea.VRTraining.AI
{
    /// <summary>
    /// Manages speech recognition and text-to-speech for AI interactions
    /// </summary>
    public class SpeechRecognitionManager : MonoBehaviour
    {
        [Header("Speech Recognition Settings")]
        [SerializeField] private bool enableSpeechRecognition = true;
        [SerializeField] private float listenTimeout = 5f;
        [SerializeField] private float silenceThreshold = 0.1f;
        [SerializeField] private int maxRecordingTime = 30;
        
        [Header("Text-to-Speech Settings")]
        [SerializeField] private bool enableTextToSpeech = true;
        [SerializeField] private AudioSource speechAudioSource;
        [SerializeField] private float speechVolume = 1f;
        [SerializeField] private float speechPitch = 1f;
        
        [Header("Voice Recognition")]
        [SerializeField] private List<VoiceCommand> recognizedCommands;
        [SerializeField] private Dictionary<string, System.Action<string>> commandCallbacks;
        
        // State tracking
        private bool isListening = false;
        private bool isSpeaking = false;
        private StringBuilder recognizedText;
        private Queue<string> speechQueue;
        
        // Audio recording simulation
        private bool isRecording = false;
        private float recordingStartTime;
        private List<float> audioBuffer;
        
        // Components
        private AIPatientController aiPatient;
        private TrainingManager trainingManager;
        
        // Events
        public System.Action<string> OnSpeechRecognized;
        public System.Action<string> OnTextToSpeechStarted;
        public System.Action OnTextToSpeechCompleted;
        public System.Action<bool> OnListeningStatusChanged;
        
        [System.Serializable]
        public class VoiceCommand
        {
            public string command;
            public List<string> keywords;
            public string category;
            public float confidence;
            public System.Action<string> callback;
        }
        
        private void Awake()
        {
            InitializeSpeechSystem();
        }
        
        private void Start()
        {
            aiPatient = FindObjectOfType<AIPatientController>();
            trainingManager = FindObjectOfType<TrainingManager>();
            
            SetupVoiceCommands();
        }
        
        private void InitializeSpeechSystem()
        {
            recognizedText = new StringBuilder();
            speechQueue = new Queue<string>();
            audioBuffer = new List<float>();
            commandCallbacks = new Dictionary<string, System.Action<string>>();
            
            if (speechAudioSource == null)
            {
                speechAudioSource = gameObject.AddComponent<AudioSource>();
            }
            
            speechAudioSource.volume = speechVolume;
            speechAudioSource.pitch = speechPitch;
        }
        
        private void SetupVoiceCommands()
        {
            recognizedCommands = new List<VoiceCommand>
            {
                new VoiceCommand
                {
                    command = "greeting",
                    keywords = new List<string> { "hello", "hi", "good morning", "good afternoon" },
                    category = "social",
                    confidence = 0.8f
                },
                new VoiceCommand
                {
                    command = "introduction",
                    keywords = new List<string> { "my name is", "i am", "nurse" },
                    category = "introduction",
                    confidence = 0.7f
                },
                new VoiceCommand
                {
                    command = "procedure_explanation",
                    keywords = new List<string> { "iv", "procedure", "insert", "needle", "medication" },
                    category = "explanation",
                    confidence = 0.8f
                },
                new VoiceCommand
                {
                    command = "consent_request",
                    keywords = new List<string> { "consent", "permission", "okay", "proceed", "ready" },
                    category = "consent",
                    confidence = 0.9f
                },
                new VoiceCommand
                {
                    command = "pain_assessment",
                    keywords = new List<string> { "pain", "hurt", "comfortable", "feel" },
                    category = "assessment",
                    confidence = 0.7f
                },
                new VoiceCommand
                {
                    command = "reassurance",
                    keywords = new List<string> { "okay", "fine", "gentle", "careful", "almost done" },
                    category = "comfort",
                    confidence = 0.6f
                }
            };
            
            // Setup command callbacks
            commandCallbacks["greeting"] = ProcessGreeting;
            commandCallbacks["introduction"] = ProcessIntroduction;
            commandCallbacks["procedure_explanation"] = ProcessProcedureExplanation;
            commandCallbacks["consent_request"] = ProcessConsentRequest;
            commandCallbacks["pain_assessment"] = ProcessPainAssessment;
            commandCallbacks["reassurance"] = ProcessReassurance;
        }
        
        public void StartListening()
        {
            if (!enableSpeechRecognition || isListening) return;
            
            isListening = true;
            recognizedText.Clear();
            
            OnListeningStatusChanged?.Invoke(true);
            
            Debug.Log("Speech recognition started");
            StartCoroutine(ListeningCoroutine());
        }
        
        public void StopListening()
        {
            if (!isListening) return;
            
            isListening = false;
            OnListeningStatusChanged?.Invoke(false);
            
            ProcessRecognizedSpeech();
            Debug.Log("Speech recognition stopped");
        }
        
        private IEnumerator ListeningCoroutine()
        {
            float listeningTime = 0f;
            
            while (isListening && listeningTime < listenTimeout)
            {
                // Simulate speech recognition
                // In a real implementation, this would interface with platform-specific speech recognition
                SimulateSpeechInput();
                
                listeningTime += Time.deltaTime;
                yield return null;
            }
            
            if (isListening)
            {
                StopListening();
            }
        }
        
        private void SimulateSpeechInput()
        {
            // Simulate speech input based on current training context
            // This is a simplified simulation - real implementation would use actual speech recognition
            
            var currentModule = trainingManager?.GetCurrentModule();
            
            // Generate contextual speech based on training state
            if (UnityEngine.Random.Range(0f, 1f) < 0.01f) // 1% chance per frame to simulate speech
            {
                string simulatedSpeech = GenerateContextualSpeech(currentModule);
                if (!string.IsNullOrEmpty(simulatedSpeech))
                {
                    recognizedText.Append(simulatedSpeech + " ");
                }
            }
        }
        
        private string GenerateContextualSpeech(TrainingManager.TrainingModule? currentModule)
        {
            if (currentModule == null) return "";
            
            switch (currentModule.Value)
            {
                case TrainingManager.TrainingModule.PreProcedure:
                    return GeneratePreProcedureSpeech();
                case TrainingManager.TrainingModule.IVInsertion:
                    return GenerateIVInsertionSpeech();
                case TrainingManager.TrainingModule.Documentation:
                    return GenerateDocumentationSpeech();
                default:
                    return "";
            }
        }
        
        private string GeneratePreProcedureSpeech()
        {
            string[] phrases = {
                "Hello, I'm your nurse today",
                "I need to start an IV for your medication",
                "Do you have any questions about the procedure",
                "I'll be as gentle as possible",
                "This will help us give you your medications"
            };
            
            return phrases[UnityEngine.Random.Range(0, phrases.Length)];
        }
        
        private string GenerateIVInsertionSpeech()
        {
            string[] phrases = {
                "You'll feel a small pinch",
                "Try to relax your arm",
                "Almost done",
                "How are you feeling",
                "Let me know if you need anything"
            };
            
            return phrases[UnityEngine.Random.Range(0, phrases.Length)];
        }
        
        private string GenerateDocumentationSpeech()
        {
            string[] phrases = {
                "Patient tolerated procedure well",
                "IV inserted successfully on first attempt",
                "No complications observed",
                "Patient education provided",
                "Will continue to monitor insertion site"
            };
            
            return phrases[UnityEngine.Random.Range(0, phrases.Length)];
        }
        
        private void ProcessRecognizedSpeech()
        {
            string speech = recognizedText.ToString().Trim();
            if (string.IsNullOrEmpty(speech)) return;
            
            Debug.Log($"Recognized speech: {speech}");
            OnSpeechRecognized?.Invoke(speech);
            
            // Analyze speech for commands
            AnalyzeSpeechForCommands(speech);
            
            // Send to AI patient for response
            if (aiPatient != null)
            {
                aiPatient.ProcessNurseSpeech(speech);
            }
            
            // Record for performance tracking
            var performanceTracker = FindObjectOfType<PerformanceTracker>();
            if (performanceTracker != null)
            {
                var currentModule = trainingManager?.GetCurrentModule() ?? TrainingManager.TrainingModule.PreProcedure;
                performanceTracker.RecordUserInteraction($"Speech: {speech}", currentModule);
            }
        }
        
        private void AnalyzeSpeechForCommands(string speech)
        {
            string lowerSpeech = speech.ToLower();
            
            foreach (var command in recognizedCommands)
            {
                float confidence = CalculateCommandConfidence(lowerSpeech, command);
                
                if (confidence >= command.confidence)
                {
                    ExecuteCommand(command.command, speech, confidence);
                    break; // Execute only the first matching command
                }
            }
        }
        
        private float CalculateCommandConfidence(string speech, VoiceCommand command)
        {
            float confidence = 0f;
            int matchCount = 0;
            
            foreach (string keyword in command.keywords)
            {
                if (speech.Contains(keyword.ToLower()))
                {
                    matchCount++;
                    confidence += 1f / command.keywords.Count;
                }
            }
            
            // Boost confidence for multiple keyword matches
            if (matchCount > 1)
            {
                confidence *= 1.2f;
            }
            
            return Mathf.Clamp01(confidence);
        }
        
        private void ExecuteCommand(string commandName, string originalSpeech, float confidence)
        {
            Debug.Log($"Executing command: {commandName} (confidence: {confidence:F2})");
            
            if (commandCallbacks.ContainsKey(commandName))
            {
                commandCallbacks[commandName]?.Invoke(originalSpeech);
            }
            
            // Record successful command recognition
            var performanceTracker = FindObjectOfType<PerformanceTracker>();
            if (performanceTracker != null)
            {
                var currentModule = trainingManager?.GetCurrentModule() ?? TrainingManager.TrainingModule.PreProcedure;
                performanceTracker.RecordAIInteraction($"Command recognized: {commandName}", confidence, currentModule);
            }
        }
        
        // Command processing methods
        private void ProcessGreeting(string speech)
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Good greeting! The patient feels welcomed.", FeedbackType.Success);
            }
        }
        
        private void ProcessIntroduction(string speech)
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Excellent introduction! Professional communication is important.", FeedbackType.Success);
            }
        }
        
        private void ProcessProcedureExplanation(string speech)
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Good explanation! Patients appreciate knowing what to expect.", FeedbackType.Success);
            }
        }
        
        private void ProcessConsentRequest(string speech)
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Consent obtained properly! Always important before procedures.", FeedbackType.Success);
            }
        }
        
        private void ProcessPainAssessment(string speech)
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Good patient assessment! Always monitor patient comfort.", FeedbackType.Success);
            }
        }
        
        private void ProcessReassurance(string speech)
        {
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Excellent patient care! Reassurance helps reduce anxiety.", FeedbackType.Success);
            }
        }
        
        public void SpeakText(string text)
        {
            if (!enableTextToSpeech || string.IsNullOrEmpty(text)) return;
            
            speechQueue.Enqueue(text);
            
            if (!isSpeaking)
            {
                StartCoroutine(ProcessSpeechQueue());
            }
        }
        
        private IEnumerator ProcessSpeechQueue()
        {
            while (speechQueue.Count > 0)
            {
                string textToSpeak = speechQueue.Dequeue();
                yield return StartCoroutine(SpeakTextCoroutine(textToSpeak));
            }
        }
        
        private IEnumerator SpeakTextCoroutine(string text)
        {
            isSpeaking = true;
            OnTextToSpeechStarted?.Invoke(text);
            
            Debug.Log($"Speaking: {text}");
            
            // Simulate text-to-speech duration based on text length
            float speakingDuration = CalculateSpeakingDuration(text);
            
            // In a real implementation, this would trigger actual TTS
            yield return new WaitForSeconds(speakingDuration);
            
            isSpeaking = false;
            OnTextToSpeechCompleted?.Invoke();
        }
        
        private float CalculateSpeakingDuration(string text)
        {
            // Estimate speaking duration: ~150 words per minute average
            int wordCount = text.Split(' ').Length;
            float wordsPerSecond = 150f / 60f; // 2.5 words per second
            return wordCount / wordsPerSecond + 0.5f; // Add small buffer
        }
        
        public void SetSpeechRecognitionEnabled(bool enabled)
        {
            enableSpeechRecognition = enabled;
            
            if (!enabled && isListening)
            {
                StopListening();
            }
        }
        
        public void SetTextToSpeechEnabled(bool enabled)
        {
            enableTextToSpeech = enabled;
            
            if (!enabled)
            {
                speechQueue.Clear();
                StopAllCoroutines();
                isSpeaking = false;
            }
        }
        
        public bool IsListening()
        {
            return isListening;
        }
        
        public bool IsSpeaking()
        {
            return isSpeaking;
        }
        
        public void AddCustomCommand(string commandName, List<string> keywords, string category, float confidence, System.Action<string> callback)
        {
            var command = new VoiceCommand
            {
                command = commandName,
                keywords = keywords,
                category = category,
                confidence = confidence
            };
            
            recognizedCommands.Add(command);
            commandCallbacks[commandName] = callback;
        }
        
        public void RemoveCustomCommand(string commandName)
        {
            recognizedCommands.RemoveAll(cmd => cmd.command == commandName);
            commandCallbacks.Remove(commandName);
        }
        
        public List<VoiceCommand> GetRecognizedCommands()
        {
            return new List<VoiceCommand>(recognizedCommands);
        }
        
        public string GetLastRecognizedText()
        {
            return recognizedText.ToString();
        }
        
        // Voice-to-text for documentation
        public void StartDictation(System.Action<string> onDictationComplete)
        {
            StartCoroutine(DictationCoroutine(onDictationComplete));
        }
        
        private IEnumerator DictationCoroutine(System.Action<string> onComplete)
        {
            StartListening();
            
            yield return new WaitForSeconds(10f); // 10 second dictation window
            
            StopListening();
            
            string dictatedText = GenerateDictatedText();
            onComplete?.Invoke(dictatedText);
        }
        
        private string GenerateDictatedText()
        {
            // Generate realistic nursing notes based on current training state
            var notes = new StringBuilder();
            var currentModule = trainingManager?.GetCurrentModule();
            
            if (currentModule == TrainingManager.TrainingModule.Documentation)
            {
                notes.AppendLine($"IV insertion completed at {System.DateTime.Now:HH:mm}.");
                notes.AppendLine("Patient remained cooperative throughout the procedure.");
                notes.AppendLine("20G catheter inserted in right antecubital fossa on first attempt.");
                notes.AppendLine("Good blood return observed. Catheter secured with tape.");
                notes.AppendLine("Patient verbalized understanding of IV care instructions.");
                notes.AppendLine("No immediate complications noted. Site clean and dry.");
                notes.AppendLine("Will continue to monitor insertion site per protocol.");
            }
            
            return notes.ToString();
        }
    }
}