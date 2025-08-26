using UnityEngine;
using System.Collections.Generic;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// Simulates the vein system in the patient's arm
    /// </summary>
    public class VeinSystem : MonoBehaviour
    {
        [Header("Vein Configuration")]
        [SerializeField] private List<Vein> availableVeins;
        [SerializeField] private Material veinMaterial;
        [SerializeField] private Material highlightedVeinMaterial;
        [SerializeField] private float baseVeinVisibility = 0.3f;
        [SerializeField] private float enhancedVeinVisibility = 0.8f;
        
        [Header("Palpation Settings")]
        [SerializeField] private float palpationRadius = 0.01f;
        [SerializeField] private LayerMask palpationLayer = 1;
        
        // Vein tracking
        private Dictionary<string, Vein> veinMap;
        private bool tourniquetApplied = false;
        private Vein selectedVein = null;
        
        // Haptic feedback
        private HapticFeedbackManager hapticManager;
        
        private void Awake()
        {
            InitializeVeinSystem();
        }
        
        private void Start()
        {
            hapticManager = FindObjectOfType<HapticFeedbackManager>();
            SetupVeins();
        }
        
        private void InitializeVeinSystem()
        {
            veinMap = new Dictionary<string, Vein>();
            
            if (availableVeins == null || availableVeins.Count == 0)
            {
                GenerateDefaultVeins();
            }
            
            foreach (var vein in availableVeins)
            {
                if (vein != null)
                {
                    veinMap[vein.name] = vein;
                }
            }
        }
        
        private void GenerateDefaultVeins()
        {
            availableVeins = new List<Vein>();
            
            // Create common arm veins
            CreateVein("Cephalic Vein", new Vector3(0.02f, 0, 0.01f), VeinType.Superficial, 0.8f);
            CreateVein("Basilic Vein", new Vector3(-0.02f, 0, 0.01f), VeinType.Superficial, 0.7f);
            CreateVein("Median Cubital Vein", new Vector3(0, 0, 0.02f), VeinType.Superficial, 0.9f);
            CreateVein("Accessory Cephalic Vein", new Vector3(0.015f, 0, 0.005f), VeinType.Superficial, 0.6f);
        }
        
        private void CreateVein(string veinName, Vector3 position, VeinType type, float prominence)
        {
            GameObject veinObj = new GameObject(veinName);
            veinObj.transform.SetParent(transform);
            veinObj.transform.localPosition = position;
            
            // Add vein component
            Vein vein = veinObj.AddComponent<Vein>();
            vein.Initialize(veinName, type, prominence);
            
            // Add collider for interaction
            CapsuleCollider collider = veinObj.AddComponent<CapsuleCollider>();
            collider.radius = 0.002f; // 2mm radius
            collider.height = 0.05f;   // 5cm length
            collider.isTrigger = true;
            
            // Add visual representation
            CreateVeinVisual(veinObj, vein);
            
            availableVeins.Add(vein);
        }
        
        private void CreateVeinVisual(GameObject veinObj, Vein vein)
        {
            // Create cylinder for vein visualization
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.transform.SetParent(veinObj.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0, 0, 90); // Horizontal orientation
            visual.transform.localScale = new Vector3(0.002f, 0.025f, 0.002f); // 2mm diameter, 5cm length
            
            // Setup material
            Renderer renderer = visual.GetComponent<Renderer>();
            if (renderer != null && veinMaterial != null)
            {
                renderer.material = veinMaterial;
                Color veinColor = veinMaterial.color;
                veinColor.a = baseVeinVisibility * vein.GetProminence();
                renderer.material.color = veinColor;
            }
            
            // Remove collider from visual (we use the parent's collider)
            Destroy(visual.GetComponent<Collider>());
            
            vein.SetVisualRenderer(renderer);
        }
        
        private void SetupVeins()
        {
            foreach (var vein in availableVeins)
            {
                if (vein != null)
                {
                    vein.SetVisible(false); // Initially not visible without tourniquet
                }
            }
        }
        
        private void Update()
        {
            CheckForPalpation();
        }
        
        private void CheckForPalpation()
        {
            var handTrackingManager = FindObjectOfType<HandTrackingManager>();
            if (handTrackingManager == null) return;
            
            // Check both hands for palpation
            CheckHandPalpation(HandTrackingManager.HandSide.Left, handTrackingManager);
            CheckHandPalpation(HandTrackingManager.HandSide.Right, handTrackingManager);
        }
        
        private void CheckHandPalpation(HandTrackingManager.HandSide handSide, HandTrackingManager handManager)
        {
            if (!handManager.IsHandTracked(handSide)) return;
            
            Vector3 fingerPos = handManager.GetFingerTipPosition(handSide, UnityEngine.XR.Hands.XRHandJointID.IndexTip);
            
            // Check if finger is near any vein
            foreach (var vein in availableVeins)
            {
                if (vein == null) continue;
                
                float distance = Vector3.Distance(fingerPos, vein.transform.position);
                if (distance <= palpationRadius)
                {
                    OnVeinPalpated(vein, handSide);
                }
            }
        }
        
        private void OnVeinPalpated(Vein vein, HandTrackingManager.HandSide handSide)
        {
            if (!tourniquetApplied)
            {
                // Can't feel veins well without tourniquet
                if (hapticManager != null)
                {
                    hapticManager.SimulateVeinPalpation(handSide, 0.1f);
                }
                return;
            }
            
            // Provide haptic feedback based on vein prominence
            if (hapticManager != null)
            {
                hapticManager.SimulateVeinPalpation(handSide, vein.GetProminence());
            }
            
            // Highlight the vein
            HighlightVein(vein);
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback($"Palpating {vein.GetVeinName()}", FeedbackType.Info);
            }
        }
        
        private void HighlightVein(Vein vein)
        {
            // Remove highlight from previously selected vein
            if (selectedVein != null && selectedVein != vein)
            {
                selectedVein.SetHighlighted(false);
            }
            
            selectedVein = vein;
            vein.SetHighlighted(true);
        }
        
        public void SetVisibility(bool visible)
        {
            tourniquetApplied = visible;
            
            foreach (var vein in availableVeins)
            {
                if (vein != null)
                {
                    float visibility = visible ? enhancedVeinVisibility : baseVeinVisibility;
                    vein.SetVisibility(visibility);
                }
            }
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null && visible)
            {
                trainingManager.ProvideFeedback("Veins are now more visible. You can palpate them to find the best insertion site.", FeedbackType.Info);
            }
        }
        
        public Vein GetBestVeinForInsertion()
        {
            Vein bestVein = null;
            float highestScore = 0f;
            
            foreach (var vein in availableVeins)
            {
                if (vein == null) continue;
                
                float score = CalculateVeinScore(vein);
                if (score > highestScore)
                {
                    highestScore = score;
                    bestVein = vein;
                }
            }
            
            return bestVein;
        }
        
        private float CalculateVeinScore(Vein vein)
        {
            float score = vein.GetProminence();
            
            // Prefer superficial veins
            if (vein.GetVeinType() == VeinType.Superficial)
            {
                score += 0.2f;
            }
            
            // Bonus for commonly used veins
            if (vein.GetVeinName().Contains("Median Cubital"))
            {
                score += 0.3f; // Preferred vein for IV insertion
            }
            else if (vein.GetVeinName().Contains("Cephalic"))
            {
                score += 0.1f;
            }
            
            return score;
        }
        
        public List<Vein> GetVisibleVeins()
        {
            List<Vein> visibleVeins = new List<Vein>();
            
            foreach (var vein in availableVeins)
            {
                if (vein != null && vein.IsVisible())
                {
                    visibleVeins.Add(vein);
                }
            }
            
            return visibleVeins;
        }
        
        public Vein GetVeinByName(string veinName)
        {
            return veinMap.ContainsKey(veinName) ? veinMap[veinName] : null;
        }
        
        public Vein GetSelectedVein()
        {
            return selectedVein;
        }
        
        public bool IsTourniquetApplied()
        {
            return tourniquetApplied;
        }
        
        public void ResetVeinSystem()
        {
            tourniquetApplied = false;
            selectedVein = null;
            
            foreach (var vein in availableVeins)
            {
                if (vein != null)
                {
                    vein.SetHighlighted(false);
                    vein.SetVisible(false);
                }
            }
        }
    }
    
    /// <summary>
    /// Individual vein component
    /// </summary>
    public class Vein : MonoBehaviour
    {
        private string veinName;
        private VeinType veinType;
        private float prominence; // 0-1 scale
        private bool isVisible = false;
        private bool isHighlighted = false;
        private Renderer veinRenderer;
        
        public void Initialize(string name, VeinType type, float prom)
        {
            veinName = name;
            veinType = type;
            prominence = Mathf.Clamp01(prom);
        }
        
        public void SetVisualRenderer(Renderer renderer)
        {
            veinRenderer = renderer;
        }
        
        public void SetVisible(bool visible)
        {
            isVisible = visible;
            
            if (veinRenderer != null)
            {
                Color color = veinRenderer.material.color;
                color.a = visible ? prominence * 0.8f : 0.1f;
                veinRenderer.material.color = color;
            }
        }
        
        public void SetVisibility(float visibility)
        {
            if (veinRenderer != null)
            {
                Color color = veinRenderer.material.color;
                color.a = visibility * prominence;
                veinRenderer.material.color = color;
            }
            
            isVisible = visibility > 0.2f;
        }
        
        public void SetHighlighted(bool highlighted)
        {
            isHighlighted = highlighted;
            
            if (veinRenderer != null)
            {
                Color color = highlighted ? Color.cyan : Color.blue;
                color.a = veinRenderer.material.color.a;
                veinRenderer.material.color = color;
            }
        }
        
        public string GetVeinName() => veinName;
        public VeinType GetVeinType() => veinType;
        public float GetProminence() => prominence;
        public bool IsVisible() => isVisible;
        public bool IsHighlighted() => isHighlighted;
    }
    
    public enum VeinType
    {
        Superficial,
        Deep,
        Arteriole
    }
}