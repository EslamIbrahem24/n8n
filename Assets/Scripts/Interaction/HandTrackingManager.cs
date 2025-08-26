using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

namespace EslamIdea.Interaction
{
    public class HandTrackingManager : MonoBehaviour
    {
        [Header("Hand Tracking")]
        public bool enableHandTracking = true;
        public float handTrackingConfidence = 0.8f;
        
        [Header("Hand References")]
        public Transform leftHandAnchor;
        public Transform rightHandAnchor;
        public GameObject leftHandModel;
        public GameObject rightHandModel;
        
        [Header("Interaction Settings")]
        public float grabDistance = 0.1f;
        public float pinchThreshold = 0.02f;
        public LayerMask interactableLayerMask;
        
        [Header("Haptic Feedback")]
        public XRBaseController leftController;
        public XRBaseController rightController;
        
        private HandData leftHandData;
        private HandData rightHandData;
        private List<InteractableObject> nearbyInteractables;
        
        private void Awake()
        {
            InitializeHandData();
            nearbyInteractables = new List<InteractableObject>();
        }
        
        private void Start()
        {
            SetupHandTracking();
            SetupHapticFeedback();
        }
        
        private void Update()
        {
            if (enableHandTracking)
            {
                UpdateHandTracking();
                CheckHandInteractions();
                UpdateHandVisuals();
            }
        }
        
        private void InitializeHandData()
        {
            leftHandData = new HandData();
            rightHandData = new HandData();
        }
        
        private void SetupHandTracking()
        {
            // Find hand anchors
            if (leftHandAnchor == null)
            {
                var leftHand = GameObject.Find("LeftHandAnchor");
                if (leftHand != null) leftHandAnchor = leftHand.transform;
            }
            
            if (rightHandAnchor == null)
            {
                var rightHand = GameObject.Find("RightHandAnchor");
                if (rightHand != null) rightHandAnchor = rightHand.transform;
            }
            
            // Find hand models
            if (leftHandModel == null)
            {
                leftHandModel = GameObject.Find("LeftHandModel");
            }
            
            if (rightHandModel == null)
            {
                rightHandModel = GameObject.Find("RightHandModel");
            }
            
            LogHandTrackingStatus();
        }
        
        private void SetupHapticFeedback()
        {
            // Find controllers for haptic feedback
            if (leftController == null)
            {
                var leftControllerObj = GameObject.Find("LeftController");
                if (leftControllerObj != null)
                {
                    leftController = leftControllerObj.GetComponent<XRBaseController>();
                }
            }
            
            if (rightController == null)
            {
                var rightControllerObj = GameObject.Find("RightController");
                if (rightControllerObj != null)
                {
                    rightController = rightControllerObj.GetComponent<XRBaseController>();
                }
            }
        }
        
        private void UpdateHandTracking()
        {
            // Update left hand data
            if (leftHandAnchor != null)
            {
                leftHandData.position = leftHandAnchor.position;
                leftHandData.rotation = leftHandAnchor.rotation;
                leftHandData.isTracked = true;
                
                // Get finger positions (this would integrate with actual hand tracking SDK)
                UpdateFingerPositions(leftHandData);
            }
            else
            {
                leftHandData.isTracked = false;
            }
            
            // Update right hand data
            if (rightHandAnchor != null)
            {
                rightHandData.position = rightHandAnchor.position;
                rightHandData.rotation = rightHandAnchor.rotation;
                rightHandData.isTracked = true;
                
                // Get finger positions
                UpdateFingerPositions(rightHandData);
            }
            else
            {
                rightHandData.isTracked = false;
            }
        }
        
        private void UpdateFingerPositions(HandData handData)
        {
            // This would integrate with actual hand tracking SDK
            // For now, we'll simulate finger positions
            
            // Simulate pinch gesture
            float pinchDistance = Vector3.Distance(handData.thumbTip, handData.indexTip);
            handData.isPinching = pinchDistance < pinchThreshold;
            
            // Simulate grab gesture
            handData.isGrabbing = handData.isPinching && handData.confidence > handTrackingConfidence;
        }
        
        private void CheckHandInteractions()
        {
            // Check for nearby interactable objects
            CheckNearbyInteractables();
            
            // Handle grab interactions
            HandleGrabInteractions();
            
            // Handle pinch interactions
            HandlePinchInteractions();
        }
        
        private void CheckNearbyInteractables()
        {
            nearbyInteractables.Clear();
            
            // Check left hand
            if (leftHandData.isTracked)
            {
                Collider[] nearbyColliders = Physics.OverlapSphere(leftHandData.position, grabDistance, interactableLayerMask);
                foreach (var collider in nearbyColliders)
                {
                    var interactable = collider.GetComponent<InteractableObject>();
                    if (interactable != null && !nearbyInteractables.Contains(interactable))
                    {
                        nearbyInteractables.Add(interactable);
                        interactable.OnHandNearby(leftHandData, true);
                    }
                }
            }
            
            // Check right hand
            if (rightHandData.isTracked)
            {
                Collider[] nearbyColliders = Physics.OverlapSphere(rightHandData.position, grabDistance, interactableLayerMask);
                foreach (var collider in nearbyColliders)
                {
                    var interactable = collider.GetComponent<InteractableObject>();
                    if (interactable != null && !nearbyInteractables.Contains(interactable))
                    {
                        nearbyInteractables.Add(interactable);
                        interactable.OnHandNearby(rightHandData, true);
                    }
                }
            }
        }
        
        private void HandleGrabInteractions()
        {
            // Left hand grab
            if (leftHandData.isGrabbing && leftHandData.grabbedObject == null)
            {
                TryGrabObject(leftHandData);
            }
            else if (!leftHandData.isGrabbing && leftHandData.grabbedObject != null)
            {
                ReleaseObject(leftHandData);
            }
            
            // Right hand grab
            if (rightHandData.isGrabbing && rightHandData.grabbedObject == null)
            {
                TryGrabObject(rightHandData);
            }
            else if (!rightHandData.isGrabbing && rightHandData.grabbedObject != null)
            {
                ReleaseObject(rightHandData);
            }
        }
        
        private void HandlePinchInteractions()
        {
            // Handle pinch-specific interactions (like precise tool manipulation)
            if (leftHandData.isPinching && leftHandData.grabbedObject != null)
            {
                HandlePinchManipulation(leftHandData);
            }
            
            if (rightHandData.isPinching && rightHandData.grabbedObject != null)
            {
                HandlePinchManipulation(rightHandData);
            }
        }
        
        private void TryGrabObject(HandData handData)
        {
            // Find the closest interactable object
            InteractableObject closestObject = null;
            float closestDistance = float.MaxValue;
            
            foreach (var interactable in nearbyInteractables)
            {
                float distance = Vector3.Distance(handData.position, interactable.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestObject = interactable;
                }
            }
            
            if (closestObject != null && closestObject.CanBeGrabbed(handData))
            {
                handData.grabbedObject = closestObject;
                closestObject.OnGrabbed(handData);
                
                // Trigger haptic feedback
                TriggerHapticFeedback(handData.isLeftHand ? leftController : rightController, "grab");
                
                Debug.Log($"Grabbed object: {closestObject.name} with {handData.isLeftHand ? "left" : "right"} hand");
            }
        }
        
        private void ReleaseObject(HandData handData)
        {
            if (handData.grabbedObject != null)
            {
                handData.grabbedObject.OnReleased(handData);
                handData.grabbedObject = null;
                
                // Trigger haptic feedback
                TriggerHapticFeedback(handData.isLeftHand ? leftController : rightController, "release");
                
                Debug.Log($"Released object with {handData.isLeftHand ? "left" : "right"} hand");
            }
        }
        
        private void HandlePinchManipulation(HandData handData)
        {
            if (handData.grabbedObject != null)
            {
                handData.grabbedObject.OnPinchManipulation(handData);
            }
        }
        
        private void UpdateHandVisuals()
        {
            // Update hand model visibility and position
            if (leftHandModel != null)
            {
                leftHandModel.SetActive(leftHandData.isTracked);
                if (leftHandData.isTracked)
                {
                    leftHandModel.transform.position = leftHandData.position;
                    leftHandModel.transform.rotation = leftHandData.rotation;
                }
            }
            
            if (rightHandModel != null)
            {
                rightHandModel.SetActive(rightHandData.isTracked);
                if (rightHandData.isTracked)
                {
                    rightHandModel.transform.position = rightHandData.position;
                    rightHandModel.transform.rotation = rightHandData.rotation;
                }
            }
        }
        
        private void TriggerHapticFeedback(XRBaseController controller, string feedbackType)
        {
            if (controller == null) return;
            
            switch (feedbackType)
            {
                case "grab":
                    controller.SendHapticImpulse(0.6f, 0.1f);
                    break;
                case "release":
                    controller.SendHapticImpulse(0.3f, 0.05f);
                    break;
                case "pinch":
                    controller.SendHapticImpulse(0.4f, 0.08f);
                    break;
            }
        }
        
        private void LogHandTrackingStatus()
        {
            Debug.Log($"Hand Tracking Manager initialized - Left: {(leftHandAnchor != null ? "Found" : "Missing")}, Right: {(rightHandAnchor != null ? "Found" : "Missing")}");
        }
        
        public HandData GetLeftHandData() => leftHandData;
        public HandData GetRightHandData() => rightHandData;
        
        public bool IsHandTrackingEnabled() => enableHandTracking;
    }
    
    [System.Serializable]
    public class HandData
    {
        public Vector3 position;
        public Quaternion rotation;
        public bool isTracked;
        public float confidence;
        
        // Finger positions
        public Vector3 thumbTip;
        public Vector3 indexTip;
        public Vector3 middleTip;
        public Vector3 ringTip;
        public Vector3 pinkyTip;
        
        // Gesture states
        public bool isPinching;
        public bool isGrabbing;
        
        // Interaction state
        public InteractableObject grabbedObject;
        
        public bool isLeftHand => position.x < 0f;
    }
    
    public abstract class InteractableObject : MonoBehaviour
    {
        public bool canBeGrabbed = true;
        public bool requiresPinch = false;
        
        public virtual bool CanBeGrabbed(HandData handData)
        {
            return canBeGrabbed && (!requiresPinch || handData.isPinching);
        }
        
        public virtual void OnHandNearby(HandData handData, bool isNearby)
        {
            // Override in derived classes
        }
        
        public virtual void OnGrabbed(HandData handData)
        {
            // Override in derived classes
        }
        
        public virtual void OnReleased(HandData handData)
        {
            // Override in derived classes
        }
        
        public virtual void OnPinchManipulation(HandData handData)
        {
            // Override in derived classes
        }
    }
}