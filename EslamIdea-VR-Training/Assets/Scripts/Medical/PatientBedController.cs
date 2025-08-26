using UnityEngine;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// Controls the virtual patient bed in Mixed Reality
    /// </summary>
    public class PatientBedController : InteractableObject
    {
        [Header("Patient Bed Settings")]
        [SerializeField] private Transform patientPosition;
        [SerializeField] private GameObject virtualPatient;
        [SerializeField] private Animator patientAnimator;
        
        [Header("Bed Configuration")]
        [SerializeField] private Transform headPosition;
        [SerializeField] private Transform armPosition;
        [SerializeField] private bool isOccupied = true;
        
        // Patient data
        private AIPatientController aiPatient;
        private bool patientSpawned = false;
        
        protected override void Start()
        {
            base.Start();
            SetupPatientBed();
        }
        
        private void SetupPatientBed()
        {
            if (isOccupied && !patientSpawned)
            {
                SpawnVirtualPatient();
            }
        }
        
        private void SpawnVirtualPatient()
        {
            if (virtualPatient != null && patientPosition != null)
            {
                GameObject patient = Instantiate(virtualPatient, patientPosition.position, patientPosition.rotation);
                patient.transform.SetParent(transform);
                
                aiPatient = patient.GetComponent<AIPatientController>();
                if (aiPatient == null)
                {
                    aiPatient = patient.AddComponent<AIPatientController>();
                }
                
                patientAnimator = patient.GetComponent<Animator>();
                patientSpawned = true;
                
                Debug.Log("Virtual patient spawned on bed");
            }
        }
        
        public override void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            // Patient bed should not be grabbable once placed
            OnIncorrectUsage("The patient bed should not be moved during the procedure");
        }
        
        public Vector3 GetPatientHeadPosition()
        {
            return headPosition != null ? headPosition.position : transform.position;
        }
        
        public Vector3 GetPatientArmPosition()
        {
            return armPosition != null ? armPosition.position : transform.position;
        }
        
        public AIPatientController GetPatient()
        {
            return aiPatient;
        }
        
        public bool IsPatientReady()
        {
            return patientSpawned && aiPatient != null;
        }
        
        public void SetPatientPosition(Vector3 position)
        {
            if (patientAnimator != null)
            {
                patientAnimator.SetTrigger("AdjustPosition");
            }
        }
        
        public void PreparePatientForProcedure()
        {
            if (patientAnimator != null)
            {
                patientAnimator.SetTrigger("PrepareForIV");
            }
            
            if (aiPatient != null)
            {
                aiPatient.OnProcedureStarted();
            }
        }
    }
}