using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

namespace EslamIdea.Interaction
{
    public class HandTrackingManager : MonoBehaviour
    {
        [Header("Hand Tracking Settings")]
        public bool enableHandTracking = true;
        public float grabThreshold = 0.8f;
        public float releaseThreshold = 0.3f;
        
        [Header("Haptic Feedback")]
        public bool enableHaptics = true;
        public float hapticIntensity = 0.5f;
        public float hapticDuration = 0.1f;
        
        [Header("References")]
        public Transform leftHandAnchor;
        public Transform rightHandAnchor;
        public LayerMask interactableLayerMask = -1;
        
        private XRDirectInteractor leftHandInteractor;
        private XRDirectInteractor rightHandInteractor;
        private List<InteractableObject> interactableObjects = new List<InteractableObject>();
        
        private void Start()
        {
            InitializeHandTracking();
            FindInteractableObjects();
        }
        
        private void InitializeHandTracking()
        {
            // Create hand interactors if they don't exist
            if (leftHandAnchor != null && leftHandAnchor.GetComponent<XRDirectInteractor>() == null)
            {
                leftHandInteractor = leftHandAnchor.gameObject.AddComponent<XRDirectInteractor>();
            }
            
            if (rightHandAnchor != null && rightHandAnchor.GetComponent<XRDirectInteractor>() == null)
            {
                rightHandInteractor = rightHandAnchor.gameObject.AddComponent<XRDirectInteractor>();
            }
            
            // Configure interactor settings
            if (leftHandInteractor != null)
            {
                leftHandInteractor.interactionLayers = interactableLayerMask;
                leftHandInteractor.selectActionTrigger = XRBaseControllerInteractor.InputTriggerType.StateChange;
            }
            
            if (rightHandInteractor != null)
            {
                rightHandInteractor.interactionLayers = interactableLayerMask;
                rightHandInteractor.selectActionTrigger = XRBaseControllerInteractor.InputTriggerType.StateChange;
            }
        }
        
        private void FindInteractableObjects()
        {
            InteractableObject[] objects = FindObjectsOfType<InteractableObject>();
            interactableObjects.AddRange(objects);
            
            foreach (var obj in interactableObjects)
            {
                obj.OnGrabbed += OnObjectGrabbed;
                obj.OnReleased += OnObjectReleased;
            }
        }
        
        private void OnObjectGrabbed(InteractableObject obj, XRBaseInteractor interactor)
        {
            Debug.Log($"Grabbed object: {obj.name}");
            
            // Provide haptic feedback
            if (enableHaptics)
            {
                TriggerHapticFeedback(interactor, hapticIntensity, hapticDuration);
            }
            
            // Update object state
            obj.SetGrabbedState(true);
        }
        
        private void OnObjectReleased(InteractableObject obj, XRBaseInteractor interactor)
        {
            Debug.Log($"Released object: {obj.name}");
            
            // Provide haptic feedback
            if (enableHaptics)
            {
                TriggerHapticFeedback(interactor, hapticIntensity * 0.5f, hapticDuration);
            }
            
            // Update object state
            obj.SetGrabbedState(false);
        }
        
        private void TriggerHapticFeedback(XRBaseInteractor interactor, float intensity, float duration)
        {
            if (interactor is XRBaseControllerInteractor controllerInteractor)
            {
                if (controllerInteractor.xrController != null)
                {
                    controllerInteractor.xrController.SendHapticImpulse(intensity, duration);
                }
            }
        }
        
        public void AddInteractableObject(InteractableObject obj)
        {
            if (!interactableObjects.Contains(obj))
            {
                interactableObjects.Add(obj);
                obj.OnGrabbed += OnObjectGrabbed;
                obj.OnReleased += OnObjectReleased;
            }
        }
        
        public void RemoveInteractableObject(InteractableObject obj)
        {
            if (interactableObjects.Contains(obj))
            {
                obj.OnGrabbed -= OnObjectGrabbed;
                obj.OnReleased -= OnObjectReleased;
                interactableObjects.Remove(obj);
            }
        }
        
        public bool IsHandNearObject(Transform handTransform, Transform objectTransform, float distance = 0.1f)
        {
            if (handTransform == null || objectTransform == null) return false;
            
            float distanceToObject = Vector3.Distance(handTransform.position, objectTransform.position);
            return distanceToObject <= distance;
        }
        
        public void SetHandTrackingEnabled(bool enabled)
        {
            enableHandTracking = enabled;
            
            if (leftHandInteractor != null)
                leftHandInteractor.enabled = enabled;
            
            if (rightHandInteractor != null)
                rightHandInteractor.enabled = enabled;
        }
        
        public void SetHapticsEnabled(bool enabled)
        {
            enableHaptics = enabled;
        }
        
        private void OnDestroy()
        {
            // Clean up event subscriptions
            foreach (var obj in interactableObjects)
            {
                if (obj != null)
                {
                    obj.OnGrabbed -= OnObjectGrabbed;
                    obj.OnReleased -= OnObjectReleased;
                }
            }
        }
    }
}