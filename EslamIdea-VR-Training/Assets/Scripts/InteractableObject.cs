using UnityEngine;
using UnityEngine.Events;

namespace EslamIdea.VRTraining
{
    /// <summary>
    /// Base class for all interactable objects in the VR training environment
    /// </summary>
    public class InteractableObject : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] protected bool canBeGrabbed = true;
        [SerializeField] protected bool requiresBothHands = false;
        [SerializeField] protected float grabDistance = 0.1f;
        [SerializeField] protected bool highlightOnHover = true;
        
        [Header("Visual Feedback")]
        [SerializeField] protected Renderer objectRenderer;
        [SerializeField] protected Material normalMaterial;
        [SerializeField] protected Material highlightMaterial;
        [SerializeField] protected Material grabbedMaterial;
        [SerializeField] protected GameObject selectionIndicator;
        
        [Header("Audio Feedback")]
        [SerializeField] protected AudioSource audioSource;
        [SerializeField] protected AudioClip hoverSound;
        [SerializeField] protected AudioClip grabSound;
        [SerializeField] protected AudioClip releaseSound;
        
        [Header("Physics")]
        [SerializeField] protected Rigidbody objectRigidbody;
        [SerializeField] protected bool usePhysicsWhenReleased = true;
        [SerializeField] protected bool snapToHand = false;
        [SerializeField] protected Transform snapPoint;
        
        // Events
        [Header("Unity Events")]
        public UnityEvent OnObjectGrabbed;
        public UnityEvent OnObjectReleased;
        public UnityEvent OnObjectHovered;
        public UnityEvent OnObjectUnhovered;
        
        // State tracking
        protected bool isGrabbed = false;
        protected bool isHovered = false;
        protected HandTrackingManager.HandSide? grabbingHand = null;
        protected Vector3 originalPosition;
        protected Quaternion originalRotation;
        protected Transform originalParent;
        protected Vector3 grabOffset;
        protected Quaternion grabRotationOffset;
        
        // Components
        protected TrainingManager trainingManager;
        protected HapticFeedbackManager hapticManager;
        
        protected virtual void Awake()
        {
            InitializeComponents();
            StoreOriginalTransform();
        }
        
        protected virtual void Start()
        {
            trainingManager = FindObjectOfType<TrainingManager>();
            hapticManager = FindObjectOfType<HapticFeedbackManager>();
        }
        
        protected virtual void InitializeComponents()
        {
            if (objectRenderer == null)
                objectRenderer = GetComponent<Renderer>();
            
            if (objectRigidbody == null)
                objectRigidbody = GetComponent<Rigidbody>();
            
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
            
            if (snapPoint == null)
                snapPoint = transform;
        }
        
        protected virtual void StoreOriginalTransform()
        {
            originalPosition = transform.position;
            originalRotation = transform.rotation;
            originalParent = transform.parent;
        }
        
        public virtual bool CanBeGrabbed()
        {
            return canBeGrabbed && !isGrabbed;
        }
        
        public virtual void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            if (!CanBeGrabbed()) return;
            
            isGrabbed = true;
            grabbingHand = handSide;
            
            // Calculate grab offset
            Vector3 handPosition = GetHandPosition(handSide);
            Quaternion handRotation = GetHandRotation(handSide);
            
            if (snapToHand)
            {
                grabOffset = Vector3.zero;
                grabRotationOffset = Quaternion.identity;
            }
            else
            {
                grabOffset = transform.position - handPosition;
                grabRotationOffset = Quaternion.Inverse(handRotation) * transform.rotation;
            }
            
            // Physics handling
            if (objectRigidbody != null)
            {
                objectRigidbody.isKinematic = true;
                objectRigidbody.useGravity = false;
            }
            
            // Visual feedback
            UpdateVisualState();
            
            // Audio feedback
            PlayAudioClip(grabSound);
            
            // Haptic feedback
            if (hapticManager != null)
            {
                hapticManager.TriggerGrabFeedback(handSide);
            }
            
            // Invoke events
            OnObjectGrabbed?.Invoke();
            
            Debug.Log($"{gameObject.name} grabbed by {handSide} hand");
        }
        
        public virtual void OnReleased(HandTrackingManager.HandSide handSide)
        {
            if (!isGrabbed || grabbingHand != handSide) return;
            
            isGrabbed = false;
            grabbingHand = null;
            
            // Physics handling
            if (objectRigidbody != null && usePhysicsWhenReleased)
            {
                objectRigidbody.isKinematic = false;
                objectRigidbody.useGravity = true;
            }
            
            // Visual feedback
            UpdateVisualState();
            
            // Audio feedback
            PlayAudioClip(releaseSound);
            
            // Haptic feedback
            if (hapticManager != null)
            {
                hapticManager.TriggerReleaseFeedback(handSide);
            }
            
            // Invoke events
            OnObjectReleased?.Invoke();
            
            Debug.Log($"{gameObject.name} released by {handSide} hand");
        }
        
        public virtual void OnFingerTouch(HandTrackingManager.HandSide handSide, bool isTouching)
        {
            if (isTouching && !isHovered)
            {
                isHovered = true;
                UpdateVisualState();
                PlayAudioClip(hoverSound);
                OnObjectHovered?.Invoke();
                
                if (hapticManager != null)
                {
                    hapticManager.TriggerHoverFeedback(handSide);
                }
            }
            else if (!isTouching && isHovered)
            {
                isHovered = false;
                UpdateVisualState();
                OnObjectUnhovered?.Invoke();
            }
        }
        
        public virtual void UpdateGrabbedPosition(Vector3 handPosition, Quaternion handRotation, HandTrackingManager.HandSide handSide)
        {
            if (!isGrabbed || grabbingHand != handSide) return;
            
            if (snapToHand)
            {
                transform.position = handPosition;
                transform.rotation = handRotation;
            }
            else
            {
                transform.position = handPosition + handRotation * grabOffset;
                transform.rotation = handRotation * grabRotationOffset;
            }
        }
        
        protected virtual void UpdateVisualState()
        {
            if (objectRenderer == null) return;
            
            Material targetMaterial = normalMaterial;
            
            if (isGrabbed && grabbedMaterial != null)
            {
                targetMaterial = grabbedMaterial;
            }
            else if (isHovered && highlightMaterial != null)
            {
                targetMaterial = highlightMaterial;
            }
            
            if (targetMaterial != null)
            {
                objectRenderer.material = targetMaterial;
            }
            
            // Selection indicator
            if (selectionIndicator != null)
            {
                selectionIndicator.SetActive(isHovered || isGrabbed);
            }
        }
        
        protected virtual void PlayAudioClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
        
        protected virtual Vector3 GetHandPosition(HandTrackingManager.HandSide handSide)
        {
            HandTrackingManager handManager = FindObjectOfType<HandTrackingManager>();
            if (handManager != null)
            {
                return handManager.GetHandPalmPosition(handSide);
            }
            return Vector3.zero;
        }
        
        protected virtual Quaternion GetHandRotation(HandTrackingManager.HandSide handSide)
        {
            HandTrackingManager handManager = FindObjectOfType<HandTrackingManager>();
            if (handManager != null)
            {
                return handManager.GetHandPalmRotation(handSide);
            }
            return Quaternion.identity;
        }
        
        public virtual void ResetToOriginalPosition()
        {
            if (isGrabbed) return;
            
            transform.position = originalPosition;
            transform.rotation = originalRotation;
            transform.SetParent(originalParent);
            
            if (objectRigidbody != null)
            {
                objectRigidbody.velocity = Vector3.zero;
                objectRigidbody.angularVelocity = Vector3.zero;
            }
        }
        
        public virtual void SetCanBeGrabbed(bool canGrab)
        {
            canBeGrabbed = canGrab;
        }
        
        public virtual bool IsGrabbed()
        {
            return isGrabbed;
        }
        
        public virtual HandTrackingManager.HandSide? GetGrabbingHand()
        {
            return grabbingHand;
        }
        
        public virtual bool IsHovered()
        {
            return isHovered;
        }
        
        // Virtual methods for specific object types to override
        public virtual void OnCorrectUsage()
        {
            // Override in derived classes for specific feedback
        }
        
        public virtual void OnIncorrectUsage(string reason)
        {
            // Override in derived classes for specific feedback
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Incorrect usage: {reason}", FeedbackType.Error);
            }
        }
        
        public virtual bool ValidateUsage()
        {
            // Override in derived classes for specific validation
            return true;
        }
        
        protected virtual void OnDrawGizmosSelected()
        {
            // Draw interaction range
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, grabDistance);
            
            // Draw snap point
            if (snapPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(snapPoint.position, Vector3.one * 0.02f);
            }
        }
    }
}