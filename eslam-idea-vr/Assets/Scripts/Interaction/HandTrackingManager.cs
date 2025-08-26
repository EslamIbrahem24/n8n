using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Meta.XR;
using System.Collections.Generic;

namespace EslamIdea.Interaction
{
    public class HandTrackingManager : MonoBehaviour
    {
        [Header("Hand Tracking Settings")]
        public bool enableHandTracking = true;
        public float handConfidenceThreshold = 0.7f;
        public LayerMask interactableLayerMask = -1;
        
        [Header("Hand References")]
        public Transform leftHandAnchor;
        public Transform rightHandAnchor;
        public Transform leftHandVisual;
        public Transform rightHandVisual;
        
        [Header("Gesture Recognition")]
        public float pinchThreshold = 0.1f;
        public float grabThreshold = 0.15f;
        public float pointThreshold = 0.8f;
        
        [Header("Haptic Feedback")]
        public bool enableHaptics = true;
        public float hapticAmplitude = 0.5f;
        public float hapticDuration = 0.1f;
        
        private OVRHand leftHand;
        private OVRHand rightHand;
        private OVRSkeleton leftSkeleton;
        private OVRSkeleton rightSkeleton;
        
        private Dictionary<HandGesture, bool> currentGestures;
        private Vector3 leftHandPosition;
        private Vector3 rightHandPosition;
        private Quaternion leftHandRotation;
        private Quaternion rightHandRotation;
        
        private List<IHandInteractable> nearbyInteractables;
        
        public enum HandGesture
        {
            None,
            Pinch,
            Grab,
            Point,
            ThumbsUp,
            Peace,
            OpenPalm
        }
        
        private void Start()
        {
            InitializeHandTracking();
        }
        
        private void InitializeHandTracking()
        {
            if (!enableHandTracking) return;
            
            // Get hand components
            leftHand = leftHandAnchor?.GetComponent<OVRHand>();
            rightHand = rightHandAnchor?.GetComponent<OVRHand>();
            leftSkeleton = leftHandAnchor?.GetComponent<OVRSkeleton>();
            rightSkeleton = rightHandAnchor?.GetComponent<OVRSkeleton>();
            
            // Initialize gesture tracking
            currentGestures = new Dictionary<HandGesture, bool>();
            foreach (HandGesture gesture in System.Enum.GetValues(typeof(HandGesture)))
            {
                currentGestures[gesture] = false;
            }
            
            // Initialize interactables list
            nearbyInteractables = new List<IHandInteractable>();
            
            // Start hand tracking updates
            InvokeRepeating(nameof(UpdateHandTracking), 0f, 0.016f); // 60Hz updates
        }
        
        private void UpdateHandTracking()
        {
            if (!enableHandTracking) return;
            
            UpdateHandPoses();
            UpdateGestureRecognition();
            UpdateInteractables();
        }
        
        private void UpdateHandPoses()
        {
            // Update left hand
            if (leftHand != null && leftHand.IsTracked && leftHand.GetHandConfidence() > handConfidenceThreshold)
            {
                leftHandPosition = leftHandAnchor.position;
                leftHandRotation = leftHandAnchor.rotation;
                
                if (leftHandVisual != null)
                {
                    leftHandVisual.position = leftHandPosition;
                    leftHandVisual.rotation = leftHandRotation;
                    leftHandVisual.gameObject.SetActive(true);
                }
            }
            else if (leftHandVisual != null)
            {
                leftHandVisual.gameObject.SetActive(false);
            }
            
            // Update right hand
            if (rightHand != null && rightHand.IsTracked && rightHand.GetHandConfidence() > handConfidenceThreshold)
            {
                rightHandPosition = rightHandAnchor.position;
                rightHandRotation = rightHandAnchor.rotation;
                
                if (rightHandVisual != null)
                {
                    rightHandVisual.position = rightHandPosition;
                    rightHandVisual.rotation = rightHandRotation;
                    rightHandVisual.gameObject.SetActive(true);
                }
            }
            else if (rightHandVisual != null)
            {
                rightHandVisual.gameObject.SetActive(false);
            }
        }
        
        private void UpdateGestureRecognition()
        {
            // Detect left hand gestures
            if (leftHand != null && leftHand.IsTracked)
            {
                HandGesture leftGesture = DetectHandGesture(leftHand, leftSkeleton);
                UpdateGestureState(HandSide.Left, leftGesture);
            }
            
            // Detect right hand gestures
            if (rightHand != null && rightHand.IsTracked)
            {
                HandGesture rightGesture = DetectHandGesture(rightHand, rightSkeleton);
                UpdateGestureState(HandSide.Right, rightGesture);
            }
        }
        
        private HandGesture DetectHandGesture(OVRHand hand, OVRSkeleton skeleton)
        {
            if (hand == null || skeleton == null) return HandGesture.None;
            
            // Get finger positions
            Vector3[] fingerTips = GetFingerTipPositions(skeleton);
            Vector3[] fingerBases = GetFingerBasePositions(skeleton);
            
            if (fingerTips == null || fingerBases == null) return HandGesture.None;
            
            // Detect pinch gesture (thumb to index finger)
            float pinchDistance = Vector3.Distance(fingerTips[0], fingerTips[1]); // Thumb to index
            if (pinchDistance < pinchThreshold)
            {
                return HandGesture.Pinch;
            }
            
            // Detect grab gesture (all fingers closed)
            bool allFingersClosed = true;
            for (int i = 0; i < fingerTips.Length; i++)
            {
                float fingerDistance = Vector3.Distance(fingerTips[i], fingerBases[i]);
                if (fingerDistance > grabThreshold)
                {
                    allFingersClosed = false;
                    break;
                }
            }
            if (allFingersClosed)
            {
                return HandGesture.Grab;
            }
            
            // Detect point gesture (index extended, others closed)
            bool indexExtended = Vector3.Distance(fingerTips[1], fingerBases[1]) > pointThreshold;
            bool othersClosed = true;
            for (int i = 0; i < fingerTips.Length; i++)
            {
                if (i == 1) continue; // Skip index finger
                float fingerDistance = Vector3.Distance(fingerTips[i], fingerBases[i]);
                if (fingerDistance > grabThreshold)
                {
                    othersClosed = false;
                    break;
                }
            }
            if (indexExtended && othersClosed)
            {
                return HandGesture.Point;
            }
            
            // Detect open palm (all fingers extended)
            bool allFingersExtended = true;
            for (int i = 0; i < fingerTips.Length; i++)
            {
                float fingerDistance = Vector3.Distance(fingerTips[i], fingerBases[i]);
                if (fingerDistance < pointThreshold)
                {
                    allFingersExtended = false;
                    break;
                }
            }
            if (allFingersExtended)
            {
                return HandGesture.OpenPalm;
            }
            
            return HandGesture.None;
        }
        
        private Vector3[] GetFingerTipPositions(OVRSkeleton skeleton)
        {
            if (skeleton == null || skeleton.Bones == null) return null;
            
            Vector3[] tips = new Vector3[5];
            int[] tipBoneIndices = { 4, 8, 12, 16, 20 }; // Thumb, Index, Middle, Ring, Pinky tips
            
            for (int i = 0; i < 5; i++)
            {
                if (tipBoneIndices[i] < skeleton.Bones.Count)
                {
                    tips[i] = skeleton.Bones[tipBoneIndices[i]].Transform.position;
                }
            }
            
            return tips;
        }
        
        private Vector3[] GetFingerBasePositions(OVRSkeleton skeleton)
        {
            if (skeleton == null || skeleton.Bones == null) return null;
            
            Vector3[] bases = new Vector3[5];
            int[] baseBoneIndices = { 1, 5, 9, 13, 17 }; // Thumb, Index, Middle, Ring, Pinky bases
            
            for (int i = 0; i < 5; i++)
            {
                if (baseBoneIndices[i] < skeleton.Bones.Count)
                {
                    bases[i] = skeleton.Bones[baseBoneIndices[i]].Transform.position;
                }
            }
            
            return bases;
        }
        
        private void UpdateGestureState(HandSide side, HandGesture gesture)
        {
            HandGesture previousGesture = currentGestures.ContainsKey(gesture) ? currentGestures[gesture] : HandGesture.None;
            
            // Update gesture state
            currentGestures[gesture] = true;
            
            // Trigger haptic feedback for new gestures
            if (enableHaptics && gesture != HandGesture.None && previousGesture != gesture)
            {
                TriggerHapticFeedback(side, hapticAmplitude, hapticDuration);
            }
            
            // Notify interactables of gesture changes
            NotifyGestureChange(side, gesture);
        }
        
        private void UpdateInteractables()
        {
            // Find nearby interactable objects
            Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, 2f, interactableLayerMask);
            
            nearbyInteractables.Clear();
            foreach (Collider col in nearbyColliders)
            {
                IHandInteractable interactable = col.GetComponent<IHandInteractable>();
                if (interactable != null)
                {
                    nearbyInteractables.Add(interactable);
                }
            }
            
            // Update interactable states based on hand proximity
            foreach (IHandInteractable interactable in nearbyInteractables)
            {
                float leftDistance = Vector3.Distance(leftHandPosition, interactable.GetInteractionPoint());
                float rightDistance = Vector3.Distance(rightHandPosition, interactable.GetInteractionPoint());
                
                interactable.UpdateProximity(Mathf.Min(leftDistance, rightDistance));
            }
        }
        
        private void NotifyGestureChange(HandSide side, HandGesture gesture)
        {
            foreach (IHandInteractable interactable in nearbyInteractables)
            {
                interactable.OnHandGestureChanged(side, gesture);
            }
        }
        
        public void TriggerHapticFeedback(HandSide side, float amplitude, float duration)
        {
            if (!enableHaptics) return;
            
            OVRInput.Controller controller = (side == HandSide.Left) ? 
                OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            
            OVRHapticsClip hapticsClip = new OVRHapticsClip();
            hapticsClip.Samples = new byte[(int)(duration * 1000)]; // 1kHz sample rate
            
            for (int i = 0; i < hapticsClip.Samples.Length; i++)
            {
                hapticsClip.Samples[i] = (byte)(amplitude * 255);
            }
            
            if (side == HandSide.Left)
            {
                OVRHaptics.LeftChannel.Mix(hapticsClip);
            }
            else
            {
                OVRHaptics.RightChannel.Mix(hapticsClip);
            }
        }
        
        public HandGesture GetCurrentGesture(HandSide side)
        {
            // Return the most recent gesture for the specified hand
            foreach (var gesture in currentGestures)
            {
                if (gesture.Value) return gesture.Key;
            }
            return HandGesture.None;
        }
        
        public Vector3 GetHandPosition(HandSide side)
        {
            return (side == HandSide.Left) ? leftHandPosition : rightHandPosition;
        }
        
        public Quaternion GetHandRotation(HandSide side)
        {
            return (side == HandSide.Left) ? leftHandRotation : rightHandRotation;
        }
        
        public bool IsHandTracked(HandSide side)
        {
            OVRHand hand = (side == HandSide.Left) ? leftHand : rightHand;
            return hand != null && hand.IsTracked && hand.GetHandConfidence() > handConfidenceThreshold;
        }
        
        public enum HandSide
        {
            Left,
            Right
        }
    }
    
    public interface IHandInteractable
    {
        Vector3 GetInteractionPoint();
        void UpdateProximity(float distance);
        void OnHandGestureChanged(HandTrackingManager.HandSide side, HandTrackingManager.HandGesture gesture);
    }
}