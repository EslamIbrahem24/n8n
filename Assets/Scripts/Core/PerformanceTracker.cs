using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

namespace EslamIdea.Core
{
    public class PerformanceTracker : MonoBehaviour
    {
        [Header("Performance Data")]
        [SerializeField] private Dictionary<SimulationModule, ModulePerformance> modulePerformances;
        [SerializeField] private float totalSimulationTime;
        [SerializeField] private int totalErrors;
        [SerializeField] private float overallScore;
        
        [Header("UI Elements")]
        [SerializeField] private GameObject performanceReportUI;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text timeText;
        [SerializeField] private Text errorsText;
        [SerializeField] private Transform reportContentParent;
        [SerializeField] private GameObject reportEntryPrefab;
        
        [Header("Scoring Weights")]
        [SerializeField] private float timeWeight = 0.2f;
        [SerializeField] private float accuracyWeight = 0.6f;
        [SerializeField] private float communicationWeight = 0.2f;
        
        private float simulationStartTime;
        private bool isTracking = false;
        
        [System.Serializable]
        public class ModulePerformance
        {
            public SimulationModule module;
            public float completionTime;
            public int errors;
            public float accuracy;
            public float communicationScore;
            public float moduleScore;
            public List<string> errorDetails;
            public bool isCompleted;
        }
        
        [System.Serializable]
        public class PerformanceMetrics
        {
            public float totalTime;
            public int totalErrors;
            public float overallAccuracy;
            public float communicationScore;
            public float finalScore;
            public List<string> improvementAreas;
        }
        
        private void Start()
        {
            InitializePerformanceTracking();
        }
        
        private void InitializePerformanceTracking()
        {
            modulePerformances = new Dictionary<SimulationModule, ModulePerformance>();
            
            foreach (SimulationModule module in System.Enum.GetValues(typeof(SimulationModule)))
            {
                modulePerformances[module] = new ModulePerformance
                {
                    module = module,
                    completionTime = 0f,
                    errors = 0,
                    accuracy = 0f,
                    communicationScore = 0f,
                    moduleScore = 0f,
                    errorDetails = new List<string>(),
                    isCompleted = false
                };
            }
            
            simulationStartTime = Time.time;
            isTracking = true;
        }
        
        public void RecordModuleCompletion(SimulationModule module)
        {
            if (!modulePerformances.ContainsKey(module)) return;
            
            var performance = modulePerformances[module];
            performance.isCompleted = true;
            performance.completionTime = Time.time - simulationStartTime;
            
            // Calculate module-specific scores
            CalculateModuleScore(module);
            
            Debug.Log($"Module {module} completed. Score: {performance.moduleScore:F1}%");
        }
        
        private void CalculateModuleScore(SimulationModule module)
        {
            var performance = modulePerformances[module];
            
            switch (module)
            {
                case SimulationModule.PreProcedure:
                    CalculatePreProcedureScore(performance);
                    break;
                case SimulationModule.IVInsertion:
                    CalculateIVInsertionScore(performance);
                    break;
                case SimulationModule.PostProcedure:
                    CalculatePostProcedureScore(performance);
                    break;
            }
            
            // Calculate overall score
            CalculateOverallScore();
        }
        
        private void CalculatePreProcedureScore(ModulePerformance performance)
        {
            // Pre-procedure scoring based on supply selection and setup
            float supplyAccuracy = CalculateSupplyAccuracy();
            float setupEfficiency = CalculateSetupEfficiency();
            
            performance.accuracy = (supplyAccuracy + setupEfficiency) / 2f;
            performance.communicationScore = 0f; // No communication in this module
            performance.moduleScore = performance.accuracy;
        }
        
        private void CalculateIVInsertionScore(ModulePerformance performance)
        {
            // Get IV insertion specific data
            var ivManager = FindObjectOfType<IVInsertion.IVInsertionManager>();
            if (ivManager != null)
            {
                performance.completionTime = ivManager.GetProcedureTime();
                performance.errors = ivManager.GetErrors().Count;
                
                // Calculate accuracy based on completed steps
                int totalSteps = 5; // Communication, Tourniquet, Cleaning, Insertion, Dressing
                int completedSteps = ivManager.GetCompletedSteps();
                performance.accuracy = (float)completedSteps / totalSteps;
                
                // Communication score from AI conversation
                var conversationManager = FindObjectOfType<AI.AIConversationManager>();
                if (conversationManager != null)
                {
                    performance.communicationScore = CalculateCommunicationScore(conversationManager);
                }
                
                // Calculate weighted module score
                performance.moduleScore = (performance.accuracy * accuracyWeight) + 
                                       (performance.communicationScore * communicationWeight);
            }
        }
        
        private void CalculatePostProcedureScore(ModulePerformance performance)
        {
            // Post-procedure scoring based on documentation accuracy
            float documentationAccuracy = CalculateDocumentationAccuracy();
            performance.accuracy = documentationAccuracy;
            performance.communicationScore = 0f;
            performance.moduleScore = performance.accuracy;
        }
        
        private float CalculateSupplyAccuracy()
        {
            // This would be calculated based on supply selection in pre-procedure
            // For now, return a simulated value
            return Random.Range(0.8f, 1.0f);
        }
        
        private float CalculateSetupEfficiency()
        {
            // This would be calculated based on setup time and organization
            // For now, return a simulated value
            return Random.Range(0.7f, 1.0f);
        }
        
        private float CalculateCommunicationScore(AI.AIConversationManager conversationManager)
        {
            // Calculate communication score based on:
            // - Greeting and introduction
            // - Procedure explanation
            // - Consent obtained
            // - Patient comfort maintained
            
            float score = 0f;
            
            if (conversationManager.HasPatientConsent())
                score += 0.4f;
                
            var emotionalState = conversationManager.GetPatientEmotionalState();
            if (emotionalState == AI.AIConversationManager.PatientEmotionalState.Calm ||
                emotionalState == AI.AIConversationManager.PatientEmotionalState.Relieved)
                score += 0.3f;
                
            // Add points for basic communication
            score += 0.3f;
            
            return Mathf.Clamp01(score);
        }
        
        private float CalculateDocumentationAccuracy()
        {
            // This would be calculated based on documentation completeness
            // For now, return a simulated value
            return Random.Range(0.8f, 1.0f);
        }
        
        private void CalculateOverallScore()
        {
            float totalScore = 0f;
            int completedModules = 0;
            
            foreach (var performance in modulePerformances.Values)
            {
                if (performance.isCompleted)
                {
                    totalScore += performance.moduleScore;
                    completedModules++;
                }
            }
            
            if (completedModules > 0)
            {
                overallScore = totalScore / completedModules;
            }
            
            totalSimulationTime = Time.time - simulationStartTime;
            totalErrors = modulePerformances.Values.Sum(p => p.errors);
        }
        
        public void RecordError(SimulationModule module, string errorDescription, IVInsertion.IVInsertionManager.ErrorSeverity severity)
        {
            if (!modulePerformances.ContainsKey(module)) return;
            
            var performance = modulePerformances[module];
            performance.errors++;
            performance.errorDetails.Add($"{errorDescription} (Severity: {severity})");
            
            // Update total errors
            totalErrors++;
        }
        
        public PerformanceMetrics GetFinalMetrics()
        {
            CalculateOverallScore();
            
            var metrics = new PerformanceMetrics
            {
                totalTime = totalSimulationTime,
                totalErrors = totalErrors,
                overallAccuracy = modulePerformances.Values.Average(p => p.accuracy),
                communicationScore = modulePerformances.Values.Average(p => p.communicationScore),
                finalScore = overallScore,
                improvementAreas = GenerateImprovementAreas()
            };
            
            return metrics;
        }
        
        private List<string> GenerateImprovementAreas()
        {
            var areas = new List<string>();
            
            foreach (var performance in modulePerformances.Values)
            {
                if (performance.accuracy < 0.8f)
                {
                    areas.Add($"Improve accuracy in {performance.module} module");
                }
                
                if (performance.errors > 2)
                {
                    areas.Add($"Reduce errors in {performance.module} module");
                }
                
                if (performance.communicationScore < 0.7f && performance.module == SimulationModule.IVInsertion)
                {
                    areas.Add("Improve patient communication skills");
                }
            }
            
            if (areas.Count == 0)
            {
                areas.Add("Excellent performance across all modules!");
            }
            
            return areas;
        }
        
        public void ShowFinalReport()
        {
            var metrics = GetFinalMetrics();
            
            if (performanceReportUI != null)
            {
                performanceReportUI.SetActive(true);
                DisplayPerformanceReport(metrics);
            }
        }
        
        private void DisplayPerformanceReport(PerformanceMetrics metrics)
        {
            if (scoreText != null)
                scoreText.text = $"Final Score: {metrics.finalScore:F1}%";
                
            if (timeText != null)
                timeText.text = $"Total Time: {metrics.totalTime:F1}s";
                
            if (errorsText != null)
                errorsText.text = $"Total Errors: {metrics.totalErrors}";
            
            // Display detailed module breakdown
            if (reportContentParent != null && reportEntryPrefab != null)
            {
                ClearReportContent();
                
                foreach (var performance in modulePerformances.Values)
                {
                    if (performance.isCompleted)
                    {
                        CreateReportEntry(performance);
                    }
                }
            }
        }
        
        private void ClearReportContent()
        {
            foreach (Transform child in reportContentParent)
            {
                Destroy(child.gameObject);
            }
        }
        
        private void CreateReportEntry(ModulePerformance performance)
        {
            var entry = Instantiate(reportEntryPrefab, reportContentParent);
            var entryText = entry.GetComponentInChildren<Text>();
            
            if (entryText != null)
            {
                entryText.text = $"{performance.module}: {performance.moduleScore:F1}% " +
                               $"(Time: {performance.completionTime:F1}s, Errors: {performance.errors})";
            }
        }
        
        public void HidePerformanceReport()
        {
            if (performanceReportUI != null)
                performanceReportUI.SetActive(false);
        }
        
        public void ExportPerformanceData()
        {
            var metrics = GetFinalMetrics();
            string jsonData = JsonUtility.ToJson(metrics, true);
            
            // Save to file or send to server
            Debug.Log("Performance data exported: " + jsonData);
        }
        
        public void ResetPerformanceTracking()
        {
            InitializePerformanceTracking();
        }
    }
}