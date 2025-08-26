using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using OpenAI;
using OpenAI.Chat;
using OpenAI.Audio;

namespace EslamIdea.AI
{
    public class AIConversationManager : MonoBehaviour
    {
        [Header("AI Configuration")]
        [SerializeField] private string openAIKey = "";
        [SerializeField] private string patientPersonality = "You are a 45-year-old patient named Sarah Johnson who is nervous about getting an IV. You should respond naturally to the nurse's questions and concerns.";
        
        [Header("Speech Recognition")]
        [SerializeField] private AudioSource microphoneSource;
        [SerializeField] private float recordingThreshold = 0.1f;
        [SerializeField] private int sampleRate = 16000;
        
        [Header("UI Elements")]
        [SerializeField] private Text patientResponseText;
        [SerializeField] private Text userSpeechText;
        [SerializeField] private Button startRecordingButton;
        [SerializeField] private Button stopRecordingButton;
        
        [Header("Audio")]
        [SerializeField] private AudioClip[] patientVoiceClips;
        [SerializeField] private AudioSource patientAudioSource;
        
        private OpenAIClient openAIClient;
        private bool isRecording = false;
        private AudioClip recordedClip;
        private List<ChatMessage> conversationHistory;
        
        // Patient state tracking
        private PatientEmotionalState emotionalState = PatientEmotionalState.Neutral;
        private float painLevel = 0f;
        private bool hasConsent = false;
        
        public enum PatientEmotionalState
        {
            Calm,
            Nervous,
            Anxious,
            InPain,
            Relieved
        }
        
        private void Start()
        {
            InitializeAI();
            SetupUI();
            SetupAudio();
        }
        
        private void InitializeAI()
        {
            if (!string.IsNullOrEmpty(openAIKey))
            {
                openAIClient = new OpenAIClient(openAIKey);
                conversationHistory = new List<ChatMessage>();
                
                // Initialize conversation with patient personality
                conversationHistory.Add(new ChatMessage(ChatRole.System, patientPersonality));
            }
            else
            {
                Debug.LogWarning("OpenAI API key not set. AI responses will be simulated.");
            }
        }
        
        private void SetupUI()
        {
            if (startRecordingButton != null)
                startRecordingButton.onClick.AddListener(StartRecording);
                
            if (stopRecordingButton != null)
                stopRecordingButton.onClick.AddListener(StopRecording);
        }
        
        private void SetupAudio()
        {
            if (microphoneSource == null)
                microphoneSource = gameObject.AddComponent<AudioSource>();
                
            if (patientAudioSource == null)
                patientAudioSource = gameObject.AddComponent<AudioSource>();
        }
        
        public async void StartRecording()
        {
            if (isRecording) return;
            
            isRecording = true;
            startRecordingButton.gameObject.SetActive(false);
            stopRecordingButton.gameObject.SetActive(true);
            
            // Start recording audio
            recordedClip = Microphone.Start(Microphone.devices[0], false, 10, sampleRate);
            
            // Visual feedback
            if (userSpeechText != null)
                userSpeechText.text = "Recording... Speak now.";
        }
        
        public async void StopRecording()
        {
            if (!isRecording) return;
            
            isRecording = false;
            startRecordingButton.gameObject.SetActive(true);
            stopRecordingButton.gameObject.SetActive(false);
            
            // Stop recording
            Microphone.End(Microphone.devices[0]);
            
            // Process the recorded audio
            await ProcessRecordedAudio();
        }
        
        private async Task ProcessRecordedAudio()
        {
            if (userSpeechText != null)
                userSpeechText.text = "Processing speech...";
            
            try
            {
                // Convert audio to text using OpenAI Whisper
                string transcribedText = await TranscribeAudio(recordedClip);
                
                if (userSpeechText != null)
                    userSpeechText.text = "You said: " + transcribedText;
                
                // Generate patient response
                string patientResponse = await GeneratePatientResponse(transcribedText);
                
                // Display and speak the response
                DisplayPatientResponse(patientResponse);
                SpeakPatientResponse(patientResponse);
                
                // Update patient state based on conversation
                UpdatePatientState(transcribedText, patientResponse);
                
            }
            catch (System.Exception e)
            {
                Debug.LogError("Error processing audio: " + e.Message);
                if (userSpeechText != null)
                    userSpeechText.text = "Error processing speech. Please try again.";
            }
        }
        
        private async Task<string> TranscribeAudio(AudioClip audioClip)
        {
            if (openAIClient == null)
            {
                // Simulate transcription for testing
                await Task.Delay(1000);
                return "Hello, I'm ready for the IV procedure.";
            }
            
            try
            {
                // Convert AudioClip to bytes for OpenAI API
                byte[] audioData = AudioClipToBytes(audioClip);
                
                var transcriptionRequest = new AudioTranscriptionRequest(audioData, "audio.wav");
                var transcriptionResponse = await openAIClient.GetAudioClient().GetTranscriptionAsync(transcriptionRequest);
                
                return transcriptionResponse.Text;
            }
            catch (System.Exception e)
            {
                Debug.LogError("Transcription error: " + e.Message);
                return "I couldn't understand what you said.";
            }
        }
        
        private async Task<string> GeneratePatientResponse(string userInput)
        {
            if (openAIClient == null)
            {
                // Simulate AI responses for testing
                return GenerateSimulatedResponse(userInput);
            }
            
            try
            {
                // Add user message to conversation history
                conversationHistory.Add(new ChatMessage(ChatRole.User, userInput));
                
                // Generate response using GPT-4
                var chatRequest = new ChatCompletionRequest(conversationHistory, "gpt-4");
                var chatResponse = await openAIClient.GetChatClient().GetChatCompletionsAsync(chatRequest);
                
                string response = chatResponse.Value.Choices[0].Message.Content;
                
                // Add AI response to conversation history
                conversationHistory.Add(new ChatMessage(ChatRole.Assistant, response));
                
                return response;
            }
            catch (System.Exception e)
            {
                Debug.LogError("AI response generation error: " + e.Message);
                return GenerateSimulatedResponse(userInput);
            }
        }
        
        private string GenerateSimulatedResponse(string userInput)
        {
            string input = userInput.ToLower();
            
            if (input.Contains("hello") || input.Contains("hi"))
                return "Hello! I'm a bit nervous about this IV procedure.";
            else if (input.Contains("procedure") || input.Contains("iv"))
                return "Can you explain what's going to happen? I'm worried it might hurt.";
            else if (input.Contains("hurt") || input.Contains("pain"))
                return "I'm really scared of needles. Will it be very painful?";
            else if (input.Contains("consent") || input.Contains("agree"))
                return "Yes, I understand and agree to the procedure. Please be gentle.";
            else if (input.Contains("name") || input.Contains("who"))
                return "My name is Sarah Johnson. I'm 45 years old.";
            else
                return "I'm listening. Please continue explaining.";
        }
        
        private void DisplayPatientResponse(string response)
        {
            if (patientResponseText != null)
                patientResponseText.text = "Patient: " + response;
        }
        
        private void SpeakPatientResponse(string response)
        {
            // For now, use text-to-speech or pre-recorded clips
            // In a full implementation, this would use OpenAI's TTS or similar service
            
            if (patientAudioSource != null && patientVoiceClips.Length > 0)
            {
                AudioClip randomClip = patientVoiceClips[Random.Range(0, patientVoiceClips.Length)];
                patientAudioSource.PlayOneShot(randomClip);
            }
        }
        
        private void UpdatePatientState(string userInput, string patientResponse)
        {
            // Analyze conversation to update patient emotional state
            string input = userInput.ToLower();
            
            if (input.Contains("gentle") || input.Contains("careful"))
                emotionalState = PatientEmotionalState.Calm;
            else if (input.Contains("hurt") || input.Contains("pain"))
                emotionalState = PatientEmotionalState.Anxious;
            else if (input.Contains("consent") || input.Contains("agree"))
                hasConsent = true;
        }
        
        private byte[] AudioClipToBytes(AudioClip clip)
        {
            // Convert AudioClip to byte array for API calls
            float[] samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);
            
            byte[] bytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short sample = (short)(samples[i] * 32767f);
                bytes[i * 2] = (byte)(sample & 0xff);
                bytes[i * 2 + 1] = (byte)((sample >> 8) & 0xff);
            }
            
            return bytes;
        }
        
        public PatientEmotionalState GetPatientEmotionalState()
        {
            return emotionalState;
        }
        
        public bool HasPatientConsent()
        {
            return hasConsent;
        }
        
        public float GetPatientPainLevel()
        {
            return painLevel;
        }
        
        public void SetPatientPainLevel(float level)
        {
            painLevel = Mathf.Clamp01(level);
            
            if (painLevel > 0.7f)
                emotionalState = PatientEmotionalState.InPain;
            else if (painLevel < 0.3f)
                emotionalState = PatientEmotionalState.Calm;
        }
    }
}