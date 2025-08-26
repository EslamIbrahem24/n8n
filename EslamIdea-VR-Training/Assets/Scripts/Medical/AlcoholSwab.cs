using UnityEngine;
using System.Collections;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// Alcohol swab for cleaning insertion site
    /// </summary>
    public class AlcoholSwab : InteractableObject
    {
        [Header("Swab Configuration")]
        [SerializeField] private Transform swabTip;
        [SerializeField] private float cleaningRadius = 0.02f; // 2cm radius
        [SerializeField] private float requiredCleaningTime = 3f; // 3 seconds
        [SerializeField] private int requiredCircularMotions = 3;
        
        [Header("Visual Effects")]
        [SerializeField] private ParticleSystem cleaningParticles;
        [SerializeField] private GameObject cleaningIndicator;
        [SerializeField] private Material wetMaterial;
        [SerializeField] private Material driedMaterial;
        
        [Header("Audio")]
        [SerializeField] private AudioClip openPackageSound;
        [SerializeField] private AudioClip cleaningSound;
        [SerializeField] private AudioClip completionSound;
        
        // Cleaning state
        private bool isPackageOpen = false;
        private bool isWet = true;
        private bool isCleaningActive = false;
        private bool cleaningCompleted = false;
        private float cleaningStartTime;
        private float totalCleaningTime = 0f;
        private int circularMotionsCompleted = 0;
        
        // Cleaning tracking
        private Vector3 lastPosition;
        private Vector3 cleaningCenter;
        private float cleaningDistance = 0f;
        private bool isCircularMotion = false;
        private float currentAngle = 0f;
        private float lastAngle = 0f;
        
        // Components
        private Modules.IVInsertionModule ivModule;
        private Transform insertionSite;
        
        public void Initialize(Modules.IVInsertionModule module)
        {
            ivModule = module;
            
            if (ivModule != null)
            {
                insertionSite = ivModule.GetInsertionSite();
            }
            
            SetupSwab();
        }
        
        private void SetupSwab()
        {
            // Initially packaged
            isPackageOpen = false;
            
            if (cleaningIndicator != null)
                cleaningIndicator.SetActive(false);
            
            if (cleaningParticles != null)
                cleaningParticles.Stop();
            
            lastPosition = transform.position;
        }
        
        protected override void Update()
        {
            base.Update();
            
            if (isGrabbed)
            {
                if (!isPackageOpen)
                {
                    CheckForPackageOpening();
                }
                else if (isWet && !cleaningCompleted)
                {
                    CheckForCleaning();
                    UpdateCleaningProgress();
                }
            }
        }
        
        private void CheckForPackageOpening()
        {
            // Simulate package opening with a quick gesture
            Vector3 currentVelocity = (transform.position - lastPosition) / Time.deltaTime;
            
            if (currentVelocity.magnitude > 2f) // Quick movement to "tear" package
            {
                OpenPackage();
            }
            
            lastPosition = transform.position;
        }
        
        private void OpenPackage()
        {
            isPackageOpen = true;
            isWet = true;
            
            // Audio feedback
            PlayAudioClip(openPackageSound);
            
            // Visual feedback
            UpdateSwabMaterial(wetMaterial);
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Alcohol swab opened. Clean the insertion site in circular motions.", FeedbackType.Info);
            }
        }
        
        private void CheckForCleaning()
        {
            if (insertionSite == null || swabTip == null) return;
            
            float distanceToSite = Vector3.Distance(swabTip.position, insertionSite.position);
            
            if (distanceToSite <= cleaningRadius)
            {
                if (!isCleaningActive)
                {
                    StartCleaning();
                }
            }
            else
            {
                if (isCleaningActive)
                {
                    StopCleaning();
                }
            }
        }
        
        private void StartCleaning()
        {
            isCleaningActive = true;
            cleaningStartTime = Time.time;
            cleaningCenter = insertionSite.position;
            
            // Visual effects
            if (cleaningParticles != null)
            {
                cleaningParticles.transform.position = swabTip.position;
                cleaningParticles.Play();
            }
            
            if (cleaningIndicator != null)
            {
                cleaningIndicator.SetActive(true);
                cleaningIndicator.transform.position = insertionSite.position;
            }
            
            // Audio feedback
            PlayAudioClip(cleaningSound);
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Cleaning insertion site... Continue circular motions.", FeedbackType.Info);
            }
        }
        
        private void StopCleaning()
        {
            isCleaningActive = false;
            
            // Visual effects
            if (cleaningParticles != null)
            {
                cleaningParticles.Stop();
            }
            
            // Check if we moved away too early
            if (totalCleaningTime < requiredCleaningTime)
            {
                var trainingManager = FindObjectOfType<TrainingManager>();
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("Continue cleaning for at least 30 seconds.", FeedbackType.Warning);
                }
            }
        }
        
        private void UpdateCleaningProgress()
        {
            if (!isCleaningActive) return;
            
            totalCleaningTime += Time.deltaTime;
            
            // Track circular motion
            TrackCircularMotion();
            
            // Update particle position
            if (cleaningParticles != null)
            {
                cleaningParticles.transform.position = swabTip.position;
            }
            
            // Check for completion
            if (totalCleaningTime >= requiredCleaningTime && circularMotionsCompleted >= requiredCircularMotions)
            {
                CompleteCleaning();
            }
            
            // Haptic feedback during cleaning
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null && GetGrabbingHand().HasValue)
            {
                hapticManager.TriggerHaptic(GetGrabbingHand().Value, 0.2f, 0.1f);
            }
        }
        
        private void TrackCircularMotion()
        {
            Vector3 currentPos = swabTip.position;
            Vector3 directionFromCenter = (currentPos - cleaningCenter).normalized;
            
            // Calculate angle from center
            float angle = Mathf.Atan2(directionFromCenter.z, directionFromCenter.x) * Mathf.Rad2Deg;
            
            // Normalize angle to 0-360
            if (angle < 0) angle += 360f;
            
            // Check for circular motion
            float angleDifference = Mathf.DeltaAngle(lastAngle, angle);
            
            if (Mathf.Abs(angleDifference) > 5f && Mathf.Abs(angleDifference) < 180f)
            {
                currentAngle += Mathf.Abs(angleDifference);
                
                // Complete circle detected
                if (currentAngle >= 360f)
                {
                    circularMotionsCompleted++;
                    currentAngle = 0f;
                    
                    var trainingManager = FindObjectOfType<TrainingManager>();
                    if (trainingManager != null)
                    {
                        trainingManager.ProvideFeedback($"Circular motion {circularMotionsCompleted}/{requiredCircularMotions} completed", FeedbackType.Success);
                    }
                }
            }
            
            lastAngle = angle;
        }
        
        private void CompleteCleaning()
        {
            if (cleaningCompleted) return;
            
            cleaningCompleted = true;
            isWet = false; // Swab dries out
            
            // Visual effects
            if (cleaningParticles != null)
            {
                cleaningParticles.Stop();
            }
            
            if (cleaningIndicator != null)
            {
                cleaningIndicator.SetActive(false);
            }
            
            UpdateSwabMaterial(driedMaterial);
            
            // Audio feedback
            PlayAudioClip(completionSound);
            
            // Haptic feedback
            var hapticManager = FindObjectOfType<HapticFeedbackManager>();
            if (hapticManager != null && GetGrabbingHand().HasValue)
            {
                hapticManager.TriggerSuccessFeedback();
            }
            
            var trainingManager = FindObjectOfType<TrainingManager>();
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Insertion site cleaned successfully! You may now proceed with IV insertion.", FeedbackType.Success);
            }
            
            // Notify IV module
            if (ivModule != null)
            {
                ivModule.OnSiteCleaned(true);
            }
            
            // Clean area is now sterile
            CreateSterileField();
        }
        
        private void CreateSterileField()
        {
            // Create visual indicator of sterile field around insertion site
            if (insertionSite != null)
            {
                GameObject sterileField = new GameObject("Sterile Field");
                sterileField.transform.position = insertionSite.position;
                
                // Add visual indicator (subtle glow or outline)
                var renderer = sterileField.AddComponent<MeshRenderer>();
                var filter = sterileField.AddComponent<MeshFilter>();
                
                // Create circle mesh for sterile field
                filter.mesh = CreateCircleMesh(cleaningRadius * 1.2f);
                
                Material sterileMaterial = new Material(Shader.Find("Standard"));
                sterileMaterial.color = new Color(0.8f, 1f, 0.8f, 0.3f); // Light green, transparent
                sterileMaterial.SetFloat("_Mode", 3); // Transparent mode
                renderer.material = sterileMaterial;
                
                // Auto-destroy after some time
                Destroy(sterileField, 30f);
            }
        }
        
        private Mesh CreateCircleMesh(float radius)
        {
            Mesh mesh = new Mesh();
            int segments = 32;
            
            Vector3[] vertices = new Vector3[segments + 1];
            int[] triangles = new int[segments * 3];
            
            vertices[0] = Vector3.zero; // Center
            
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % segments + 1;
            }
            
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            
            return mesh;
        }
        
        private void UpdateSwabMaterial(Material material)
        {
            if (objectRenderer != null && material != null)
            {
                objectRenderer.material = material;
            }
        }
        
        public bool IsCleaningComplete()
        {
            return cleaningCompleted;
        }
        
        public bool IsPackageOpen()
        {
            return isPackageOpen;
        }
        
        public bool IsWet()
        {
            return isWet;
        }
        
        public float GetCleaningProgress()
        {
            if (!isCleaningActive) return cleaningCompleted ? 1f : 0f;
            
            float timeProgress = totalCleaningTime / requiredCleaningTime;
            float motionProgress = (float)circularMotionsCompleted / requiredCircularMotions;
            
            return Mathf.Min(timeProgress, motionProgress);
        }
        
        public int GetCircularMotionsCompleted()
        {
            return circularMotionsCompleted;
        }
        
        public float GetTotalCleaningTime()
        {
            return totalCleaningTime;
        }
        
        public override void OnIncorrectUsage(string reason)
        {
            base.OnIncorrectUsage(reason);
            
            if (reason.Contains("contaminated"))
            {
                // Reset cleaning progress if contaminated
                cleaningCompleted = false;
                totalCleaningTime = 0f;
                circularMotionsCompleted = 0;
                
                var trainingManager = FindObjectOfType<TrainingManager>();
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("Swab contaminated! Use a new swab.", FeedbackType.Error);
                }
            }
        }
    }
}