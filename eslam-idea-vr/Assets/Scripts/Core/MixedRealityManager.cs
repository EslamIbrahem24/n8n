using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Meta.XR;

namespace EslamIdea.Core
{
    public class MixedRealityManager : MonoBehaviour
    {
        [Header("Mixed Reality Settings")]
        public bool enablePassthrough = true;
        public bool enableSpatialAnchoring = true;
        public float anchorUpdateInterval = 0.1f;
        
        [Header("Scene Anchoring")]
        public Transform patientBedAnchor;
        public Transform ivStandAnchor;
        public Transform supplyCartAnchor;
        public Transform clipboardAnchor;
        
        [Header("Passthrough Configuration")]
        public Material passthroughMaterial;
        public float passthroughOpacity = 0.8f;
        
        private OVRCameraRig cameraRig;
        private OVRSpatialAnchor[] spatialAnchors;
        private bool anchorsInitialized = false;
        
        private void Start()
        {
            InitializeMixedReality();
        }
        
        private void InitializeMixedReality()
        {
            // Get camera rig reference
            cameraRig = FindObjectOfType<OVRCameraRig>();
            if (cameraRig == null)
            {
                Debug.LogError("OVRCameraRig not found! Mixed Reality features will not work.");
                return;
            }
            
            // Configure passthrough
            if (enablePassthrough)
            {
                ConfigurePassthrough();
            }
            
            // Initialize spatial anchoring
            if (enableSpatialAnchoring)
            {
                StartCoroutine(InitializeSpatialAnchors());
            }
        }
        
        private void ConfigurePassthrough()
        {
            // Enable passthrough on Quest 3
            if (OVRPlugin.GetSystemHeadsetType() == OVRPlugin.SystemHeadset.Meta_Quest_3)
            {
                OVRPlugin.SetInsightPassthroughEnabled(true);
                
                // Configure passthrough material properties
                if (passthroughMaterial != null)
                {
                    passthroughMaterial.SetFloat("_Opacity", passthroughOpacity);
                }
            }
        }
        
        private System.Collections.IEnumerator InitializeSpatialAnchors()
        {
            // Wait for spatial tracking to be ready
            yield return new WaitForSeconds(2.0f);
            
            // Create spatial anchors for virtual objects
            CreateSpatialAnchors();
            
            // Start anchor updates
            StartCoroutine(UpdateAnchors());
        }
        
        private void CreateSpatialAnchors()
        {
            spatialAnchors = new OVRSpatialAnchor[4];
            
            // Create anchor for patient bed
            if (patientBedAnchor != null)
            {
                spatialAnchors[0] = CreateAnchor(patientBedAnchor, "PatientBed");
            }
            
            // Create anchor for IV stand
            if (ivStandAnchor != null)
            {
                spatialAnchors[1] = CreateAnchor(ivStandAnchor, "IVStand");
            }
            
            // Create anchor for supply cart
            if (supplyCartAnchor != null)
            {
                spatialAnchors[2] = CreateAnchor(supplyCartAnchor, "SupplyCart");
            }
            
            // Create anchor for clipboard
            if (clipboardAnchor != null)
            {
                spatialAnchors[3] = CreateAnchor(clipboardAnchor, "Clipboard");
            }
            
            anchorsInitialized = true;
        }
        
        private OVRSpatialAnchor CreateAnchor(Transform targetTransform, string anchorName)
        {
            GameObject anchorObject = new GameObject($"SpatialAnchor_{anchorName}");
            anchorObject.transform.position = targetTransform.position;
            anchorObject.transform.rotation = targetTransform.rotation;
            
            OVRSpatialAnchor anchor = anchorObject.AddComponent<OVRSpatialAnchor>();
            anchor.Initialize();
            
            // Parent the virtual object to the anchor
            targetTransform.SetParent(anchorObject.transform);
            
            return anchor;
        }
        
        private System.Collections.IEnumerator UpdateAnchors()
        {
            while (anchorsInitialized)
            {
                // Update anchor positions and orientations
                for (int i = 0; i < spatialAnchors.Length; i++)
                {
                    if (spatialAnchors[i] != null)
                    {
                        UpdateAnchorTransform(spatialAnchors[i]);
                    }
                }
                
                yield return new WaitForSeconds(anchorUpdateInterval);
            }
        }
        
        private void UpdateAnchorTransform(OVRSpatialAnchor anchor)
        {
            // Update anchor transform based on spatial tracking
            if (anchor.IsCreated)
            {
                // Anchor is successfully created and tracked
                anchor.transform.position = anchor.Pose.position;
                anchor.transform.rotation = anchor.Pose.rotation;
            }
        }
        
        public void TogglePassthrough()
        {
            enablePassthrough = !enablePassthrough;
            OVRPlugin.SetInsightPassthroughEnabled(enablePassthrough);
        }
        
        public void AdjustPassthroughOpacity(float opacity)
        {
            passthroughOpacity = Mathf.Clamp01(opacity);
            if (passthroughMaterial != null)
            {
                passthroughMaterial.SetFloat("_Opacity", passthroughOpacity);
            }
        }
        
        public Vector3 GetWorldPosition(Vector3 localPosition)
        {
            if (cameraRig != null)
            {
                return cameraRig.centerEyeAnchor.TransformPoint(localPosition);
            }
            return localPosition;
        }
        
        public void PlaceVirtualObjectAtWorldPosition(GameObject virtualObject, Vector3 worldPosition)
        {
            if (virtualObject != null)
            {
                virtualObject.transform.position = worldPosition;
                
                // Create a new spatial anchor for this object
                if (enableSpatialAnchoring)
                {
                    CreateAnchor(virtualObject.transform, virtualObject.name);
                }
            }
        }
        
        private void OnDestroy()
        {
            // Clean up spatial anchors
            if (spatialAnchors != null)
            {
                foreach (var anchor in spatialAnchors)
                {
                    if (anchor != null)
                    {
                        DestroyImmediate(anchor.gameObject);
                    }
                }
            }
        }
    }
}