using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;

namespace EslamIdea.Core
{
    public class MixedRealityManager : MonoBehaviour
    {
        [Header("Mixed Reality Settings")]
        public bool enableMixedReality = true;
        public bool enablePassthrough = true;
        public float virtualObjectOpacity = 0.8f;
        
        [Header("Environment Anchoring")]
        public Transform environmentAnchor;
        public List<Transform> virtualObjects = new List<Transform>();
        public LayerMask realWorldLayerMask = -1;
        
        [Header("Spatial Mapping")]
        public bool enableSpatialMapping = true;
        public float mappingRadius = 5.0f;
        public int maxMeshVertices = 10000;
        
        [Header("Performance")]
        public bool enableOcclusionCulling = true;
        public bool enableDynamicLOD = true;
        public int targetFPS = 90;
        
        private Camera xrCamera;
        private bool isInitialized = false;
        private List<GameObject> spatialMeshes = new List<GameObject>();
        
        private void Start()
        {
            InitializeMixedReality();
        }
        
        private void InitializeMixedReality()
        {
            // Find XR camera
            xrCamera = Camera.main;
            if (xrCamera == null)
            {
                xrCamera = FindObjectOfType<Camera>();
            }
            
            if (xrCamera == null)
            {
                Debug.LogError("No camera found for Mixed Reality setup");
                return;
            }
            
            // Configure camera for MR
            ConfigureCameraForMR();
            
            // Setup environment anchoring
            SetupEnvironmentAnchoring();
            
            // Initialize spatial mapping if enabled
            if (enableSpatialMapping)
            {
                InitializeSpatialMapping();
            }
            
            isInitialized = true;
            Debug.Log("Mixed Reality initialized successfully");
        }
        
        private void ConfigureCameraForMR()
        {
            // Set camera background to transparent for passthrough
            if (enablePassthrough)
            {
                xrCamera.clearFlags = CameraClearFlags.SolidColor;
                xrCamera.backgroundColor = Color.clear;
            }
            
            // Configure near and far clipping planes for MR
            xrCamera.nearClipPlane = 0.01f;
            xrCamera.farClipPlane = 1000.0f;
            
            // Enable depth testing for proper occlusion
            if (enableOcclusionCulling)
            {
                xrCamera.depthTextureMode = DepthTextureMode.Depth;
            }
        }
        
        private void SetupEnvironmentAnchoring()
        {
            if (environmentAnchor == null)
            {
                // Create default environment anchor at camera position
                GameObject anchor = new GameObject("EnvironmentAnchor");
                anchor.transform.position = xrCamera.transform.position;
                anchor.transform.rotation = xrCamera.transform.rotation;
                environmentAnchor = anchor.transform;
            }
            
            // Parent virtual objects to environment anchor
            foreach (Transform obj in virtualObjects)
            {
                if (obj != null)
                {
                    obj.SetParent(environmentAnchor);
                }
            }
        }
        
        private void InitializeSpatialMapping()
        {
            // Create spatial mapping mesh
            CreateSpatialMappingMesh();
            
            // Setup mesh colliders for real-world interaction
            SetupMeshColliders();
        }
        
        private void CreateSpatialMappingMesh()
        {
            // Create a simple spatial mapping mesh around the player
            GameObject spatialMesh = new GameObject("SpatialMappingMesh");
            spatialMesh.transform.SetParent(environmentAnchor);
            
            MeshFilter meshFilter = spatialMesh.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = spatialMesh.AddComponent<MeshRenderer>();
            MeshCollider meshCollider = spatialMesh.AddComponent<MeshCollider>();
            
            // Generate a simple mesh representing the real-world environment
            Mesh mesh = GenerateEnvironmentMesh();
            meshFilter.mesh = mesh;
            meshCollider.sharedMesh = mesh;
            
            // Set material for spatial mapping
            Material spatialMaterial = CreateSpatialMappingMaterial();
            meshRenderer.material = spatialMaterial;
            
            spatialMeshes.Add(spatialMesh);
        }
        
        private Mesh GenerateEnvironmentMesh()
        {
            Mesh mesh = new Mesh();
            
            // Create a simple floor and walls mesh
            Vector3[] vertices = new Vector3[]
            {
                // Floor
                new Vector3(-mappingRadius, 0, -mappingRadius),
                new Vector3(mappingRadius, 0, -mappingRadius),
                new Vector3(mappingRadius, 0, mappingRadius),
                new Vector3(-mappingRadius, 0, mappingRadius),
                
                // Wall 1
                new Vector3(-mappingRadius, 0, -mappingRadius),
                new Vector3(-mappingRadius, 3, -mappingRadius),
                new Vector3(mappingRadius, 3, -mappingRadius),
                new Vector3(mappingRadius, 0, -mappingRadius),
                
                // Wall 2
                new Vector3(-mappingRadius, 0, -mappingRadius),
                new Vector3(-mappingRadius, 3, -mappingRadius),
                new Vector3(-mappingRadius, 3, mappingRadius),
                new Vector3(-mappingRadius, 0, mappingRadius)
            };
            
            int[] triangles = new int[]
            {
                // Floor
                0, 2, 1, 0, 3, 2,
                // Wall 1
                4, 6, 5, 4, 7, 6,
                // Wall 2
                8, 10, 9, 8, 11, 10
            };
            
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            
            return mesh;
        }
        
        private Material CreateSpatialMappingMaterial()
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            material.SetFloat("_Metallic", 0.0f);
            material.SetFloat("_Smoothness", 0.1f);
            
            return material;
        }
        
        private void SetupMeshColliders()
        {
            // Add colliders to spatial meshes for real-world interaction
            foreach (GameObject mesh in spatialMeshes)
            {
                if (mesh.GetComponent<MeshCollider>() == null)
                {
                    mesh.AddComponent<MeshCollider>();
                }
            }
        }
        
        public void AddVirtualObject(Transform virtualObject)
        {
            if (virtualObject != null && !virtualObjects.Contains(virtualObject))
            {
                virtualObjects.Add(virtualObject);
                virtualObject.SetParent(environmentAnchor);
                
                // Set opacity for MR blending
                SetObjectOpacity(virtualObject, virtualObjectOpacity);
            }
        }
        
        public void RemoveVirtualObject(Transform virtualObject)
        {
            if (virtualObjects.Contains(virtualObject))
            {
                virtualObjects.Remove(virtualObject);
                virtualObject.SetParent(null);
            }
        }
        
        private void SetObjectOpacity(Transform obj, float opacity)
        {
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material material = renderer.material;
                Color color = material.color;
                color.a = opacity;
                material.color = color;
                
                // Enable transparency
                if (opacity < 1.0f)
                {
                    material.SetFloat("_Surface", 1); // Transparent
                    material.SetFloat("_Blend", 0); // Alpha
                    material.renderQueue = 3000; // Transparent queue
                }
            }
        }
        
        public void UpdateEnvironmentAnchor(Vector3 position, Quaternion rotation)
        {
            if (environmentAnchor != null)
            {
                environmentAnchor.position = position;
                environmentAnchor.rotation = rotation;
            }
        }
        
        public void TogglePassthrough(bool enabled)
        {
            enablePassthrough = enabled;
            
            if (xrCamera != null)
            {
                if (enabled)
                {
                    xrCamera.clearFlags = CameraClearFlags.SolidColor;
                    xrCamera.backgroundColor = Color.clear;
                }
                else
                {
                    xrCamera.clearFlags = CameraClearFlags.Skybox;
                }
            }
        }
        
        public void SetVirtualObjectOpacity(float opacity)
        {
            virtualObjectOpacity = Mathf.Clamp01(opacity);
            
            foreach (Transform obj in virtualObjects)
            {
                SetObjectOpacity(obj, virtualObjectOpacity);
            }
        }
        
        public bool IsMixedRealityEnabled()
        {
            return enableMixedReality && isInitialized;
        }
        
        public Transform GetEnvironmentAnchor()
        {
            return environmentAnchor;
        }
        
        private void Update()
        {
            // Update spatial mapping if enabled
            if (enableSpatialMapping && isInitialized)
            {
                UpdateSpatialMapping();
            }
            
            // Maintain target FPS
            if (Application.targetFrameRate != targetFPS)
            {
                Application.targetFrameRate = targetFPS;
            }
        }
        
        private void UpdateSpatialMapping()
        {
            // Update spatial mapping based on camera movement
            if (xrCamera != null && environmentAnchor != null)
            {
                // Simple follow camera for environment anchor
                Vector3 targetPosition = xrCamera.transform.position;
                targetPosition.y = 0; // Keep anchor at ground level
                
                environmentAnchor.position = Vector3.Lerp(environmentAnchor.position, targetPosition, Time.deltaTime * 2.0f);
            }
        }
        
        private void OnDestroy()
        {
            // Clean up spatial meshes
            foreach (GameObject mesh in spatialMeshes)
            {
                if (mesh != null)
                {
                    DestroyImmediate(mesh);
                }
            }
            spatialMeshes.Clear();
        }
    }
}