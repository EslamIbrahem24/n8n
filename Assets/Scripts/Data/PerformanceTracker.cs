using UnityEngine;
using System.Collections.Generic;
using System;
using System.IO;

namespace EslamIdea.Data
{
    public class PerformanceTracker : MonoBehaviour
    {
        [Header("Performance Tracking")]
        public bool enableTracking = true;
        public bool saveToFile = true;
        public string saveDirectory = "PerformanceData";
        
        [Header("Metrics")]
        public float sessionStartTime;
        public int totalStepsCompleted;
        public int totalErrors;
        public float totalProcedureTime;
        public List<PerformanceMetric> metrics = new List<PerformanceMetric>();
        
        [Header("Events")]
        public System.Action<PerformanceMetric> OnMetricRecorded;
        public System.Action<PerformanceReport> OnReportGenerated;
        
        private string currentSessionId;
        private bool isSessionActive = false;
        
        [System.Serializable]
        public class PerformanceMetric
        {
            public string metricName;
            public string value;
            public float timestamp;
            public string module;
            public MetricType type;
            
            public enum MetricType
            {
                StepCompletion,
                Error,
                TimeMeasurement,
                UserAction,
                SystemEvent
            }
        }
        
        [System.Serializable]
        public class PerformanceReport
        {
            public string sessionId;
            public string timestamp;
            public float totalSessionTime;
            public int totalStepsCompleted;
            public int totalErrors;
            public float completionRate;
            public List<PerformanceMetric> allMetrics;
            public Dictionary<string, object> summary;
            
            public PerformanceReport()
            {
                allMetrics = new List<PerformanceMetric>();
                summary = new Dictionary<string, object>();
            }
        }
        
        private void Start()
        {
            if (enableTracking)
            {
                InitializeTracking();
            }
        }
        
        private void InitializeTracking()
        {
            // Create save directory if it doesn't exist
            if (saveToFile)
            {
                string fullPath = Path.Combine(Application.persistentDataPath, saveDirectory);
                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                }
            }
            
            Debug.Log("Performance tracking initialized");
        }
        
        public void StartSession()
        {
            if (isSessionActive) return;
            
            currentSessionId = GenerateSessionId();
            sessionStartTime = Time.time;
            isSessionActive = true;
            
            // Clear previous metrics
            metrics.Clear();
            totalStepsCompleted = 0;
            totalErrors = 0;
            totalProcedureTime = 0;
            
            RecordMetric("Session Started", "Session ID: " + currentSessionId, "System", PerformanceMetric.MetricType.SystemEvent);
            
            Debug.Log($"Performance tracking session started: {currentSessionId}");
        }
        
        public void EndSession()
        {
            if (!isSessionActive) return;
            
            float sessionDuration = Time.time - sessionStartTime;
            isSessionActive = false;
            
            RecordMetric("Session Ended", $"Duration: {sessionDuration:F2}s", "System", PerformanceMetric.MetricType.SystemEvent);
            
            // Generate and save final report
            PerformanceReport finalReport = GenerateFinalReport();
            OnReportGenerated?.Invoke(finalReport);
            
            if (saveToFile)
            {
                SaveReportToFile(finalReport);
            }
            
            Debug.Log($"Performance tracking session ended: {currentSessionId}");
        }
        
        public void RecordStepCompletion(string stepName, float completionTime, bool wasSuccessful)
        {
            if (!enableTracking || !isSessionActive) return;
            
            totalStepsCompleted++;
            
            string value = $"Step: {stepName}, Time: {completionTime:F2}s, Success: {wasSuccessful}";
            RecordMetric("Step Completed", value, "Procedure", PerformanceMetric.MetricType.StepCompletion);
            
            if (wasSuccessful)
            {
                RecordMetric("Success Rate", $"{totalStepsCompleted}/{totalStepsCompleted + totalErrors}", "Procedure", PerformanceMetric.MetricType.StepCompletion);
            }
        }
        
        public void RecordError(string errorDescription, string module, string stepName = "")
        {
            if (!enableTracking || !isSessionActive) return;
            
            totalErrors++;
            
            string value = $"Error: {errorDescription}";
            if (!string.IsNullOrEmpty(stepName))
            {
                value += $", Step: {stepName}";
            }
            
            RecordMetric("Error Occurred", value, module, PerformanceMetric.MetricType.Error);
            
            // Update error rate
            float errorRate = (float)totalErrors / (totalStepsCompleted + totalErrors);
            RecordMetric("Error Rate", $"{errorRate:P1}", "System", PerformanceMetric.MetricType.Error);
        }
        
        public void RecordTimeMeasurement(string measurementName, float timeValue, string module)
        {
            if (!enableTracking || !isSessionActive) return;
            
            RecordMetric(measurementName, $"{timeValue:F2}s", module, PerformanceMetric.MetricType.TimeMeasurement);
        }
        
        public void RecordUserAction(string actionName, string actionDetails, string module)
        {
            if (!enableTracking || !isSessionActive) return;
            
            RecordMetric(actionName, actionDetails, module, PerformanceMetric.MetricType.UserAction);
        }
        
        private void RecordMetric(string name, string value, string module, PerformanceMetric.MetricType type)
        {
            if (!enableTracking || !isSessionActive) return;
            
            PerformanceMetric metric = new PerformanceMetric
            {
                metricName = name,
                value = value,
                timestamp = Time.time - sessionStartTime,
                module = module,
                type = type
            };
            
            metrics.Add(metric);
            OnMetricRecorded?.Invoke(metric);
            
            Debug.Log($"Performance metric recorded: {name} = {value}");
        }
        
        private PerformanceReport GenerateFinalReport()
        {
            PerformanceReport report = new PerformanceReport
            {
                sessionId = currentSessionId,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                totalSessionTime = Time.time - sessionStartTime,
                totalStepsCompleted = totalStepsCompleted,
                totalErrors = totalErrors,
                allMetrics = new List<PerformanceMetric>(metrics)
            };
            
            // Calculate completion rate
            if (totalStepsCompleted + totalErrors > 0)
            {
                report.completionRate = (float)totalStepsCompleted / (totalStepsCompleted + totalErrors);
            }
            
            // Generate summary statistics
            GenerateSummaryStatistics(report);
            
            return report;
        }
        
        private void GenerateSummaryStatistics(PerformanceReport report)
        {
            // Calculate average step completion time
            float totalStepTime = 0;
            int stepCount = 0;
            
            foreach (var metric in metrics)
            {
                if (metric.type == PerformanceMetric.MetricType.StepCompletion)
                {
                    stepCount++;
                    // Extract time from value string (assuming format "Step: X, Time: Ys, Success: Z")
                    if (metric.value.Contains("Time:"))
                    {
                        string timePart = metric.value.Split(new string[] { "Time:" }, StringSplitOptions.None)[1];
                        string timeValue = timePart.Split('s')[0].Trim();
                        if (float.TryParse(timeValue, out float time))
                        {
                            totalStepTime += time;
                        }
                    }
                }
            }
            
            if (stepCount > 0)
            {
                float averageStepTime = totalStepTime / stepCount;
                report.summary["AverageStepTime"] = averageStepTime;
            }
            
            // Add other summary statistics
            report.summary["TotalMetrics"] = metrics.Count;
            report.summary["SessionDuration"] = report.totalSessionTime;
            report.summary["SuccessRate"] = report.completionRate;
        }
        
        private void SaveReportToFile(PerformanceReport report)
        {
            try
            {
                string fileName = $"PerformanceReport_{currentSessionId}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                string fullPath = Path.Combine(Application.persistentDataPath, saveDirectory, fileName);
                
                string jsonData = JsonUtility.ToJson(report, true);
                File.WriteAllText(fullPath, jsonData);
                
                Debug.Log($"Performance report saved to: {fullPath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to save performance report: {e.Message}");
            }
        }
        
        private string GenerateSessionId()
        {
            return $"Session_{DateTime.Now:yyyyMMdd_HHmmss}_{UnityEngine.Random.Range(1000, 9999)}";
        }
        
        public PerformanceReport GetCurrentSessionReport()
        {
            if (!isSessionActive)
            {
                return null;
            }
            
            return GenerateFinalReport();
        }
        
        public List<PerformanceMetric> GetMetricsByType(PerformanceMetric.MetricType type)
        {
            return metrics.FindAll(m => m.type == type);
        }
        
        public List<PerformanceMetric> GetMetricsByModule(string module)
        {
            return metrics.FindAll(m => m.module == module);
        }
        
        public float GetCurrentSessionDuration()
        {
            if (!isSessionActive) return 0f;
            return Time.time - sessionStartTime;
        }
        
        public bool IsSessionActive()
        {
            return isSessionActive;
        }
        
        public string GetCurrentSessionId()
        {
            return currentSessionId;
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && isSessionActive)
            {
                RecordMetric("Application Paused", "Session paused", "System", PerformanceMetric.MetricType.SystemEvent);
            }
        }
        
        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && isSessionActive)
            {
                RecordMetric("Application Focused", "Session resumed", "System", PerformanceMetric.MetricType.SystemEvent);
            }
        }
        
        private void OnDestroy()
        {
            if (isSessionActive)
            {
                EndSession();
            }
        }
    }
}