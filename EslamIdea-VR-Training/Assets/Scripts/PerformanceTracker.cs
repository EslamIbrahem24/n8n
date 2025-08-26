using UnityEngine;
using System.Collections.Generic;
using System;

namespace EslamIdea.VRTraining
{
    /// <summary>
    /// Tracks user performance throughout the training session
    /// </summary>
    public class PerformanceTracker : MonoBehaviour
    {
        [Header("Session Settings")]
        [SerializeField] private bool enableDetailedTracking = true;
        [SerializeField] private float maxSessionTime = 1800f; // 30 minutes
        
        // Session data
        private SessionData currentSession;
        private List<PerformanceEvent> performanceEvents;
        private Dictionary<TrainingManager.TrainingModule, ModuleData> moduleData;
        
        // Timing
        private float sessionStartTime;
        private float currentModuleStartTime;
        
        // Events
        public System.Action<float> OnScoreUpdated;
        public System.Action<SessionData> OnSessionCompleted;
        public System.Action<string> OnPerformanceNote;
        
        [System.Serializable]
        public class SessionData
        {
            public string sessionId;
            public DateTime sessionDate;
            public float totalTime;
            public float finalScore;
            public int totalErrors;
            public int totalActions;
            public Dictionary<TrainingManager.TrainingModule, ModuleData> modules;
            public List<PerformanceEvent> events;
            
            public SessionData()
            {
                sessionId = System.Guid.NewGuid().ToString();
                sessionDate = DateTime.Now;
                modules = new Dictionary<TrainingManager.TrainingModule, ModuleData>();
                events = new List<PerformanceEvent>();
            }
        }
        
        [System.Serializable]
        public class ModuleData
        {
            public TrainingManager.TrainingModule moduleType;
            public float startTime;
            public float completionTime;
            public float moduleScore;
            public int moduleErrors;
            public int moduleActions;
            public bool completed;
            public List<string> feedback;
            
            public ModuleData(TrainingManager.TrainingModule type)
            {
                moduleType = type;
                feedback = new List<string>();
            }
        }
        
        [System.Serializable]
        public class PerformanceEvent
        {
            public float timestamp;
            public string eventType;
            public string description;
            public float scoreImpact;
            public TrainingManager.TrainingModule module;
            
            public PerformanceEvent(string type, string desc, float score, TrainingManager.TrainingModule mod)
            {
                timestamp = Time.time;
                eventType = type;
                description = desc;
                scoreImpact = score;
                module = mod;
            }
        }
        
        private void Awake()
        {
            InitializeTracking();
        }
        
        private void InitializeTracking()
        {
            performanceEvents = new List<PerformanceEvent>();
            moduleData = new Dictionary<TrainingManager.TrainingModule, ModuleData>();
            
            // Initialize module data
            foreach (TrainingManager.TrainingModule module in System.Enum.GetValues(typeof(TrainingManager.TrainingModule)))
            {
                moduleData[module] = new ModuleData(module);
            }
        }
        
        public void StartSession()
        {
            currentSession = new SessionData();
            sessionStartTime = Time.time;
            
            Debug.Log($"Performance tracking started - Session ID: {currentSession.sessionId}");
            RecordEvent("SessionStart", "Training session started", 0f, TrainingManager.TrainingModule.PreProcedure);
        }
        
        public void StartModule(TrainingManager.TrainingModule module)
        {
            currentModuleStartTime = Time.time;
            
            if (moduleData.ContainsKey(module))
            {
                moduleData[module].startTime = currentModuleStartTime;
                RecordEvent("ModuleStart", $"Started {module} module", 0f, module);
            }
        }
        
        public void CompleteModule(TrainingManager.TrainingModule module)
        {
            float moduleTime = Time.time - currentModuleStartTime;
            
            if (moduleData.ContainsKey(module))
            {
                var data = moduleData[module];
                data.completionTime = moduleTime;
                data.completed = true;
                data.moduleScore = CalculateModuleScore(module);
                
                RecordEvent("ModuleComplete", $"Completed {module} module in {moduleTime:F1}s", 
                           data.moduleScore, module);
                
                OnPerformanceNote?.Invoke($"{module} completed - Score: {data.moduleScore:F1}%");
            }
        }
        
        public void RecordCorrectAction(string action, TrainingManager.TrainingModule module, float scoreBonus = 5f)
        {
            if (moduleData.ContainsKey(module))
            {
                moduleData[module].moduleActions++;
            }
            
            RecordEvent("CorrectAction", action, scoreBonus, module);
            UpdateScore();
        }
        
        public void RecordError(string error, TrainingManager.TrainingModule module, float scorePenalty = -10f)
        {
            if (moduleData.ContainsKey(module))
            {
                moduleData[module].moduleErrors++;
                moduleData[module].feedback.Add($"Error: {error}");
            }
            
            RecordEvent("Error", error, scorePenalty, module);
            UpdateScore();
            
            OnPerformanceNote?.Invoke($"Error recorded: {error}");
        }
        
        public void RecordTiming(string task, float time, TrainingManager.TrainingModule module)
        {
            float scoreModifier = 0f;
            
            // Different timing benchmarks for different tasks
            switch (task.ToLower())
            {
                case "patient_identification":
                    scoreModifier = time < 30f ? 5f : time > 60f ? -5f : 0f;
                    break;
                case "supply_gathering":
                    scoreModifier = time < 45f ? 5f : time > 90f ? -5f : 0f;
                    break;
                case "iv_insertion":
                    scoreModifier = time < 60f ? 10f : time > 120f ? -10f : 0f;
                    break;
                case "documentation":
                    scoreModifier = time < 30f ? 5f : time > 60f ? -5f : 0f;
                    break;
            }
            
            RecordEvent("TimingRecord", $"{task} completed in {time:F1}s", scoreModifier, module);
            
            if (scoreModifier != 0f)
            {
                UpdateScore();
            }
        }
        
        public void RecordUserInteraction(string interaction, TrainingManager.TrainingModule module)
        {
            RecordEvent("UserInteraction", interaction, 0f, module);
            
            if (moduleData.ContainsKey(module))
            {
                moduleData[module].moduleActions++;
            }
        }
        
        public void RecordAIInteraction(string aiResponse, float qualityScore, TrainingManager.TrainingModule module)
        {
            float scoreModifier = Mathf.Lerp(-5f, 5f, qualityScore);
            RecordEvent("AIInteraction", aiResponse, scoreModifier, module);
            
            if (moduleData.ContainsKey(module))
            {
                moduleData[module].feedback.Add($"AI Interaction: {aiResponse} (Quality: {qualityScore:F1})");
            }
            
            UpdateScore();
        }
        
        private void RecordEvent(string eventType, string description, float scoreImpact, TrainingManager.TrainingModule module)
        {
            var perfEvent = new PerformanceEvent(eventType, description, scoreImpact, module);
            performanceEvents.Add(perfEvent);
            
            if (enableDetailedTracking)
            {
                Debug.Log($"[Performance] {eventType}: {description} (+{scoreImpact:F1})");
            }
        }
        
        private float CalculateModuleScore(TrainingManager.TrainingModule module)
        {
            if (!moduleData.ContainsKey(module))
                return 0f;
            
            var data = moduleData[module];
            float baseScore = 100f;
            
            // Deduct points for errors
            baseScore -= data.moduleErrors * 10f;
            
            // Add bonus for actions
            baseScore += data.moduleActions * 2f;
            
            // Time bonus/penalty
            float timeBonus = 0f;
            switch (module)
            {
                case TrainingManager.TrainingModule.PreProcedure:
                    timeBonus = data.completionTime < 120f ? 10f : data.completionTime > 300f ? -20f : 0f;
                    break;
                case TrainingManager.TrainingModule.IVInsertion:
                    timeBonus = data.completionTime < 180f ? 15f : data.completionTime > 480f ? -30f : 0f;
                    break;
                case TrainingManager.TrainingModule.Documentation:
                    timeBonus = data.completionTime < 90f ? 10f : data.completionTime > 240f ? -15f : 0f;
                    break;
            }
            
            baseScore += timeBonus;
            
            return Mathf.Clamp(baseScore, 0f, 120f); // Allow up to 120% for excellent performance
        }
        
        private void UpdateScore()
        {
            float totalScore = 0f;
            int completedModules = 0;
            
            foreach (var module in moduleData.Values)
            {
                if (module.completed)
                {
                    totalScore += module.moduleScore;
                    completedModules++;
                }
            }
            
            float currentScore = completedModules > 0 ? totalScore / completedModules : 0f;
            OnScoreUpdated?.Invoke(currentScore);
        }
        
        public void CompleteSession()
        {
            float sessionTime = Time.time - sessionStartTime;
            
            currentSession.totalTime = sessionTime;
            currentSession.modules = new Dictionary<TrainingManager.TrainingModule, ModuleData>(moduleData);
            currentSession.events = new List<PerformanceEvent>(performanceEvents);
            
            // Calculate final statistics
            CalculateFinalStatistics();
            
            // Save session data
            SaveSessionData();
            
            OnSessionCompleted?.Invoke(currentSession);
            
            Debug.Log($"Session completed - Final Score: {currentSession.finalScore:F1}%, Time: {sessionTime:F1}s");
        }
        
        private void CalculateFinalStatistics()
        {
            float totalScore = 0f;
            int totalErrors = 0;
            int totalActions = 0;
            int completedModules = 0;
            
            foreach (var module in moduleData.Values)
            {
                if (module.completed)
                {
                    totalScore += module.moduleScore;
                    completedModules++;
                }
                totalErrors += module.moduleErrors;
                totalActions += module.moduleActions;
            }
            
            currentSession.finalScore = completedModules > 0 ? totalScore / completedModules : 0f;
            currentSession.totalErrors = totalErrors;
            currentSession.totalActions = totalActions;
        }
        
        private void SaveSessionData()
        {
            string json = JsonUtility.ToJson(currentSession, true);
            string fileName = $"session_{currentSession.sessionDate:yyyyMMdd_HHmmss}.json";
            string filePath = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            
            try
            {
                System.IO.File.WriteAllText(filePath, json);
                Debug.Log($"Session data saved to: {filePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save session data: {e.Message}");
            }
        }
        
        public SessionData GetSessionResults()
        {
            return currentSession;
        }
        
        public ModuleData GetModuleData(TrainingManager.TrainingModule module)
        {
            return moduleData.ContainsKey(module) ? moduleData[module] : null;
        }
        
        public List<PerformanceEvent> GetEventsForModule(TrainingManager.TrainingModule module)
        {
            return performanceEvents.FindAll(e => e.module == module);
        }
        
        public float GetCurrentScore()
        {
            float totalScore = 0f;
            int completedModules = 0;
            
            foreach (var module in moduleData.Values)
            {
                if (module.completed)
                {
                    totalScore += module.moduleScore;
                    completedModules++;
                }
            }
            
            return completedModules > 0 ? totalScore / completedModules : 0f;
        }
        
        public string GeneratePerformanceReport()
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine("=== TRAINING PERFORMANCE REPORT ===");
            report.AppendLine($"Session ID: {currentSession?.sessionId}");
            report.AppendLine($"Date: {currentSession?.sessionDate}");
            report.AppendLine($"Total Time: {currentSession?.totalTime:F1} seconds");
            report.AppendLine($"Final Score: {currentSession?.finalScore:F1}%");
            report.AppendLine($"Total Errors: {currentSession?.totalErrors}");
            report.AppendLine($"Total Actions: {currentSession?.totalActions}");
            report.AppendLine();
            
            foreach (var module in moduleData)
            {
                var data = module.Value;
                report.AppendLine($"--- {module.Key} Module ---");
                report.AppendLine($"Completed: {data.completed}");
                if (data.completed)
                {
                    report.AppendLine($"Time: {data.completionTime:F1}s");
                    report.AppendLine($"Score: {data.moduleScore:F1}%");
                }
                report.AppendLine($"Errors: {data.moduleErrors}");
                report.AppendLine($"Actions: {data.moduleActions}");
                
                if (data.feedback.Count > 0)
                {
                    report.AppendLine("Feedback:");
                    foreach (string feedback in data.feedback)
                    {
                        report.AppendLine($"  - {feedback}");
                    }
                }
                report.AppendLine();
            }
            
            return report.ToString();
        }
    }
}