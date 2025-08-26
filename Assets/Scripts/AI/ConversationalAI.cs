using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System;

namespace EslamIdea.AI
{
    [System.Serializable]
    public class PatientResponse
    {
        public string triggerPhrase;
        public string[] responses;
        public float emotionalTone; // -1 to 1 (negative to positive)
        public bool requiresAction;
    }
    
    [System.Serializable]
    public class ConversationContext
    {
        public string currentProcedure;
        public float patientComfort;
        public int errorCount;
        public List<string> completedSteps;
        public float overallSatisfaction;
    }
    
    public class ConversationalAI : MonoBehaviour
    {
        [Header("AI Configuration")]
        public string patientName = "Sarah Johnson";
        public int patientAge = 34;
        public string patientCondition = "Dehydration";
        
        [Header("Response Templates")]
        public PatientResponse[] greetingResponses;
        public PatientResponse[] procedureResponses;
        public PatientResponse[] comfortResponses;
        public PatientResponse[] errorResponses;
        
        [Header("Speech Recognition")]
        public bool enableSpeechRecognition = true;
        public float speechConfidenceThreshold = 0.7f;
        
        [Header("Events")]
        public UnityEvent<string> onPatientSpeak;
        public UnityEvent<string> onSpeechRecognized;
        public UnityEvent<float> onEmotionalStateChange;
        
        private ConversationContext context;
        private AudioSource audioSource;
        private Dictionary<string, PatientResponse[]> responseCategories;
        
        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
                
            InitializeResponseCategories();
            InitializeContext();
        }
        
        private void InitializeResponseCategories()
        {
            responseCategories = new Dictionary<string, PatientResponse[]>
            {
                { "greeting", greetingResponses },
                { "procedure", procedureResponses },
                { "comfort", comfortResponses },
                { "error", errorResponses }
            };
        }
        
        private void InitializeContext()
        {
            context = new ConversationContext
            {
                currentProcedure = "IV Insertion",
                patientComfort = 0.5f,
                errorCount = 0,
                completedSteps = new List<string>(),
                overallSatisfaction = 0.5f
            };
        }
        
        public void ProcessUserSpeech(string userInput)
        {
            if (string.IsNullOrEmpty(userInput)) return;
            
            string lowerInput = userInput.ToLower();
            string response = GenerateResponse(lowerInput);
            
            if (!string.IsNullOrEmpty(response))
            {
                SpeakResponse(response);
                onSpeechRecognized?.Invoke(userInput);
            }
        }
        
        private string GenerateResponse(string userInput)
        {
            // Analyze user input for intent
            string intent = AnalyzeIntent(userInput);
            
            // Get appropriate response category
            if (responseCategories.ContainsKey(intent))
            {
                PatientResponse[] responses = responseCategories[intent];
                PatientResponse selectedResponse = SelectBestResponse(responses, userInput);
                
                if (selectedResponse != null)
                {
                    // Update context based on response
                    UpdateContext(selectedResponse, userInput);
                    
                    // Return random response from the selected template
                    return selectedResponse.responses[UnityEngine.Random.Range(0, selectedResponse.responses.Length)];
                }
            }
            
            // Fallback response
            return GenerateFallbackResponse(userInput);
        }
        
        private string AnalyzeIntent(string userInput)
        {
            if (ContainsPhrase(userInput, new[] { "hello", "hi", "good morning", "good afternoon" }))
                return "greeting";
                
            if (ContainsPhrase(userInput, new[] { "procedure", "iv", "insertion", "needle", "catheter" }))
                return "procedure";
                
            if (ContainsPhrase(userInput, new[] { "comfort", "pain", "hurt", "nervous", "scared" }))
                return "comfort";
                
            if (ContainsPhrase(userInput, new[] { "sorry", "mistake", "wrong", "error" }))
                return "error";
                
            return "procedure"; // Default to procedure-related
        }
        
        private bool ContainsPhrase(string input, string[] phrases)
        {
            foreach (string phrase in phrases)
            {
                if (input.Contains(phrase))
                    return true;
            }
            return false;
        }
        
        private PatientResponse SelectBestResponse(PatientResponse[] responses, string userInput)
        {
            // Simple selection based on trigger phrases
            foreach (PatientResponse response in responses)
            {
                if (userInput.Contains(response.triggerPhrase.ToLower()))
                {
                    return response;
                }
            }
            
            // Return first response if no specific match
            return responses.Length > 0 ? responses[0] : null;
        }
        
        private void UpdateContext(PatientResponse response, string userInput)
        {
            // Update emotional state
            context.patientComfort = Mathf.Clamp01(context.patientComfort + response.emotionalTone * 0.1f);
            
            // Update satisfaction based on comfort
            context.overallSatisfaction = context.patientComfort;
            
            onEmotionalStateChange?.Invoke(context.patientComfort);
        }
        
        private string GenerateFallbackResponse(string userInput)
        {
            string[] fallbacks = {
                "I understand. Please continue with the procedure.",
                "Thank you for explaining that to me.",
                "I'm doing my best to stay calm.",
                "Please let me know if you need anything else."
            };
            
            return fallbacks[UnityEngine.Random.Range(0, fallbacks.Length)];
        }
        
        public void SpeakResponse(string response)
        {
            Debug.Log($"Patient {patientName}: {response}");
            onPatientSpeak?.Invoke(response);
            
            // Here you would integrate with text-to-speech
            // For now, we'll just log the response
        }
        
        public void UpdateProcedureStep(string stepName, bool completed)
        {
            if (completed && !context.completedSteps.Contains(stepName))
            {
                context.completedSteps.Add(stepName);
                context.patientComfort += 0.1f;
            }
            else if (!completed)
            {
                context.errorCount++;
                context.patientComfort -= 0.2f;
            }
            
            context.patientComfort = Mathf.Clamp01(context.patientComfort);
            onEmotionalStateChange?.Invoke(context.patientComfort);
        }
        
        public ConversationContext GetContext()
        {
            return context;
        }
        
        public void ResetContext()
        {
            InitializeContext();
        }
    }
}