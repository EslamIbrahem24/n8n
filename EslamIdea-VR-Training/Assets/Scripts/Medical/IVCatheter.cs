using UnityEngine;
using System.Collections;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// IV Catheter tool for realistic insertion simulation
    /// </summary>
    public class IVCatheter : InteractableObject
    {
        [Header("Catheter Configuration")]
        [SerializeField] private Transform needleTip;
        [SerializeField] private Transform catheterTip;
        [SerializeField] private GameObject bloodReturnIndicator;
        [SerializeField] private LineRenderer trajectoryLine;
        
        [Header("Insertion Settings")]
        [SerializeField] private float insertionDepth = 0.02f; // 2cm
        [SerializeField] private float idealAngle = 20f; // degrees
        [SerializeField] private float angleTolerance = 10f; // +/- degrees
        [SerializeField] private LayerMask veinLayer = 1;
        
        [Header("Visual Feedback")]
        [SerializeField] private Material normalMaterial;
        [SerializeField] private Material insertionMaterial;
        [SerializeField] private Material successMaterial;
        [SerializeField] private Material errorMaterial;
        
        [Header("Audio")]
        [SerializeField] private AudioClip insertionSound;
        [SerializeField] private AudioClip bloodReturnSound;
        [SerializeField] private AudioClip errorSound;
        
        // State tracking
        private bool isInserting = false;
        private bool isInserted = false;
        private bool hasBloodReturn = false;
        private bool needleWithdrawn = false;
        private float insertionAngle;
        private Vector3 insertionPoint;
        private Vector3 insertionDirection;
        
        // Components
        private Modules.IVInsertionModule ivModule;
        private VeinSystem veinSystem;
        private Collider veinCollider;
        private Rigidbody catheterRigidbody;
        
        // Insertion physics
        private bool penetratingVein = false;
        private float penetrationDepth = 0f;
        private Vector3 entryPoint;
        
        public void Initialize(Modules.IVInsertionModule module, VeinSystem veins)
        {
            ivModule = module;
            veinSystem = veins;
            
            if (catheterRigidbody == null)
                catheterRigidbody = GetComponent<Rigidbody>();
            
            SetupCatheter();
        }
        
        private void SetupCatheter()
        {
            // Ensure blood return indicator is hidden initially
            if (bloodReturnIndicator != null)
                bloodReturnIndicator.SetActive(false);
            
            // Setup trajectory line
            if (trajectoryLine != null)
            {
                trajectoryLine.enabled = false;
                trajectoryLine.startWidth = 0.001f;
                trajectoryLine.endWidth = 0.001f;
                trajectoryLine.material.color = Color.yellow;
            }
        }
        
        protected override void Update()
        {
            base.Update();
            
            if (isGrabbed)
            {
                UpdateInsertionFeedback();
                CheckForInsertion();
            }
        }
        
        private void UpdateInsertionFeedback()
        {
            if (needleTip == null || ivModule == null) return;
            
            // Calculate insertion angle and trajectory
            Vector3 catheterDirection = needleTip.position - catheterTip.position;
            insertionAngle = Vector3.Angle(catheterDirection, Vector3.down);
            
            // Show trajectory line when near insertion site
            Transform insertionSite = ivModule.GetInsertionSite();
            if (insertionSite != null)
            {
                float distanceToSite = Vector3.Distance(needleTip.position, insertionSite.position);
                
                if (distanceToSite < 0.05f && trajectoryLine != null)
                {
                    trajectoryLine.enabled = true;
                    trajectoryLine.SetPosition(0, needleTip.position);
                    trajectoryLine.SetPosition(1, needleTip.position + catheterDirection.normalized * 0.03f);
                    
                    // Color code the trajectory based on angle
                    if (IsAngleCorrect())
                    {
                        trajectoryLine.material.color = Color.green;
                    }
                    else
                    {
                        trajectoryLine.material.color = Color.red;
                    }
                }
                else if (trajectoryLine != null)
                {
                    trajectoryLine.enabled = false;
                }
                
                // Provide haptic feedback based on proximity and angle
                if (distanceToSite < 0.02f)
                {
                    var hapticManager = FindObjectOfType<HapticFeedbackManager>();
                    if (hapticManager != null)
                    {
                        float intensity = IsAngleCorrect() ? 0.2f : 0.5f;
                        hapticManager.TriggerHaptic(GetGrabbingHand().Value, intensity, 0.1f);
                    }
                }
            }
        }
        
        private void CheckForInsertion()
        {
            if (isInserting || isInserted) return;
            
            // Check if user is attempting insertion
            if (IsAtInsertionSite() && IsMovingTowardSkin())
            {
                AttemptInsertion();
            }
        }
        
        private bool IsAtInsertionSite()
        {
            Transform insertionSite = ivModule.GetInsertionSite();
            if (insertionSite == null || needleTip == null) return false;
            
            float distance = Vector3.Distance(needleTip.position, insertionSite.position);
            return distance < 0.015f; // 1.5cm tolerance
        }
        
        private bool IsMovingTowardSkin()
        {
            // Check velocity direction toward skin
            Vector3 velocity = catheterRigidbody != null ? catheterRigidbody.velocity : Vector3.zero;
            Vector3 skinDirection = Vector3.down; // Assume skin is downward from needle
            
            return Vector3.Dot(velocity.normalized, skinDirection) > 0.5f && velocity.magnitude > 0.1f;
        }
        
        private bool IsAngleCorrect()
        {
            return Mathf.Abs(insertionAngle - idealAngle) <= angleTolerance;
        }
        
        private void AttemptInsertion()
        {
            isInserting = true;
            insertionPoint = needleTip.position;
            insertionDirection = (needleTip.position - catheterTip.position).normalized;
            
            StartCoroutine(InsertionCoroutine());
        }
        
        private IEnumerator InsertionCoroutine()
        {
            bool insertionSuccessful = false;
            
            // Visual feedback
            UpdateCatheterMaterial(insertionMaterial);
            
            // Audio feedback
            PlayAudioClip(insertionSound);
            
            // Check insertion criteria
            bool angleCorrect = IsAngleCorrect();
            bool hitVein = CheckVeinHit();
            
            if (angleCorrect && hitVein)
            {
                // Successful insertion
                insertionSuccessful = true;
                yield return StartCoroutine(SimulateSuccessfulInsertion());
            }
            else
            {
                // Failed insertion
                yield return StartCoroutine(SimulateFailedInsertion());
            }
            
            // Notify module
            if (ivModule != null)
            {
                ivModule.OnIVInserted(insertionSuccessful, insertionPoint, insertionAngle);
            }
            
            isInserting = false;
            isInserted = insertionSuccessful;
        }
        
        private bool CheckVeinHit()
        {
            if (veinSystem == null) return false;
            
            // Raycast to check if we hit a vein
            if (Physics.Raycast(needleTip.position, insertionDirection, out RaycastHit hit, insertionDepth, veinLayer))
            {
                Vein hitVein = hit.collider.GetComponent<Vein>();
                if (hitVein != null)
                {
                    veinCollider = hit.collider;
                    entryPoint = hit.point;
                    return true;
                }
            }
            
            return false;
        }
        
        private IEnumerator SimulateSuccessfulInsertion()
        {
            penetratingVein = true;
            
            // Animate needle penetration
            float penetrationTime = 0.5f;
            float elapsed = 0f;
            
            Vector3 startPosition = needleTip.position;
            Vector3 endPosition = entryPoint + insertionDirection * insertionDepth;
            
            while (elapsed < penetrationTime)
            {
                float t = elapsed / penetrationTime;
                penetrationDepth = Mathf.Lerp(0f, insertionDepth, t);
                
                // Update needle position
                needleTip.position = Vector3.Lerp(startPosition, endPosition, t);
                
                // Provide haptic feedback during penetration
                var hapticManager = FindObjectOfType<HapticFeedbackManager>();
                if (hapticManager != null && GetGrabbingHand().HasValue)
                {
                    float resistance = Mathf.Lerp(0.3f, 0.7f, t);
                    hapticManager.SimulateNeedleResistance(GetGrabbingHand().Value, resistance);
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Blood return simulation
            yield return new WaitForSeconds(0.5f);
            ShowBloodReturn();
            
            UpdateCatheterMaterial(successMaterial);
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Good! Blood return visible. Now advance the catheter.", FeedbackType.Success);
            }
        }
        
        private IEnumerator SimulateFailedInsertion()
        {
            // Show visual feedback for failed insertion
            UpdateCatheterMaterial(errorMaterial);
            
            // Audio feedback
            PlayAudioClip(errorSound);
            
            // Haptic feedback
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null && GetGrabbingHand().HasValue)
            {
                hapticManager.TriggerErrorFeedback();
            }
            
            yield return new WaitForSeconds(1f);
            
            // Provide specific feedback
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                if (!IsAngleCorrect())
                {
                    trainingManager.ProvideFeedback($"Insertion angle incorrect. Try {idealAngle}° ± {angleTolerance}°", FeedbackType.Error);
                }
                else
                {
                    trainingManager.ProvideFeedback("Missed the vein. Try repositioning.", FeedbackType.Error);
                }
            }
            
            // Reset for retry
            ResetCatheter();
        }
        
        private void ShowBloodReturn()
        {
            if (bloodReturnIndicator != null)
            {
                bloodReturnIndicator.SetActive(true);
                PlayAudioClip(bloodReturnSound);
            }
            
            hasBloodReturn = true;
            
            // Haptic feedback for blood return
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null && GetGrabbingHand().HasValue)
            {
                hapticManager.SimulateBloodReturn(GetGrabbingHand().Value);
            }
        }
        
        public void WithdrawNeedle()
        {
            if (!isInserted || needleWithdrawn) return;
            
            needleWithdrawn = true;
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Needle withdrawn. Catheter remains in place.", FeedbackType.Success);
            }
            
            // Hide needle visually
            if (needleTip != null)
            {
                needleTip.gameObject.SetActive(false);
            }
        }
        
        private void UpdateCatheterMaterial(Material material)
        {
            if (objectRenderer != null && material != null)
            {
                objectRenderer.material = material;
            }
        }
        
        private void ResetCatheter()
        {
            UpdateCatheterMaterial(normalMaterial);
            
            if (bloodReturnIndicator != null)
                bloodReturnIndicator.SetActive(false);
            
            if (trajectoryLine != null)
                trajectoryLine.enabled = false;
            
            penetratingVein = false;
            penetrationDepth = 0f;
            hasBloodReturn = false;
        }
        
        public bool IsSuccessfullyInserted()
        {
            return isInserted && hasBloodReturn;
        }
        
        public bool HasBloodReturn()
        {
            return hasBloodReturn;
        }
        
        public bool IsNeedleWithdrawn()
        {
            return needleWithdrawn;
        }
        
        public float GetInsertionAngle()
        {
            return insertionAngle;
        }
        
        public Vector3 GetInsertionPoint()
        {
            return insertionPoint;
        }
        
        public void OnAdvanceCatheter()
        {
            if (!hasBloodReturn) return;
            
            StartCoroutine(AdvanceCatheterCoroutine());
        }
        
        private IEnumerator AdvanceCatheterCoroutine()
        {
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Advancing catheter into vein...", FeedbackType.Info);
            }
            
            // Animate catheter advancement
            float advanceTime = 1f;
            float elapsed = 0f;
            
            while (elapsed < advanceTime)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Catheter advanced successfully!", FeedbackType.Success);
            }
        }
    }
}