using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.Events;
using System.Collections;

namespace EslamIdea.Interaction
{
    public class InteractableObject : XRGrabInteractable
    {
        [Header("Object Properties")]
        public string objectName = "Interactable Object";
        public ObjectType objectType = ObjectType.General;
        public bool isRequired = false;
        public bool isCorrectlyPlaced = false;
        
        [Header("Visual Feedback")]
        public Material defaultMaterial;
        public Material highlightMaterial;
        public Material errorMaterial;
        public Material successMaterial;
        
        [Header("Audio Feedback")]
        public AudioClip grabSound;
        public AudioClip releaseSound;
        public AudioClip errorSound;
        public AudioClip successSound;
        
        [Header("Events")]
        public UnityEvent<InteractableObject> OnObjectGrabbed;
        public UnityEvent<InteractableObject> OnObjectReleased;
        public UnityEvent<InteractableObject> OnObjectPlaced;
        public UnityEvent<InteractableObject> OnObjectError;
        
        private Renderer objectRenderer;
        private AudioSource audioSource;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private bool isGrabbed = false;
        private bool isHighlighted = false;
        
        public enum ObjectType
        {
            General,
            MedicalSupply,
            PatientChart,
            IVCatheter,
            Tourniquet,
            AlcoholSwab,
            Tape,
            Dressing
        }
        
        protected override void Awake()
        {
            base.Awake();
            
            objectRenderer = GetComponent<Renderer>();
            audioSource = GetComponent<AudioSource>();
            
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            
            // Store original transform
            originalPosition = transform.position;
            originalRotation = transform.rotation;
            
            // Set up XR interaction events
            selectEntered.AddListener(OnSelectEntered);
            selectExited.AddListener(OnSelectExited);
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Set initial material
            if (objectRenderer != null && defaultMaterial != null)
            {
                objectRenderer.material = defaultMaterial;
            }
        }
        
        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            isGrabbed = true;
            OnObjectGrabbed?.Invoke(this);
            
            // Play grab sound
            if (grabSound != null)
            {
                audioSource.PlayOneShot(grabSound);
            }
            
            // Provide haptic feedback
            if (args.interactorObject is XRBaseControllerInteractor controllerInteractor)
            {
                if (controllerInteractor.xrController != null)
                {
                    controllerInteractor.xrController.SendHapticImpulse(0.5f, 0.1f);
                }
            }
        }
        
        private void OnSelectExited(SelectExitEventArgs args)
        {
            isGrabbed = false;
            OnObjectReleased?.Invoke(this);
            
            // Play release sound
            if (releaseSound != null)
            {
                audioSource.PlayOneShot(releaseSound);
            }
            
            // Check if object is correctly placed
            CheckPlacement();
        }
        
        public virtual void CheckPlacement()
        {
            // Override in derived classes for specific placement logic
            Debug.Log($"Checking placement for {objectName}");
        }
        
        public virtual void SetCorrectlyPlaced(bool correct)
        {
            isCorrectlyPlaced = correct;
            
            if (correct)
            {
                ShowSuccessFeedback();
                OnObjectPlaced?.Invoke(this);
            }
            else
            {
                ShowErrorFeedback();
                OnObjectError?.Invoke(this);
            }
        }
        
        public virtual void ShowHighlight(bool highlight)
        {
            if (isHighlighted == highlight) return;
            
            isHighlighted = highlight;
            
            if (objectRenderer != null)
            {
                if (highlight && highlightMaterial != null)
                {
                    objectRenderer.material = highlightMaterial;
                }
                else if (defaultMaterial != null)
                {
                    objectRenderer.material = defaultMaterial;
                }
            }
        }
        
        public virtual void ShowErrorFeedback()
        {
            if (objectRenderer != null && errorMaterial != null)
            {
                StartCoroutine(FlashMaterial(errorMaterial, 0.5f));
            }
            
            if (errorSound != null)
            {
                audioSource.PlayOneShot(errorSound);
            }
        }
        
        public virtual void ShowSuccessFeedback()
        {
            if (objectRenderer != null && successMaterial != null)
            {
                StartCoroutine(FlashMaterial(successMaterial, 0.5f));
            }
            
            if (successSound != null)
            {
                audioSource.PlayOneShot(successSound);
            }
        }
        
        private IEnumerator FlashMaterial(Material material, float duration)
        {
            Material originalMaterial = objectRenderer.material;
            objectRenderer.material = material;
            
            yield return new WaitForSeconds(duration);
            
            if (objectRenderer != null)
            {
                objectRenderer.material = originalMaterial;
            }
        }
        
        public virtual void ResetToOriginalPosition()
        {
            transform.position = originalPosition;
            transform.rotation = originalRotation;
            isCorrectlyPlaced = false;
        }
        
        public virtual void SetGrabbedState(bool grabbed)
        {
            isGrabbed = grabbed;
        }
        
        public bool IsGrabbed()
        {
            return isGrabbed;
        }
        
        public bool IsCorrectlyPlaced()
        {
            return isCorrectlyPlaced;
        }
        
        public string GetObjectName()
        {
            return objectName;
        }
        
        public ObjectType GetObjectType()
        {
            return objectType;
        }
        
        protected override void OnDestroy()
        {
            base.OnDestroy();
            
            // Clean up event listeners
            selectEntered.RemoveListener(OnSelectEntered);
            selectExited.RemoveListener(OnSelectExited);
        }
    }
}