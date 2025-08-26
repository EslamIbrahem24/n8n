using UnityEngine;
using System.Collections;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// Tourniquet tool for IV insertion preparation
    /// </summary>
    public class IVTourniquet : InteractableObject
    {
        [Header("Tourniquet Configuration")]
        [SerializeField] private Transform armAttachmentPoint;
        [SerializeField] private float idealDistance = 0.1f; // 10cm above insertion site
        [SerializeField] private float distanceTolerance = 0.03f; // 3cm tolerance
        [SerializeField] private float applicationForce = 0.5f;
        
        [Header("Visual Feedback")]
        [SerializeField] private Material looseMaterial;
        [SerializeField] private Material tightMaterial;
        [SerializeField] private Material correctMaterial;
        [SerializeField] private LineRenderer tensionIndicator;
        
        [Header("Audio")]
        [SerializeField] private AudioClip applicationSound;
        [SerializeField] private AudioClip tighteningSound;
        [SerializeField] private AudioClip successSound;
        
        // State tracking
        private bool isApplied = false;
        private bool isProperlyPositioned = false;
        private bool isCorrectTightness = false;
        private float currentTension = 0f;
        private float applicationTime = 0f;
        
        // Components
        private Modules.IVInsertionModule ivModule;
        private Transform insertionSite;
        private Collider armCollider;
        
        // Application physics
        private Vector3 attachmentPoint;
        private bool isWrappedAroundArm = false;
        
        public void Initialize(Modules.IVInsertionModule module)
        {
            ivModule = module;
            
            if (ivModule != null)
            {
                insertionSite = ivModule.GetInsertionSite();
            }
            
            SetupTourniquet();
        }
        
        private void SetupTourniquet()
        {
            // Setup tension indicator
            if (tensionIndicator != null)
            {
                tensionIndicator.enabled = false;
                tensionIndicator.startWidth = 0.002f;
                tensionIndicator.endWidth = 0.002f;
            }
            
            // Find arm collider
            armCollider = FindObjectOfType<VeinSystem>()?.GetComponent<Collider>();
        }
        
        protected override void Update()
        {
            base.Update();
            
            if (isGrabbed && !isApplied)
            {
                CheckForArmProximity();
                UpdateTensionFeedback();
            }
            else if (isApplied)
            {
                MonitorTourniquetStatus();
            }
        }
        
        private void CheckForArmProximity()
        {
            if (armCollider == null || insertionSite == null) return;
            
            // Check if tourniquet is near the arm
            float distanceToArm = Vector3.Distance(transform.position, armCollider.bounds.center);
            float distanceToInsertionSite = Vector3.Distance(transform.position, insertionSite.position);
            
            // Check if positioned correctly above insertion site
            bool correctPosition = distanceToInsertionSite >= (idealDistance - distanceTolerance) && 
                                  distanceToInsertionSite <= (idealDistance + distanceTolerance) &&
                                  transform.position.y > insertionSite.position.y;
            
            isProperlyPositioned = correctPosition;
            
            // Visual feedback for positioning
            if (correctPosition)
            {
                UpdateTourniquetMaterial(correctMaterial);
                
                // Show application prompt
                var trainingManager = FindObjectOfType<TrainingManager>();
                if (trainingManager != null && !isApplied)
                {
                    trainingManager.ProvideFeedback("Good position! Apply pressure to secure the tourniquet.", FeedbackType.Info);
                }
            }
            else if (distanceToArm < 0.05f)
            {
                UpdateTourniquetMaterial(looseMaterial);
                
                var trainingManager = FindObjectOfType<TrainingManager>();
                if (trainingManager != null)
                {
                    if (distanceToInsertionSite < idealDistance - distanceTolerance)
                    {
                        trainingManager.ProvideFeedback("Tourniquet too close to insertion site. Move it higher.", FeedbackType.Warning);
                    }
                    else if (distanceToInsertionSite > idealDistance + distanceTolerance)
                    {
                        trainingManager.ProvideFeedback("Tourniquet too far from insertion site. Move it closer.", FeedbackType.Warning);
                    }
                }
            }
            
            // Check for application gesture
            if (correctPosition && IsApplicationGesture())
            {
                AttemptApplication();
            }
        }
        
        private bool IsApplicationGesture()
        {
            // Check if both hands are near the tourniquet (wrapping motion)
            var handManager = FindObjectOfType<HandTrackingManager>();
            if (handManager == null) return false;
            
            bool leftHandNear = handManager.IsHandTracked(HandTrackingManager.HandSide.Left) &&
                               Vector3.Distance(handManager.GetHandPalmPosition(HandTrackingManager.HandSide.Left), transform.position) < 0.05f;
            
            bool rightHandNear = handManager.IsHandTracked(HandTrackingManager.HandSide.Right) &&
                                Vector3.Distance(handManager.GetHandPalmPosition(HandTrackingManager.HandSide.Right), transform.position) < 0.05f;
            
            return leftHandNear && rightHandNear;
        }
        
        private void AttemptApplication()
        {
            if (isApplied) return;
            
            StartCoroutine(ApplicationCoroutine());
        }
        
        private IEnumerator ApplicationCoroutine()
        {
            var trainingManager = FindObjectOfType<TrainingManager>();
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Applying tourniquet... Adjust tension.", FeedbackType.Info);
            }
            
            // Audio feedback
            PlayAudioClip(applicationSound);
            
            // Application phase
            float applicationDuration = 2f;
            float elapsed = 0f;
            
            while (elapsed < applicationDuration)
            {
                // Simulate user applying pressure
                currentTension = Mathf.Lerp(0f, 1f, elapsed / applicationDuration);
                
                // Update visual feedback
                UpdateTensionVisuals();
                
                // Haptic feedback for pressure application
                if (hapticManager != null)
                {
                    hapticManager.TriggerHaptic(HandTrackingManager.HandSide.Left, currentTension * 0.3f, 0.1f);
                    hapticManager.TriggerHaptic(HandTrackingManager.HandSide.Right, currentTension * 0.3f, 0.1f);
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Check if application was successful
            bool applicationSuccessful = isProperlyPositioned && currentTension >= applicationForce;
            
            if (applicationSuccessful)
            {
                CompleteApplication();
            }
            else
            {
                FailApplication();
            }
        }
        
        private void CompleteApplication()
        {
            isApplied = true;
            isCorrectTightness = true;
            attachmentPoint = transform.position;
            
            // Visual feedback
            UpdateTourniquetMaterial(correctMaterial);
            
            // Audio feedback
            PlayAudioClip(successSound);
            
            // Haptic feedback
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null)
            {
                hapticManager.SimulateTourniquetPressure(HandTrackingManager.HandSide.Left);
                hapticManager.SimulateTourniquetPressure(HandTrackingManager.HandSide.Right);
            }
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Tourniquet applied successfully! Veins should now be more visible.", FeedbackType.Success);
            }
            
            // Notify IV module and vein system
            if (ivModule != null)
            {
                ivModule.OnTourniquetApplied(true);
            }
            
            var veinSystem = FindObjectOfType<VeinSystem>();
            if (veinSystem != null)
            {
                veinSystem.SetVisibility(true);
            }
            
            // Lock tourniquet in place
            if (objectRigidbody != null)
            {
                objectRigidbody.isKinematic = true;
            }
            
            canBeGrabbed = false; // Prevent moving once applied
        }
        
        private void FailApplication()
        {
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                if (!isProperlyPositioned)
                {
                    trainingManager.ProvideFeedback("Tourniquet not positioned correctly. Try again.", FeedbackType.Error);
                }
                else
                {
                    trainingManager.ProvideFeedback("Tourniquet not tight enough. Apply more pressure.", FeedbackType.Error);
                }
            }
            
            // Reset for retry
            currentTension = 0f;
            UpdateTourniquetMaterial(looseMaterial);
        }
        
        private void UpdateTensionFeedback()
        {
            if (tensionIndicator != null && isGrabbed)
            {
                tensionIndicator.enabled = true;
                
                // Show tension line
                Vector3 startPos = transform.position;
                Vector3 endPos = startPos + Vector3.up * (currentTension * 0.05f);
                
                tensionIndicator.SetPosition(0, startPos);
                tensionIndicator.SetPosition(1, endPos);
                
                // Color based on tension
                Color tensionColor = Color.Lerp(Color.red, Color.green, currentTension);
                tensionIndicator.material.color = tensionColor;
            }
        }
        
        private void UpdateTensionVisuals()
        {
            // Update material based on tension
            if (currentTension < 0.3f)
            {
                UpdateTourniquetMaterial(looseMaterial);
            }
            else if (currentTension < 0.7f)
            {
                UpdateTourniquetMaterial(tightMaterial);
            }
            else
            {
                UpdateTourniquetMaterial(correctMaterial);
            }
            
            UpdateTensionFeedback();
        }
        
        private void MonitorTourniquetStatus()
        {
            applicationTime += Time.deltaTime;
            
            // Check for over-application (safety)
            if (applicationTime > 180f) // 3 minutes
            {
                var trainingManager = FindObjectOfType<TrainingManager>();
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("Tourniquet has been applied for 3 minutes. Consider removal soon.", FeedbackType.Warning);
                }
            }
        }
        
        private void UpdateTourniquetMaterial(Material material)
        {
            if (objectRenderer != null && material != null)
            {
                objectRenderer.material = material;
            }
        }
        
        public void RemoveTourniquet()
        {
            if (!isApplied) return;
            
            StartCoroutine(RemovalCoroutine());
        }
        
        private IEnumerator RemovalCoroutine()
        {
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Removing tourniquet...", FeedbackType.Info);
            }
            
            // Animate removal
            float removalDuration = 1f;
            float elapsed = 0f;
            
            while (elapsed < removalDuration)
            {
                currentTension = Mathf.Lerp(1f, 0f, elapsed / removalDuration);
                UpdateTensionVisuals();
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Complete removal
            isApplied = false;
            isCorrectTightness = false;
            canBeGrabbed = true;
            
            if (objectRigidbody != null)
            {
                objectRigidbody.isKinematic = false;
            }
            
            // Hide veins again
            var veinSystem = FindObjectOfType<VeinSystem>();
            if (veinSystem != null)
            {
                veinSystem.SetVisibility(false);
            }
            
            if (tensionIndicator != null)
            {
                tensionIndicator.enabled = false;
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Tourniquet removed.", FeedbackType.Info);
            }
        }
        
        public bool IsProperlyApplied()
        {
            return isApplied && isProperlyPositioned && isCorrectTightness;
        }
        
        public bool IsApplied()
        {
            return isApplied;
        }
        
        public float GetApplicationTime()
        {
            return applicationTime;
        }
        
        public float GetCurrentTension()
        {
            return currentTension;
        }
        
        public Vector3 GetAttachmentPoint()
        {
            return attachmentPoint;
        }
    }
}