using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace EslamIdea.VRTraining.Medical
{
    /// <summary>
    /// Controls the patient chart with randomized medical information
    /// </summary>
    public class PatientChartController : InteractableObject
    {
        [Header("Chart Display")]
        [SerializeField] private Canvas chartCanvas;
        [SerializeField] private TextMeshProUGUI patientNameText;
        [SerializeField] private TextMeshProUGUI patientDOBText;
        [SerializeField] private TextMeshProUGUI patientIDText;
        [SerializeField] private TextMeshProUGUI medicalHistoryText;
        [SerializeField] private TextMeshProUGUI allergiesText;
        [SerializeField] private TextMeshProUGUI doctorOrderText;
        [SerializeField] private TextMeshProUGUI medicationsText;
        
        [Header("Chart Animation")]
        [SerializeField] private Animator chartAnimator;
        [SerializeField] private float readingTime = 5f;
        
        [Header("Verification Requirements")]
        [SerializeField] private List<string> requiredVerifications;
        
        // Chart data
        private PatientData currentPatient;
        private bool hasBeenRead = false;
        private bool isCurrentlyReading = false;
        private float readingStartTime;
        private List<string> verifiedItems;
        
        [System.Serializable]
        public class PatientData
        {
            public string fullName;
            public string dateOfBirth;
            public string patientID;
            public string medicalRecord;
            public List<string> allergies;
            public List<string> currentMedications;
            public string doctorOrder;
            public string admissionDate;
            public string roomNumber;
        }
        
        protected override void Start()
        {
            base.Start();
            InitializeChart();
        }
        
        private void InitializeChart()
        {
            verifiedItems = new List<string>();
            requiredVerifications = new List<string>
            {
                "Patient Name",
                "Date of Birth", 
                "Patient ID",
                "Allergies",
                "Doctor's Order"
            };
            
            GenerateRandomPatientData();
            UpdateChartDisplay();
        }
        
        private void GenerateRandomPatientData()
        {
            // Generate realistic patient data
            string[] firstNames = { "Sarah", "Michael", "Jennifer", "David", "Lisa", "Robert", "Emily", "James", "Maria", "William" };
            string[] lastNames = { "Johnson", "Smith", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis", "Rodriguez", "Martinez" };
            
            currentPatient = new PatientData
            {
                fullName = $"{firstNames[Random.Range(0, firstNames.Length)]} {lastNames[Random.Range(0, lastNames.Length)]}",
                dateOfBirth = GenerateRandomDOB(),
                patientID = GeneratePatientID(),
                roomNumber = $"{Random.Range(100, 999)}",
                admissionDate = System.DateTime.Now.AddDays(-Random.Range(0, 5)).ToString("MM/dd/yyyy"),
                allergies = GenerateAllergies(),
                currentMedications = GenerateCurrentMedications(),
                doctorOrder = GenerateIVOrder(),
                medicalRecord = GenerateMedicalHistory()
            };
        }
        
        private string GenerateRandomDOB()
        {
            int age = Random.Range(25, 75);
            System.DateTime dob = System.DateTime.Now.AddYears(-age).AddDays(Random.Range(-365, 365));
            return dob.ToString("MM/dd/yyyy");
        }
        
        private string GeneratePatientID()
        {
            return $"MRN{Random.Range(100000, 999999)}";
        }
        
        private List<string> GenerateAllergies()
        {
            string[] possibleAllergies = { "NKDA (No Known Drug Allergies)", "Penicillin", "Latex", "Iodine", "Sulfa", "Aspirin" };
            List<string> allergies = new List<string>();
            
            // 60% chance of no allergies
            if (Random.Range(0f, 1f) < 0.6f)
            {
                allergies.Add("NKDA (No Known Drug Allergies)");
            }
            else
            {
                int numAllergies = Random.Range(1, 3);
                for (int i = 0; i < numAllergies; i++)
                {
                    string allergy = possibleAllergies[Random.Range(1, possibleAllergies.Length)];
                    if (!allergies.Contains(allergy))
                    {
                        allergies.Add(allergy);
                    }
                }
            }
            
            return allergies;
        }
        
        private List<string> GenerateCurrentMedications()
        {
            string[] possibleMeds = { "Lisinopril 10mg daily", "Metformin 500mg BID", "Atorvastatin 20mg daily", "Aspirin 81mg daily", "Levothyroxine 75mcg daily" };
            List<string> medications = new List<string>();
            
            int numMeds = Random.Range(0, 4);
            for (int i = 0; i < numMeds; i++)
            {
                string med = possibleMeds[Random.Range(0, possibleMeds.Length)];
                if (!medications.Contains(med))
                {
                    medications.Add(med);
                }
            }
            
            if (medications.Count == 0)
            {
                medications.Add("None");
            }
            
            return medications;
        }
        
        private string GenerateIVOrder()
        {
            string[] ivTypes = { "Normal Saline 1000mL", "Lactated Ringers 1000mL", "D5W 1000mL" };
            string[] rates = { "100 mL/hr", "125 mL/hr", "75 mL/hr", "150 mL/hr" };
            
            string ivType = ivTypes[Random.Range(0, ivTypes.Length)];
            string rate = rates[Random.Range(0, rates.Length)];
            
            return $"Start IV access - {ivType} at {rate}\nPurpose: Hydration and medication administration\nOrdered by: Dr. Anderson\nDate: {System.DateTime.Now.ToString("MM/dd/yyyy HH:mm")}";
        }
        
        private string GenerateMedicalHistory()
        {
            string[] conditions = { "Hypertension", "Type 2 Diabetes", "Hyperlipidemia", "Osteoarthritis", "GERD" };
            List<string> history = new List<string>();
            
            int numConditions = Random.Range(1, 4);
            for (int i = 0; i < numConditions; i++)
            {
                string condition = conditions[Random.Range(0, conditions.Length)];
                if (!history.Contains(condition))
                {
                    history.Add(condition);
                }
            }
            
            return string.Join(", ", history);
        }
        
        private void UpdateChartDisplay()
        {
            if (patientNameText != null)
                patientNameText.text = currentPatient.fullName;
            
            if (patientDOBText != null)
                patientDOBText.text = $"DOB: {currentPatient.dateOfBirth}";
            
            if (patientIDText != null)
                patientIDText.text = $"MRN: {currentPatient.patientID}";
            
            if (allergiesText != null)
                allergiesText.text = $"Allergies: {string.Join(", ", currentPatient.allergies)}";
            
            if (medicalHistoryText != null)
                medicalHistoryText.text = $"Medical History: {currentPatient.medicalRecord}";
            
            if (doctorOrderText != null)
                doctorOrderText.text = $"Doctor's Orders:\n{currentPatient.doctorOrder}";
            
            if (medicationsText != null)
                medicationsText.text = $"Current Medications: {string.Join(", ", currentPatient.currentMedications)}";
        }
        
        public override void OnGrabbed(HandTrackingManager.HandSide handSide)
        {
            base.OnGrabbed(handSide);
            StartReading();
        }
        
        public override void OnFingerTouch(HandTrackingManager.HandSide handSide, bool isTouching)
        {
            base.OnFingerTouch(handSide, isTouching);
            
            if (isTouching && !isCurrentlyReading)
            {
                StartReading();
            }
        }
        
        private void StartReading()
        {
            if (isCurrentlyReading) return;
            
            isCurrentlyReading = true;
            readingStartTime = Time.time;
            
            if (chartAnimator != null)
            {
                chartAnimator.SetTrigger("StartReading");
            }
            
            if (trainingManager != null)
            {
                trainingManager.ProvideFeedback("Reading patient chart... Verify patient identity.", FeedbackType.Info);
            }
            
            StartCoroutine(ReadingCoroutine());
        }
        
        private System.Collections.IEnumerator ReadingCoroutine()
        {
            float elapsed = 0f;
            
            while (elapsed < readingTime && isCurrentlyReading)
            {
                elapsed = Time.time - readingStartTime;
                
                // Check for verification inputs during reading
                CheckForVerificationInputs();
                
                yield return null;
            }
            
            if (isCurrentlyReading)
            {
                CompleteReading();
            }
        }
        
        private void CheckForVerificationInputs()
        {
            // This could be expanded to use voice recognition or specific gestures
            // For now, we'll auto-verify based on reading time and proximity
            
            float readingProgress = (Time.time - readingStartTime) / readingTime;
            
            if (readingProgress > 0.2f && !verifiedItems.Contains("Patient Name"))
            {
                VerifyItem("Patient Name");
            }
            
            if (readingProgress > 0.4f && !verifiedItems.Contains("Date of Birth"))
            {
                VerifyItem("Date of Birth");
            }
            
            if (readingProgress > 0.6f && !verifiedItems.Contains("Patient ID"))
            {
                VerifyItem("Patient ID");
            }
            
            if (readingProgress > 0.8f && !verifiedItems.Contains("Allergies"))
            {
                VerifyItem("Allergies");
            }
            
            if (readingProgress > 0.9f && !verifiedItems.Contains("Doctor's Order"))
            {
                VerifyItem("Doctor's Order");
            }
        }
        
        private void VerifyItem(string item)
        {
            if (!verifiedItems.Contains(item))
            {
                verifiedItems.Add(item);
                
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback($"✓ {item} verified", FeedbackType.Success);
                }
                
                if (performanceTracker != null)
                {
                    performanceTracker.RecordCorrectAction($"Verified {item}", TrainingManager.TrainingModule.PreProcedure);
                }
            }
        }
        
        private void CompleteReading()
        {
            isCurrentlyReading = false;
            hasBeenRead = true;
            
            bool allItemsVerified = requiredVerifications.TrueForAll(item => verifiedItems.Contains(item));
            
            if (allItemsVerified)
            {
                if (trainingManager != null)
                {
                    trainingManager.ProvideFeedback("Patient identification completed successfully!", FeedbackType.Success);
                }
                
                if (performanceTracker != null)
                {
                    float readingTimeActual = Time.time - readingStartTime;
                    performanceTracker.RecordTiming("patient_identification", readingTimeActual, TrainingManager.TrainingModule.PreProcedure);
                }
            }
            else
            {
                if (trainingManager != null)
                {
                    string missing = string.Join(", ", requiredVerifications.FindAll(item => !verifiedItems.Contains(item)));
                    trainingManager.ProvideFeedback($"Please verify: {missing}", FeedbackType.Warning);
                }
                
                // Allow re-reading
                hasBeenRead = false;
            }
            
            if (chartAnimator != null)
            {
                chartAnimator.SetTrigger("FinishReading");
            }
        }
        
        public bool HasBeenRead()
        {
            return hasBeenRead && requiredVerifications.TrueForAll(item => verifiedItems.Contains(item));
        }
        
        public PatientData GetPatientData()
        {
            return currentPatient;
        }
        
        public List<string> GetVerifiedItems()
        {
            return new List<string>(verifiedItems);
        }
        
        public bool IsAllVerificationComplete()
        {
            return requiredVerifications.TrueForAll(item => verifiedItems.Contains(item));
        }
        
        public void ResetChart()
        {
            hasBeenRead = false;
            isCurrentlyReading = false;
            verifiedItems.Clear();
            GenerateRandomPatientData();
            UpdateChartDisplay();
        }
        
        public string GetPatientInfo()
        {
            if (currentPatient == null) return "No patient data";
            
            return $"Patient: {currentPatient.fullName}\n" +
                   $"DOB: {currentPatient.dateOfBirth}\n" +
                   $"MRN: {currentPatient.patientID}\n" +
                   $"Allergies: {string.Join(", ", currentPatient.allergies)}";
        }
        
        // Voice recognition integration (placeholder for future implementation)
        public void ProcessSpokenVerification(string spokenText)
        {
            string lowerText = spokenText.ToLower();
            
            if (lowerText.Contains(currentPatient.fullName.ToLower()))
            {
                VerifyItem("Patient Name");
            }
            
            if (lowerText.Contains("date of birth") || lowerText.Contains("birthday"))
            {
                VerifyItem("Date of Birth");
            }
            
            if (lowerText.Contains("patient id") || lowerText.Contains("medical record"))
            {
                VerifyItem("Patient ID");
            }
            
            if (lowerText.Contains("allergies") || lowerText.Contains("allergy"))
            {
                VerifyItem("Allergies");
            }
            
            if (lowerText.Contains("doctor") || lowerText.Contains("order"))
            {
                VerifyItem("Doctor's Order");
            }
        }
    }
}