using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.XR.Interaction.Toolkit;

namespace EslamIdea.AI
{
    public class ConversationalAI : MonoBehaviour
    {
        [Header("AI Configuration")]
        public PatientPersonality patientPersonality = PatientPersonality.Cooperative;
        public float responseDelay = 1.0f;
        public bool enableVoiceRecognition = true;
        
        [Header("Patient Responses")]
        public AudioSource patientAudioSource;
        public List<AudioClip> greetingResponses;
        public List<AudioClip> procedureResponses;
        public List<AudioClip> painResponses;
        public List<AudioClip> consentResponses;
        
        [Header("Required Phrases")]
        public List<string> requiredGreetingPhrases = new List<string> { "hello", "hi", "good morning", "good afternoon" };
        public List<string> requiredIntroductionPhrases = new List<string> { "nurse", "my name", "i'm" };
        public List<string> requiredProcedurePhrases = new List<string> { "iv", "needle", "procedure", "insert" };
        public List<string> requiredConsentPhrases = new List<string> { "consent", "permission", "okay", "yes" };
        
        [Header("Conversation State")]
        public ConversationPhase currentPhase = ConversationPhase.Greeting;
        public bool greetingCompleted = false;
        public bool introductionCompleted = false;
        public bool procedureExplained = false;
        public bool consentObtained = false;
        
        private SpeechRecognition speechRecognition;
        private PatientBehavior patientBehavior;
        private Dictionary<ConversationPhase, List<string>> phaseKeywords;
        
        public enum PatientPersonality
        {
            Cooperative,
            Nervous,
            Difficult,
            Elderly
        }
        
        public enum ConversationPhase
        {
            Greeting,
            Introduction,
            ProcedureExplanation,
            Consent,
            DuringProcedure,
            PostProcedure
        }
        
        private void Start()
        {
            InitializeConversationalAI();
        }
        
        private void InitializeConversationalAI()
        {
            // Initialize speech recognition
            if (enableVoiceRecognition)
            {
                speechRecognition = gameObject.AddComponent<SpeechRecognition>();
                speechRecognition.OnSpeechRecognized += HandleSpeechInput;
            }
            
            // Initialize patient behavior
            patientBehavior = gameObject.AddComponent<PatientBehavior>();
            patientBehavior.Initialize(patientPersonality);
            
            // Set up phase keywords
            SetupPhaseKeywords();
            
            // Start conversation
            StartCoroutine(InitiateConversation());
        }
        
        private void SetupPhaseKeywords()
        {
            phaseKeywords = new Dictionary<ConversationPhase, List<string>>
            {
                { ConversationPhase.Greeting, requiredGreetingPhrases },
                { ConversationPhase.Introduction, requiredIntroductionPhrases },
                { ConversationPhase.ProcedureExplanation, requiredProcedurePhrases },
                { ConversationPhase.Consent, requiredConsentPhrases }
            };
        }
        
        private IEnumerator InitiateConversation()
        {
            // Wait for user to approach
            yield return new WaitForSeconds(2.0f);
            
            // Patient initiates conversation
            PlayPatientResponse(ConversationPhase.Greeting);
        }
        
        private void HandleSpeechInput(string recognizedSpeech)
        {
            string lowerSpeech = recognizedSpeech.ToLower();
            
            // Check current phase requirements
            CheckPhaseCompletion(lowerSpeech);
            
            // Generate appropriate patient response
            GeneratePatientResponse(lowerSpeech);
            
            // Update conversation state
            UpdateConversationState();
        }
        
        private void CheckPhaseCompletion(string speech)
        {
            switch (currentPhase)
            {
                case ConversationPhase.Greeting:
                    if (ContainsAnyKeyword(speech, requiredGreetingPhrases))
                    {
                        greetingCompleted = true;
                        currentPhase = ConversationPhase.Introduction;
                    }
                    break;
                    
                case ConversationPhase.Introduction:
                    if (ContainsAnyKeyword(speech, requiredIntroductionPhrases))
                    {
                        introductionCompleted = true;
                        currentPhase = ConversationPhase.ProcedureExplanation;
                    }
                    break;
                    
                case ConversationPhase.ProcedureExplanation:
                    if (ContainsAnyKeyword(speech, requiredProcedurePhrases))
                    {
                        procedureExplained = true;
                        currentPhase = ConversationPhase.Consent;
                    }
                    break;
                    
                case ConversationPhase.Consent:
                    if (ContainsAnyKeyword(speech, requiredConsentPhrases))
                    {
                        consentObtained = true;
                        currentPhase = ConversationPhase.DuringProcedure;
                        OnConversationComplete();
                    }
                    break;
            }
        }
        
        private bool ContainsAnyKeyword(string speech, List<string> keywords)
        {
            foreach (string keyword in keywords)
            {
                if (speech.Contains(keyword))
                {
                    return true;
                }
            }
            return false;
        }
        
        private void GeneratePatientResponse(string userSpeech)
        {
            // Analyze user speech for emotional content
            float userTone = AnalyzeUserTone(userSpeech);
            
            // Generate contextually appropriate response
            string response = patientBehavior.GenerateResponse(currentPhase, userTone, userSpeech);
            
            // Play the response
            PlayPatientResponse(currentPhase, response);
        }
        
        private float AnalyzeUserTone(string speech)
        {
            // Simple tone analysis based on keywords
            float tone = 0.5f; // Neutral default
            
            if (speech.Contains("please") || speech.Contains("thank you"))
                tone += 0.2f;
            if (speech.Contains("sorry") || speech.Contains("apologize"))
                tone += 0.1f;
            if (speech.Contains("hurry") || speech.Contains("quick"))
                tone -= 0.1f;
            if (speech.Contains("gentle") || speech.Contains("careful"))
                tone += 0.15f;
                
            return Mathf.Clamp01(tone);
        }
        
        private void PlayPatientResponse(ConversationPhase phase, string customResponse = "")
        {
            if (patientAudioSource == null) return;
            
            AudioClip clipToPlay = null;
            
            if (!string.IsNullOrEmpty(customResponse))
            {
                // Use custom response (text-to-speech would be implemented here)
                Debug.Log($"Patient says: {customResponse}");
            }
            else
            {
                // Select appropriate audio clip based on phase
                switch (phase)
                {
                    case ConversationPhase.Greeting:
                        clipToPlay = GetRandomClip(greetingResponses);
                        break;
                    case ConversationPhase.ProcedureExplanation:
                        clipToPlay = GetRandomClip(procedureResponses);
                        break;
                    case ConversationPhase.Consent:
                        clipToPlay = GetRandomClip(consentResponses);
                        break;
                }
            }
            
            if (clipToPlay != null)
            {
                patientAudioSource.clip = clipToPlay;
                patientAudioSource.Play();
            }
        }
        
        private AudioClip GetRandomClip(List<AudioClip> clips)
        {
            if (clips == null || clips.Count == 0) return null;
            return clips[Random.Range(0, clips.Count)];
        }
        
        private void UpdateConversationState()
        {
            // Check if all required phases are complete
            if (greetingCompleted && introductionCompleted && procedureExplained && consentObtained)
            {
                currentPhase = ConversationPhase.DuringProcedure;
            }
        }
        
        private void OnConversationComplete()
        {
            Debug.Log("Conversation phase completed! Patient is ready for procedure.");
            
            // Notify other systems that conversation is complete
            var gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                // Enable IV insertion procedure
                // This would trigger the next phase of training
            }
        }
        
        public bool IsConversationComplete()
        {
            return greetingCompleted && introductionCompleted && procedureExplained && consentObtained;
        }
        
        public void ResetConversation()
        {
            currentPhase = ConversationPhase.Greeting;
            greetingCompleted = false;
            introductionCompleted = false;
            procedureExplained = false;
            consentObtained = false;
        }
        
        public void SetPatientPersonality(PatientPersonality personality)
        {
            patientPersonality = personality;
            if (patientBehavior != null)
            {
                patientBehavior.UpdatePersonality(personality);
            }
        }
    }
}