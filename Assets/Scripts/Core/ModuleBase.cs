using UnityEngine;
using UnityEngine.Events;
using System.Collections;

namespace EslamIdea.Core
{
    public abstract class ModuleBase : MonoBehaviour
    {
        [Header("Module Configuration")]
        public string moduleName;
        public string moduleDescription;
        public float moduleDuration = 300f; // 5 minutes default
        
        [Header("Module State")]
        public bool isActive = false;
        public bool isCompleted = false;
        public float currentTime = 0f;
        
        [Header("Events")]
        public UnityEvent onModuleStart;
        public UnityEvent onModuleComplete;
        public UnityEvent onModuleFail;
        public UnityEvent onModuleExit;
        
        [Header("Performance Tracking")]
        public float startTime;
        public int errorCount = 0;
        public float completionScore = 0f;
        
        protected Coroutine moduleCoroutine;
        
        public virtual void OnModuleEnter()
        {
            isActive = true;
            isCompleted = false;
            currentTime = 0f;
            startTime = Time.time;
            errorCount = 0;
            completionScore = 0f;
            
            OnModuleStart();
            onModuleStart?.Invoke();
            
            moduleCoroutine = StartCoroutine(ModuleUpdate());
            
            Debug.Log($"Module {moduleName} started");
        }
        
        public virtual void OnModuleExit()
        {
            if (moduleCoroutine != null)
            {
                StopCoroutine(moduleCoroutine);
                moduleCoroutine = null;
            }
            
            isActive = false;
            OnModuleEnd();
            onModuleExit?.Invoke();
            
            Debug.Log($"Module {moduleName} exited");
        }
        
        public virtual void RestartModule()
        {
            OnModuleExit();
            OnModuleEnter();
        }
        
        protected virtual void OnModuleStart()
        {
            // Override in derived classes
        }
        
        protected virtual void OnModuleEnd()
        {
            // Override in derived classes
        }
        
        protected virtual IEnumerator ModuleUpdate()
        {
            while (isActive && currentTime < moduleDuration)
            {
                currentTime += Time.deltaTime;
                OnModuleUpdate();
                yield return null;
            }
            
            if (isActive)
            {
                OnModuleTimeout();
            }
        }
        
        protected virtual void OnModuleUpdate()
        {
            // Override in derived classes for per-frame updates
        }
        
        protected virtual void OnModuleTimeout()
        {
            Debug.Log($"Module {moduleName} timed out");
            FailModule("Time limit exceeded");
        }
        
        protected virtual void CompleteModule()
        {
            if (isCompleted) return;
            
            isCompleted = true;
            isActive = false;
            
            CalculateFinalScore();
            onModuleComplete?.Invoke();
            
            Debug.Log($"Module {moduleName} completed with score: {completionScore:F1}%");
        }
        
        protected virtual void FailModule(string reason)
        {
            if (isCompleted) return;
            
            isCompleted = false;
            isActive = false;
            
            CalculateFinalScore();
            onModuleFail?.Invoke();
            
            Debug.Log($"Module {moduleName} failed: {reason}. Score: {completionScore:F1}%");
        }
        
        protected virtual void CalculateFinalScore()
        {
            float timeScore = Mathf.Clamp01(1f - (currentTime / moduleDuration));
            float errorPenalty = Mathf.Clamp01(1f - (errorCount * 0.1f));
            
            completionScore = (timeScore + errorPenalty) * 50f; // Scale to 0-100
        }
        
        protected void AddError(string errorDescription)
        {
            errorCount++;
            Debug.LogWarning($"Error in {moduleName}: {errorDescription}");
        }
        
        protected void LogProgress(string progressDescription)
        {
            Debug.Log($"Progress in {moduleName}: {progressDescription}");
        }
    }
}