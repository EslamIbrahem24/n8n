using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace EslamIdea.VRTraining
{
    /// <summary>
    /// Controls the AI patient behavior, conversation, and responses
    /// </summary>
    public class AIPatientController : MonoBehaviour
    {
        [Header("Patient Configuration")]
        [SerializeField] private string patientName = "Sarah Johnson";
        [SerializeField] private int patientAge = 45;
        [SerializeField] private string patientCondition = "Routine IV insertion for medication";
        [SerializeField] private float anxietyLevel = 0.3f; // 0-1 scale
        
        [Header("Audio Components")]
        [SerializeField] private AudioSource voiceAudioSource;
        [SerializeField] private List<AudioClip> greetingResponses;
        [SerializeField] private List<AudioClip> nervousResponses;
        [SerializeField] private List<AudioClip> painResponses;
        [SerializeField] private List<AudioClip> thankYouResponses;
        
        [Header("Animation")]
        [SerializeField] private Animator patientAnimator;
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform armTransform;
        
        // Speech Recognition (simulated for now)
        private Dictionary<string, System.Action> speechResponses;
        private ConversationState currentState;
        private bool hasGivenConsent = false;
        private bool isNervous = true;
        private float painLevel = 0f;
        
        // AI Response Templates
        private List<string> greetingResponseTexts = new List<string>
        {
            "Hello, nice to meet you.",
            "Hi there, I'm a bit nervous about this.",
            "Hello, is this going to hurt much?",
            "Hi, I've never had an IV before."
        };
        
        private List<string> explanationResponseTexts = new List<string>
        {
            "Thank you for explaining that to me.",
            "That makes me feel a bit better.",
            "Okay, I understand. I'm still a little worried though.",
            "I appreciate you taking the time to explain."
        };
        
        private List<string> consentResponseTexts = new List<string>
        {
            "Yes, you can proceed. I'm ready.",
            "Okay, I give my consent. Please be gentle.",
            "Yes, go ahead. Just let me know what you're doing.",
            "I consent to the procedure."
        };
        
        private List<string> painResponseTexts = new List<string>
        {
            "Ow, that hurt a little.",
            "I felt that, but I'm okay.",
            "That was uncomfortable.",
            "Is it supposed to feel like that?"
        };
        
        public enum ConversationState
        {
            Initial,
            Greeted,
            ProcedureExplained,
            ConsentGiven,
            ProcedureStarted,
            ProcedureComplete
        }
        
        // Events
        public System.Action<string> OnPatientSpeech;
        public System.Action<bool> OnConsentGiven;
        public System.Action<float> OnAnxietyChanged;
        public System.Action<float> OnPainResponse;
        
        private void Awake()
        {
            InitializeSpeechResponses();
            currentState = ConversationState.Initial;
        }
        
        private void Start()
        {
            StartCoroutine(InitialPatientBehavior());
        }
        
        private void InitializeSpeechResponses()
        {
            speechResponses = new Dictionary<string, System.Action>
            {
                {"hello", RespondToGreeting},
                {"hi", RespondToGreeting},
                {"good morning", RespondToGreeting},
                {"good afternoon", RespondToGreeting},
                {"my name", RespondToIntroduction},
                {"i am", RespondToIntroduction},
                {"nurse", RespondToNurseIntroduction},
                {"iv", RespondToProcedureExplanation},
                {"procedure", RespondToProcedureExplanation},
                {"insert", RespondToProcedureExplanation},
                {"medication", RespondToProcedureExplanation},
                {"consent", RespondToConsentRequest},
                {"permission", RespondToConsentRequest},
                {"okay", RespondToConsentRequest},
                {"ready", RespondToConsentRequest}
            };
        }
        
        private IEnumerator InitialPatientBehavior()
        {
            yield return new WaitForSeconds(1f);
            
            // Patient shows initial nervousness
            if (patientAnimator != null)
            {
                patientAnimator.SetFloat("Anxiety", anxietyLevel);
                patientAnimator.SetTrigger("LookAround");
            }
            
            yield return new WaitForSeconds(3f);
            
            // Patient looks expectantly for nurse if no greeting yet
            if (currentState == ConversationState.Initial)
            {
                SpeakToPatient("I wonder when the nurse will be here...", 0.5f);
            }
        }
        
        public void ProcessNurseSpeech(string speech)
        {
            string lowerSpeech = speech.ToLower();
            
            foreach (var keyword in speechResponses.Keys)
            {
                if (lowerSpeech.Contains(keyword))
                {
                    speechResponses[keyword]?.Invoke();
                    break;
                }
            }
        }
        
        private void RespondToGreeting()
        {
            if (currentState == ConversationState.Initial)
            {
                currentState = ConversationState.Greeted;
                string response = greetingResponseTexts[Random.Range(0, greetingResponseTexts.Count)];
                SpeakToPatient(response, 0.3f);
                
                // Reduce anxiety slightly
                ChangeAnxiety(-0.1f);
                
                if (patientAnimator != null)
                {
                    patientAnimator.SetTrigger("Smile");
                }
            }
        }
        
        private void RespondToIntroduction()
        {
            if (currentState == ConversationState.Greeted)
            {
                SpeakToPatient($"Nice to meet you. I'm {patientName}.", 0.2f);
                ChangeAnxiety(-0.1f);
            }
        }
        
        private void RespondToNurseIntroduction()
        {
            SpeakToPatient("Thank you, I feel better knowing you're taking care of me.", 0.2f);
            ChangeAnxiety(-0.15f);
        }
        
        private void RespondToProcedureExplanation()
        {
            if (currentState >= ConversationState.Greeted)
            {
                currentState = ConversationState.ProcedureExplained;
                string response = explanationResponseTexts[Random.Range(0, explanationResponseTexts.Count)];
                SpeakToPatient(response, 0.2f);
                
                ChangeAnxiety(-0.2f);
                
                if (patientAnimator != null)
                {
                    patientAnimator.SetTrigger("Nod");
                }
            }
        }
        
        private void RespondToConsentRequest()
        {
            if (currentState >= ConversationState.ProcedureExplained && !hasGivenConsent)
            {
                currentState = ConversationState.ConsentGiven;
                hasGivenConsent = true;
                
                string response = consentResponseTexts[Random.Range(0, consentResponseTexts.Count)];
                SpeakToPatient(response, 0.1f);
                
                OnConsentGiven?.Invoke(true);
                
                if (patientAnimator != null)
                {
                    patientAnimator.SetTrigger("PrepareArm");
                }
            }
        }
        
        public void OnProcedureStarted()
        {
            currentState = ConversationState.ProcedureStarted;
            SpeakToPatient("Okay, I'm ready. Please be gentle.", 0.4f);
            
            if (patientAnimator != null)
            {
                patientAnimator.SetFloat("Tension", 0.6f);
            }
        }
        
        public void OnTourniquetApplied()
        {
            SpeakToPatient("I can feel that, but it's okay.", 0.3f);
            ChangeAnxiety(0.1f);
        }
        
        public void OnIVInserted(bool successful)
        {
            if (successful)
            {
                SpeakToPatient("I felt a little pinch, but that wasn't too bad.", 0.2f);
                painLevel = 0.3f;
            }
            else
            {
                string response = painResponseTexts[Random.Range(0, painResponseTexts.Count)];
                SpeakToPatient(response, 0.6f);
                painLevel = 0.7f;
                ChangeAnxiety(0.3f);
                
                if (patientAnimator != null)
                {
                    patientAnimator.SetTrigger("PainReaction");
                }
            }
            
            OnPainResponse?.Invoke(painLevel);
        }
        
        public void OnProcedureCompleted(bool successful)
        {
            currentState = ConversationState.ProcedureComplete;
            
            if (successful)
            {
                SpeakToPatient("Thank you, that went better than I expected.", 0.1f);
                ChangeAnxiety(-0.3f);
                
                if (patientAnimator != null)
                {
                    patientAnimator.SetTrigger("Relief");
                }
            }
            else
            {
                SpeakToPatient("That was more uncomfortable than I hoped.", 0.5f);
            }
        }
        
        private void SpeakToPatient(string text, float anxietyChange)
        {
            Debug.Log($"Patient says: {text}");
            OnPatientSpeech?.Invoke(text);
            
            // Play audio if available
            if (voiceAudioSource != null && greetingResponses.Count > 0)
            {
                AudioClip clipToPlay = greetingResponses[Random.Range(0, greetingResponses.Count)];
                voiceAudioSource.PlayOneShot(clipToPlay);
            }
            
            // Animate mouth movement
            if (patientAnimator != null)
            {
                patientAnimator.SetTrigger("Speak");
            }
            
            ChangeAnxiety(anxietyChange);
        }
        
        private void ChangeAnxiety(float change)
        {
            anxietyLevel = Mathf.Clamp01(anxietyLevel + change);
            OnAnxietyChanged?.Invoke(anxietyLevel);
            
            if (patientAnimator != null)
            {
                patientAnimator.SetFloat("Anxiety", anxietyLevel);
            }
            
            // Change voice characteristics based on anxiety
            if (voiceAudioSource != null)
            {
                voiceAudioSource.pitch = 1f + (anxietyLevel * 0.2f);
            }
        }
        
        public void LookAtNurse(Transform nursePosition)
        {
            if (headTransform != null)
            {
                Vector3 directionToNurse = (nursePosition.position - headTransform.position).normalized;
                Quaternion lookRotation = Quaternion.LookRotation(directionToNurse);
                StartCoroutine(SmoothLookAt(lookRotation));
            }
        }
        
        private IEnumerator SmoothLookAt(Quaternion targetRotation)
        {
            Quaternion startRotation = headTransform.rotation;
            float duration = 1f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                headTransform.rotation = Quaternion.Slerp(startRotation, targetRotation, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            headTransform.rotation = targetRotation;
        }
        
        public bool HasGivenConsent()
        {
            return hasGivenConsent;
        }
        
        public ConversationState GetCurrentState()
        {
            return currentState;
        }
        
        public float GetAnxietyLevel()
        {
            return anxietyLevel;
        }
        
        public float GetPainLevel()
        {
            return painLevel;
        }
        
        public string GetPatientInfo()
        {
            return $"Name: {patientName}, Age: {patientAge}, Condition: {patientCondition}";
        }
    }
}