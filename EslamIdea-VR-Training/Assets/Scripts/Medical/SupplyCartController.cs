using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// Controls the medical supply cart with interactive supplies
    /// </summary>
    public class SupplyCartController : InteractableObject
    {
        [Header("Supply Cart Configuration")]
        [SerializeField] private Transform[] supplyPositions;
        [SerializeField] private Transform sterileWorkspace;
        [SerializeField] private Transform sharpsContainer;
        
        [Header("Medical Supplies")]
        [SerializeField] private List<MedicalSupply> availableSupplies;
        [SerializeField] private List<SupplyType> requiredSupplies;
        
        [Header("Audio Feedback")]
        [SerializeField] private AudioClip supplySelectedSound;
        [SerializeField] private AudioClip incorrectSupplySound;
        [SerializeField] private AudioClip sterileBreachSound;
        
        // Supply tracking
        private List<SupplyType> collectedSupplies;
        private Dictionary<SupplyType, GameObject> supplyObjects;
        private bool sterileFieldSetup = false;
        
        [System.Serializable]
        public class MedicalSupply
        {
            public SupplyType type;
            public GameObject prefab;
            public string displayName;
            public bool isRequired;
            public bool isSterile;
            public int quantity;
        }
        
        public enum SupplyType
        {
            IVCatheter18G,
            IVCatheter20G,
            IVCatheter22G,
            AlcoholSwabs,
            MedicalTape,
            Tourniquet,
            Gauze,
            SterileGloves,
            Bandages,
            Saline,
            SharpsContainer,
            SterileTray
        }
        
        protected override void Start()
        {
            base.Start();
            InitializeSupplyCart();
        }
        
        private void InitializeSupplyCart()
        {
            collectedSupplies = new List<SupplyType>();
            supplyObjects = new Dictionary<SupplyType, GameObject>();
            
            // Setup required supplies for IV insertion
            requiredSupplies = new List<SupplyType>
            {
                SupplyType.IVCatheter20G,  // Appropriate size for most adults
                SupplyType.AlcoholSwabs,
                SupplyType.MedicalTape,
                SupplyType.Tourniquet,
                SupplyType.Gauze,
                SupplyType.SterileTray
            };
            
            SpawnSupplies();
        }
        
        private void SpawnSupplies()
        {
            for (int i = 0; i < availableSupplies.Count && i < supplyPositions.Length; i++)
            {
                var supply = availableSupplies[i];
                Vector3 spawnPosition = supplyPositions[i].position;
                
                GameObject supplyObj = Instantiate(supply.prefab, spawnPosition, supplyPositions[i].rotation);
                supplyObj.transform.SetParent(transform);
                
                // Add supply interaction component
                SupplyItem supplyItem = supplyObj.GetComponent<SupplyItem>();
                if (supplyItem == null)
                {
                    supplyItem = supplyObj.AddComponent<SupplyItem>();
                }
                
                supplyItem.Initialize(supply.type, supply.displayName, supply.isRequired, supply.isSterile, this);
                supplyObjects[supply.type] = supplyObj;
            }
        }
        
        public void OnSupplySelected(SupplyType supplyType, bool isCorrect)
        {
            if (isCorrect)
            {
                collectedSupplies.Add(supplyType);
                PlayAudioClip(supplySelectedSound);
                
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback($"Correct! {GetSupplyDisplayName(supplyType)} selected.", FeedbackType.Success);
                }
                
                if (performanceTracker != null)
                {
                    performanceTracker.RecordCorrectAction($"Selected {supplyType}", TrainingManager.TrainingModule.PreProcedure);
                }
            }
            else
            {
                PlayAudioClip(incorrectSupplySound);
                
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback($"Incorrect choice. {GetIncorrectSupplyFeedback(supplyType)}", FeedbackType.Error);
                }
                
                if (performanceTracker != null)
                {
                    performanceTracker.RecordError($"Selected incorrect supply: {supplyType}", TrainingManager.TrainingModule.PreProcedure);
                }
            }
            
            CheckSupplyCompleteness();
        }
        
        private void CheckSupplyCompleteness()
        {
            bool allRequiredCollected = requiredSupplies.All(required => collectedSupplies.Contains(required));
            
            if (allRequiredCollected && !sterileFieldSetup)
            {
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("All required supplies collected! Now set up the sterile field.", FeedbackType.Success);
                }
            }
        }
        
        public void SetupSterileField()
        {
            if (!HasAllRequiredSupplies())
            {
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("Please collect all required supplies first.", FeedbackType.Warning);
                }
                return;
            }
            
            sterileFieldSetup = true;
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Sterile field setup completed!", FeedbackType.Success);
            }
            
            if (performanceTracker != null)
            {
                performanceTracker.RecordCorrectAction("Sterile field setup", TrainingManager.TrainingModule.PreProcedure);
            }
            
            // Arrange supplies on sterile workspace
            ArrangeSuppliesOnSterileField();
        }
        
        private void ArrangeSuppliesOnSterileField()
        {
            if (sterileWorkspace == null) return;
            
            float spacing = 0.1f;
            Vector3 basePosition = sterileWorkspace.position;
            
            for (int i = 0; i < collectedSupplies.Count; i++)
            {
                var supplyType = collectedSupplies[i];
                if (supplyObjects.ContainsKey(supplyType))
                {
                    Vector3 targetPosition = basePosition + new Vector3(i * spacing, 0, 0);
                    StartCoroutine(MoveSupplyToPosition(supplyObjects[supplyType], targetPosition));
                }
            }
        }
        
        private System.Collections.IEnumerator MoveSupplyToPosition(GameObject supply, Vector3 targetPosition)
        {
            Vector3 startPosition = supply.transform.position;
            float duration = 1f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                supply.transform.position = Vector3.Lerp(startPosition, targetPosition, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            supply.transform.position = targetPosition;
        }
        
        public bool ValidateSupplyChoice(SupplyType selectedSupply)
        {
            // Validation logic for supply selection
            switch (selectedSupply)
            {
                case SupplyType.IVCatheter18G:
                    return false; // Too large for routine IV
                case SupplyType.IVCatheter22G:
                    return false; // Too small for adult patient
                case SupplyType.IVCatheter20G:
                    return true; // Correct size for adult IV
                case SupplyType.AlcoholSwabs:
                case SupplyType.MedicalTape:
                case SupplyType.Tourniquet:
                case SupplyType.Gauze:
                case SupplyType.SterileTray:
                    return requiredSupplies.Contains(selectedSupply);
                default:
                    return false;
            }
        }
        
        private string GetSupplyDisplayName(SupplyType supply)
        {
            var supplyData = availableSupplies.FirstOrDefault(s => s.type == supply);
            return supplyData?.displayName ?? supply.ToString();
        }
        
        private string GetIncorrectSupplyFeedback(SupplyType supply)
        {
            switch (supply)
            {
                case SupplyType.IVCatheter18G:
                    return "18G catheter is too large for routine IV insertion.";
                case SupplyType.IVCatheter22G:
                    return "22G catheter is too small for an adult patient.";
                default:
                    return "This item is not needed for the IV insertion procedure.";
            }
        }
        
        public List<SupplyType> GetCollectedSupplies()
        {
            return new List<SupplyType>(collectedSupplies);
        }
        
        public List<SupplyType> GetRequiredSupplies()
        {
            return new List<SupplyType>(requiredSupplies);
        }
        
        public bool HasAllRequiredSupplies()
        {
            return requiredSupplies.All(required => collectedSupplies.Contains(required));
        }
        
        public bool IsSterileFieldSetup()
        {
            return sterileFieldSetup;
        }
        
        public void ResetSupplies()
        {
            collectedSupplies.Clear();
            sterileFieldSetup = false;
            
            // Reset supply positions
            for (int i = 0; i < availableSupplies.Count && i < supplyPositions.Length; i++)
            {
                var supply = availableSupplies[i];
                if (supplyObjects.ContainsKey(supply.type))
                {
                    supplyObjects[supply.type].transform.position = supplyPositions[i].position;
                    supplyObjects[supply.type].transform.rotation = supplyPositions[i].rotation;
                }
            }
        }
        
        public GameObject GetSupplyObject(SupplyType supplyType)
        {
            return supplyObjects.ContainsKey(supplyType) ? supplyObjects[supplyType] : null;
        }
    }
    
    /// <summary>
    /// Individual supply item component
    /// </summary>
    public class SupplyItem : InteractableObject
    {
        private SupplyCartController.SupplyType supplyType;
        private string displayName;
        private bool isRequired;
        private bool isSterile;
        private SupplyCartController parentCart;
        
        public void Initialize(SupplyCartController.SupplyType type, string name, bool required, bool sterile, SupplyCartController cart)
        {
            supplyType = type;
            displayName = name;
            isRequired = required;
            isSterile = sterile;
            parentCart = cart;
        }
        
        public override void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            base.OnGrabbed(handSide);
            
            if (parentCart != null)
            {
                bool isCorrectChoice = parentCart.ValidateSupplyChoice(supplyType);
                parentCart.OnSupplySelected(supplyType, isCorrectChoice);
            }
        }
        
        public SupplyCartController.SupplyType GetSupplyType()
        {
            return supplyType;
        }
        
        public bool IsRequired()
        {
            return isRequired;
        }
        
        public bool IsSterile()
        {
            return isSterile;
        }
    }
}