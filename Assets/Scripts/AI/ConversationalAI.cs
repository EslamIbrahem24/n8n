using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace EslamIdea.AI
{
    public class ConversationalAI : MonoBehaviour
    {
        [Header("AI Configuration")]
        public string openAIEndpoint = "https://api.openai.com/v1/chat/completions";
        public string openAIKey = "";
        public string modelName = "gpt-4";
        
        [Header("Patient Personality")]
        public PatientPersonality patientPersonality;
        public float responseDelay = 1.0f;
        
        [Header("Speech Recognition")]
        public bool enableSpeechRecognition = true;
        public float speechTimeout = 10.0f;
        
        [Header("Events")]
        public UnityEvent<string> OnPatientResponse;
        public UnityEvent<string> OnSpeechRecognized;
        public UnityEvent<string> OnAIError;
        
        private AudioSource audioSource;
        private bool isProcessing = false;
        
        [System.Serializable]
        public class PatientPersonality
        {
            public string name = "Sarah Johnson";
            public int age = 45;
            public string medicalCondition = "Dehydration";
            public string emotionalState = "Nervous";
            public string communicationStyle = "Direct but anxious";
            public List<string> commonResponses = new List<string>();
        }
        
        private void Start()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            
            InitializePatientPersonality();
        }
        
        private void InitializePatientPersonality()
        {
            patientPersonality.commonResponses.AddRange(new string[]
            {
                "I'm a bit nervous about this procedure.",
                "Thank you for explaining everything so clearly.",
                "Is this going to hurt?",
                "I trust you to take good care of me.",
                "Can you tell me what you're doing?",
                "I appreciate your patience with me."
            });
        }
        
        public void ProcessUserSpeech(string userInput)
        {
            if (isProcessing) return;
            
            StartCoroutine(GeneratePatientResponse(userInput));
        }
        
        private IEnumerator GeneratePatientResponse(string userInput)
        {
            isProcessing = true;
            
            // Analyze user input for required phrases
            var analysis = AnalyzeUserInput(userInput);
            
            // Generate contextual response
            string response = GenerateContextualResponse(userInput, analysis);
            
            // Simulate thinking time
            yield return new WaitForSeconds(responseDelay);
            
            // Trigger response event
            OnPatientResponse?.Invoke(response);
            
            // Play audio response if available
            PlayAudioResponse(response);
            
            isProcessing = false;
        }
        
        private UserInputAnalysis AnalyzeUserInput(string input)
        {
            var analysis = new UserInputAnalysis();
            input = input.ToLower();
            
            // Check for required phrases
            analysis.hasGreeting = input.Contains("hello") || input.Contains("hi") || input.Contains("good");
            analysis.hasIntroduction = input.Contains("i'm") || input.Contains("my name") || input.Contains("nurse");
            analysis.hasProcedureExplanation = input.Contains("procedure") || input.Contains("iv") || input.Contains("insert");
            analysis.hasConsentRequest = input.Contains("consent") || input.Contains("permission") || input.Contains("okay");
            
            // Analyze emotional tone
            analysis.isProfessional = input.Contains("professional") || input.Contains("careful") || input.Contains("sterile");
            analysis.isReassuring = input.Contains("don't worry") || input.Contains("gentle") || input.Contains("careful");
            
            return analysis;
        }
        
        private string GenerateContextualResponse(string userInput, UserInputAnalysis analysis)
        {
            var responses = new List<string>();
            
            // Generate response based on analysis
            if (!analysis.hasGreeting)
            {
                responses.Add("Hello there. I'm a bit nervous about this procedure.");
            }
            else if (!analysis.hasIntroduction)
            {
                responses.Add("It's nice to meet you. What's your name?");
            }
            else if (!analysis.hasProcedureExplanation)
            {
                responses.Add("Could you explain what you're going to do? I want to understand the procedure.");
            }
            else if (!analysis.hasConsentRequest)
            {
                responses.Add("That makes sense. Do I need to sign anything or give my permission?");
            }
            else
            {
                // All required elements present - generate positive response
                responses.Add("Thank you for being so thorough. I feel much more comfortable now.");
            }
            
            // Add emotional response based on user's approach
            if (analysis.isProfessional && analysis.isReassuring)
            {
                responses.Add("You seem very professional. I trust you'll take good care of me.");
            }
            else if (!analysis.isProfessional)
            {
                responses.Add("I'm still a bit nervous. Could you explain that again?");
            }
            
            // Select random response from available options
            return responses[Random.Range(0, responses.Count)];
        }
        
        private void PlayAudioResponse(string response)
        {
            // TODO: Implement text-to-speech or pre-recorded audio
            Debug.Log($"Patient says: {response}");
        }
        
        public void StartSpeechRecognition()
        {
            if (!enableSpeechRecognition) return;
            
            StartCoroutine(SpeechRecognitionCoroutine());
        }
        
        private IEnumerator SpeechRecognitionCoroutine()
        {
            // TODO: Implement actual speech recognition
            // For now, simulate with keyboard input
            Debug.Log("Speech recognition started. Press 'T' to simulate speech input.");
            
            yield return new WaitForSeconds(speechTimeout);
            
            if (!isProcessing)
            {
                OnAIError?.Invoke("Speech recognition timeout. Please try again.");
            }
        }
        
        [System.Serializable]
        public class UserInputAnalysis
        {
            public bool hasGreeting;
            public bool hasIntroduction;
            public bool hasProcedureExplanation;
            public bool hasConsentRequest;
            public bool isProfessional;
            public bool isReassuring;
        }
    }
}