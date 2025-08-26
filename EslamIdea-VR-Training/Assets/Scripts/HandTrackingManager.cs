using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

namespace EslamIdea.VRTraining
{
    /// <summary>
    /// Manages hand tracking for natural interactions with medical equipment
    /// </summary>
    public class HandTrackingManager : MonoBehaviour
    {
        [Header("Hand Tracking Setup")]
        [SerializeField] private XRHandSubsystem handSubsystem;
        [SerializeField] private Transform leftHandRoot;
        [SerializeField] private Transform rightHandRoot;
        
        [Header("Hand Models")]
        [SerializeField] private GameObject leftHandModel;
        [SerializeField] private GameObject rightHandModel;
        [SerializeField] private Material handMaterial;
        
        [Header("Interaction Settings")]
        [SerializeField] private float grabThreshold = 0.7f;
        [SerializeField] private float pinchThreshold = 0.8f;
        [SerializeField] private LayerMask interactableLayer = -1;
        [SerializeField] private float interactionRange = 0.1f;
        
        [Header("Visual Feedback")]
        [SerializeField] private GameObject fingerTipIndicator;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color hoverColor = Color.yellow;
        [SerializeField] private Color grabColor = Color.green;
        
        // Hand tracking data
        private XRHand leftHand;
        private XRHand rightHand;
        private bool leftHandTracked = false;
        private bool rightHandTracked = false;
        
        // Interaction tracking
        private Dictionary<XRHandJointID, Transform> leftHandJoints;
        private Dictionary<XRHandJointID, Transform> rightHandJoints;
        private List<InteractableObject> nearbyInteractables;
        private InteractableObject leftHandGrabbedObject;
        private InteractableObject rightHandGrabbedObject;
        
        // Gesture recognition
        private HandGestureRecognizer gestureRecognizer;
        
        // Events
        public System.Action<bool> OnLeftHandTrackingChanged;
        public System.Action<bool> OnRightHandTrackingChanged;
        public System.Action<InteractableObject, HandSide> OnObjectGrabbed;
        public System.Action<InteractableObject, HandSide> OnObjectReleased;
        public System.Action<HandGesture, HandSide> OnGestureRecognized;
        
        public enum HandSide
        {
            Left,
            Right
        }
        
        public enum HandGesture
        {
            Open,
            Fist,
            Point,
            Pinch,
            Peace,
            ThumbsUp
        }
        
        private void Awake()
        {
            InitializeHandTracking();
            InitializeInteractionSystem();
            gestureRecognizer = new HandGestureRecognizer();
            nearbyInteractables = new List<InteractableObject>();
        }
        
        private void InitializeHandTracking()
        {
            // Initialize hand joint dictionaries
            leftHandJoints = new Dictionary<XRHandJointID, Transform>();
            rightHandJoints = new Dictionary<XRHandJointID, Transform>();
            
            // Create hand joint transforms
            CreateHandJointTransforms(leftHandJoints, leftHandRoot, "Left");
            CreateHandJointTransforms(rightHandJoints, rightHandRoot, "Right");
        }
        
        private void CreateHandJointTransforms(Dictionary<XRHandJointID, Transform> jointDict, Transform handRoot, string handName)
        {
            foreach (XRHandJointID jointID in System.Enum.GetValues(typeof(XRHandJointID)))
            {
                GameObject jointObj = new GameObject($"{handName}Hand_{jointID}");
                jointObj.transform.SetParent(handRoot);
                jointDict[jointID] = jointObj.transform;
            }
        }
        
        private void InitializeInteractionSystem()
        {
            // Setup interaction sphere colliders for fingertips
            SetupFingerTipColliders();
        }
        
        private void SetupFingerTipColliders()
        {
            // Create colliders for index finger tips for precise interaction
            SetupFingerTipCollider(leftHandJoints[XRHandJointID.IndexTip], HandSide.Left);
            SetupFingerTipCollider(rightHandJoints[XRHandJointID.IndexTip], HandSide.Right);
            SetupFingerTipCollider(leftHandJoints[XRHandJointID.ThumbTip], HandSide.Left);
            SetupFingerTipCollider(rightHandJoints[XRHandJointID.ThumbTip], HandSide.Right);
        }
        
        private void SetupFingerTipCollider(Transform fingerTip, HandSide handSide)
        {
            GameObject colliderObj = Instantiate(fingerTipIndicator, fingerTip);
            colliderObj.name = $"FingerTipCollider_{handSide}";
            
            SphereCollider collider = colliderObj.GetComponent<SphereCollider>();
            if (collider == null)
            {
                collider = colliderObj.AddComponent<SphereCollider>();
            }
            collider.radius = 0.01f;
            collider.isTrigger = true;
            
            FingerTipInteractor interactor = colliderObj.AddComponent<FingerTipInteractor>();
            interactor.Initialize(this, handSide);
        }
        
        private void Update()
        {
            UpdateHandTracking();
            UpdateInteractions();
            UpdateGestureRecognition();
        }
        
        private void UpdateHandTracking()
        {
            if (handSubsystem != null && handSubsystem.running)
            {
                // Update left hand
                if (handSubsystem.leftHand.isTracked != leftHandTracked)
                {
                    leftHandTracked = handSubsystem.leftHand.isTracked;
                    OnLeftHandTrackingChanged?.Invoke(leftHandTracked);
                    leftHandModel?.SetActive(leftHandTracked);
                }
                
                if (leftHandTracked)
                {
                    leftHand = handSubsystem.leftHand;
                    UpdateHandJointPositions(leftHand, leftHandJoints);
                }
                
                // Update right hand
                if (handSubsystem.rightHand.isTracked != rightHandTracked)
                {
                    rightHandTracked = handSubsystem.rightHand.isTracked;
                    OnRightHandTrackingChanged?.Invoke(rightHandTracked);
                    rightHandModel?.SetActive(rightHandTracked);
                }
                
                if (rightHandTracked)
                {
                    rightHand = handSubsystem.rightHand;
                    UpdateHandJointPositions(rightHand, rightHandJoints);
                }
            }
        }
        
        private void UpdateHandJointPositions(XRHand hand, Dictionary<XRHandJointID, Transform> joints)
        {
            foreach (var jointPair in joints)
            {
                if (hand.GetJoint(jointPair.Key).TryGetPose(out Pose pose))
                {
                    jointPair.Value.position = pose.position;
                    jointPair.Value.rotation = pose.rotation;
                }
            }
        }
        
        private void UpdateInteractions()
        {
            // Check for grab/release with left hand
            if (leftHandTracked)
            {
                UpdateHandInteraction(HandSide.Left, leftHand, ref leftHandGrabbedObject);
            }
            
            // Check for grab/release with right hand
            if (rightHandTracked)
            {
                UpdateHandInteraction(HandSide.Right, rightHand, ref rightHandGrabbedObject);
            }
        }
        
        private void UpdateHandInteraction(HandSide handSide, XRHand hand, ref InteractableObject grabbedObject)
        {
            float grabStrength = CalculateGrabStrength(hand);
            bool isGrabbing = grabStrength > grabThreshold;
            
            if (isGrabbing && grabbedObject == null)
            {
                // Try to grab nearby object
                InteractableObject nearestObject = FindNearestInteractable(handSide);
                if (nearestObject != null && nearestObject.CanBeGrabbed())
                {
                    grabbedObject = nearestObject;
                    nearestObject.OnGrabbed(handSide);
                    OnObjectGrabbed?.Invoke(nearestObject, handSide);
                }
            }
            else if (!isGrabbing && grabbedObject != null)
            {
                // Release grabbed object
                grabbedObject.OnReleased(handSide);
                OnObjectReleased?.Invoke(grabbedObject, handSide);
                grabbedObject = null;
            }
            
            // Update object position if grabbed
            if (grabbedObject != null)
            {
                Vector3 handPosition = GetHandPalmPosition(handSide);
                Quaternion handRotation = GetHandPalmRotation(handSide);
                grabbedObject.UpdateGrabbedPosition(handPosition, handRotation, handSide);
            }
        }
        
        private float CalculateGrabStrength(XRHand hand)
        {
            // Calculate grab strength based on finger curl
            float totalCurl = 0f;
            int fingerCount = 0;
            
            // Check each finger (excluding thumb for simplicity)
            XRHandJointID[] fingerTips = {
                XRHandJointID.IndexTip,
                XRHandJointID.MiddleTip,
                XRHandJointID.RingTip,
                XRHandJointID.LittleTip
            };
            
            XRHandJointID[] fingerBases = {
                XRHandJointID.IndexProximal,
                XRHandJointID.MiddleProximal,
                XRHandJointID.RingProximal,
                XRHandJointID.LittleProximal
            };
            
            for (int i = 0; i < fingerTips.Length; i++)
            {
                if (hand.GetJoint(fingerTips[i]).TryGetPose(out Pose tipPose) &&
                    hand.GetJoint(fingerBases[i]).TryGetPose(out Pose basePose))
                {
                    float distance = Vector3.Distance(tipPose.position, basePose.position);
                    float normalizedCurl = 1f - Mathf.Clamp01(distance / 0.08f); // Approximate finger length
                    totalCurl += normalizedCurl;
                    fingerCount++;
                }
            }
            
            return fingerCount > 0 ? totalCurl / fingerCount : 0f;
        }
        
        private InteractableObject FindNearestInteractable(HandSide handSide)
        {
            Vector3 handPosition = GetHandPalmPosition(handSide);
            InteractableObject nearest = null;
            float nearestDistance = float.MaxValue;
            
            foreach (var interactable in nearbyInteractables)
            {
                if (interactable != null && interactable.CanBeGrabbed())
                {
                    float distance = Vector3.Distance(handPosition, interactable.transform.position);
                    if (distance < interactionRange && distance < nearestDistance)
                    {
                        nearest = interactable;
                        nearestDistance = distance;
                    }
                }
            }
            
            return nearest;
        }
        
        private void UpdateGestureRecognition()
        {
            if (leftHandTracked)
            {
                HandGesture leftGesture = gestureRecognizer.RecognizeGesture(leftHand);
                OnGestureRecognized?.Invoke(leftGesture, HandSide.Left);
            }
            
            if (rightHandTracked)
            {
                HandGesture rightGesture = gestureRecognizer.RecognizeGesture(rightHand);
                OnGestureRecognized?.Invoke(rightGesture, HandSide.Right);
            }
        }
        
        public Vector3 GetHandPalmPosition(HandSide handSide)
        {
            var joints = handSide == HandSide.Left ? leftHandJoints : rightHandJoints;
            if (joints.TryGetValue(XRHandJointID.Palm, out Transform palmTransform))
            {
                return palmTransform.position;
            }
            return Vector3.zero;
        }
        
        public Quaternion GetHandPalmRotation(HandSide handSide)
        {
            var joints = handSide == HandSide.Left ? leftHandJoints : rightHandJoints;
            if (joints.TryGetValue(XRHandJointID.Palm, out Transform palmTransform))
            {
                return palmTransform.rotation;
            }
            return Quaternion.identity;
        }
        
        public Vector3 GetFingerTipPosition(HandSide handSide, XRHandJointID fingerTip)
        {
            var joints = handSide == HandSide.Left ? leftHandJoints : rightHandJoints;
            if (joints.TryGetValue(fingerTip, out Transform tipTransform))
            {
                return tipTransform.position;
            }
            return Vector3.zero;
        }
        
        public bool IsHandTracked(HandSide handSide)
        {
            return handSide == HandSide.Left ? leftHandTracked : rightHandTracked;
        }
        
        public void RegisterInteractable(InteractableObject interactable)
        {
            if (!nearbyInteractables.Contains(interactable))
            {
                nearbyInteractables.Add(interactable);
            }
        }
        
        public void UnregisterInteractable(InteractableObject interactable)
        {
            nearbyInteractables.Remove(interactable);
        }
        
        public bool IsObjectGrabbed(InteractableObject obj)
        {
            return leftHandGrabbedObject == obj || rightHandGrabbedObject == obj;
        }
        
        public HandSide? GetGrabbingHand(InteractableObject obj)
        {
            if (leftHandGrabbedObject == obj) return HandSide.Left;
            if (rightHandGrabbedObject == obj) return HandSide.Right;
            return null;
        }
    }
    
    /// <summary>
    /// Handles finger tip collision detection for precise interactions
    /// </summary>
    public class FingerTipInteractor : MonoBehaviour
    {
        private HandTrackingManager handManager;
        private HandTrackingManager.HandSide handSide;
        private List<InteractableObject> touchingObjects;
        
        public void Initialize(HandTrackingManager manager, HandTrackingManager.HandSide side)
        {
            handManager = manager;
            handSide = side;
            touchingObjects = new List<InteractableObject>();
        }
        
        private void OnTriggerEnter(Collider other)
        {
            InteractableObject interactable = other.GetComponent<InteractableObject>();
            if (interactable != null)
            {
                touchingObjects.Add(interactable);
                handManager.RegisterInteractable(interactable);
                interactable.OnFingerTouch(handSide, true);
            }
        }
        
        private void OnTriggerExit(Collider other)
        {
            InteractableObject interactable = other.GetComponent<InteractableObject>();
            if (interactable != null)
            {
                touchingObjects.Remove(interactable);
                interactable.OnFingerTouch(handSide, false);
                
                if (!IsTouchingAnyFinger(interactable))
                {
                    handManager.UnregisterInteractable(interactable);
                }
            }
        }
        
        private bool IsTouchingAnyFinger(InteractableObject obj)
        {
            // Check if object is still touching any finger colliders
            return touchingObjects.Contains(obj);
        }
    }
    
    /// <summary>
    /// Recognizes hand gestures for additional interaction options
    /// </summary>
    public class HandGestureRecognizer
    {
        public HandTrackingManager.HandGesture RecognizeGesture(XRHand hand)
        {
            // Simple gesture recognition based on finger positions
            if (IsPointingGesture(hand))
                return HandTrackingManager.HandGesture.Point;
            
            if (IsPinchGesture(hand))
                return HandTrackingManager.HandGesture.Pinch;
            
            if (IsFistGesture(hand))
                return HandTrackingManager.HandGesture.Fist;
            
            if (IsThumbsUpGesture(hand))
                return HandTrackingManager.HandGesture.ThumbsUp;
            
            if (IsPeaceGesture(hand))
                return HandTrackingManager.HandGesture.Peace;
            
            return HandTrackingManager.HandGesture.Open;
        }
        
        private bool IsPointingGesture(XRHand hand)
        {
            // Index finger extended, others curled
            return IsFingerExtended(hand, XRHandJointID.IndexTip) &&
                   !IsFingerExtended(hand, XRHandJointID.MiddleTip) &&
                   !IsFingerExtended(hand, XRHandJointID.RingTip) &&
                   !IsFingerExtended(hand, XRHandJointID.LittleTip);
        }
        
        private bool IsPinchGesture(XRHand hand)
        {
            // Thumb and index finger close together
            if (hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out Pose thumbPose) &&
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose indexPose))
            {
                float distance = Vector3.Distance(thumbPose.position, indexPose.position);
                return distance < 0.02f; // 2cm threshold
            }
            return false;
        }
        
        private bool IsFistGesture(XRHand hand)
        {
            // All fingers curled
            return !IsFingerExtended(hand, XRHandJointID.IndexTip) &&
                   !IsFingerExtended(hand, XRHandJointID.MiddleTip) &&
                   !IsFingerExtended(hand, XRHandJointID.RingTip) &&
                   !IsFingerExtended(hand, XRHandJointID.LittleTip);
        }
        
        private bool IsThumbsUpGesture(XRHand hand)
        {
            // Thumb extended up, others curled
            return IsFingerExtended(hand, XRHandJointID.ThumbTip) &&
                   !IsFingerExtended(hand, XRHandJointID.IndexTip) &&
                   !IsFingerExtended(hand, XRHandJointID.MiddleTip) &&
                   !IsFingerExtended(hand, XRHandJointID.RingTip) &&
                   !IsFingerExtended(hand, XRHandJointID.LittleTip);
        }
        
        private bool IsPeaceGesture(XRHand hand)
        {
            // Index and middle fingers extended, others curled
            return IsFingerExtended(hand, XRHandJointID.IndexTip) &&
                   IsFingerExtended(hand, XRHandJointID.MiddleTip) &&
                   !IsFingerExtended(hand, XRHandJointID.RingTip) &&
                   !IsFingerExtended(hand, XRHandJointID.LittleTip);
        }
        
        private bool IsFingerExtended(XRHand hand, XRHandJointID fingerTip)
        {
            // Simplified finger extension check based on distance from palm
            if (hand.GetJoint(fingerTip).TryGetPose(out Pose tipPose) &&
                hand.GetJoint(XRHandJointID.Palm).TryGetPose(out Pose palmPose))
            {
                float distance = Vector3.Distance(tipPose.position, palmPose.position);
                return distance > 0.08f; // 8cm threshold for extended finger
            }
            return false;
        }
    }
}