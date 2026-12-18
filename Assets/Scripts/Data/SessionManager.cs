using System;
using System.IO;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.XR;

namespace VisionQuestVR.Data
{
    /// <summary>
    /// Persistent runtime manager holding the active patient profile, repository connection,
    /// active therapy session telemetry, and event notifications for the VR Hub & Clinician Dashboard.
    /// </summary>
    public class SessionManager : MonoBehaviour
    {
        public static SessionManager Instance { get; private set; }

        public LocalProfileRepository Repository { get; private set; }
        public PatientProfile ActivePatient { get; private set; }
        public TherapySessionRecord CurrentSession { get; private set; }

        public event Action<PatientProfile> OnActivePatientChanged;
        public event Action<TherapySessionRecord> OnSessionStarted;
        public event Action<TherapySessionRecord> OnSessionCompleted;
        public event Action<DiagnosticResult> OnDiagnosticCompleted;

        private float _sessionStartRealtime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            string storageDir = Path.Combine(Application.persistentDataPath, "VisionQuestVR");
            Repository = new LocalProfileRepository(storageDir);

            var patients = Repository.GetAllPatients();
            if (patients.Count > 0)
            {
                SelectPatient(patients[0].patientId);
            }
        }

        public void SelectPatient(string patientId)
        {
            var profile = Repository.GetPatient(patientId);
            if (profile == null) return;

            ActivePatient = profile;
            if (DichopticRenderController.Instance != null)
            {
                DichopticRenderController.Instance.ApplyPatientProfile(ActivePatient);
            }

            OnActivePatientChanged?.Invoke(ActivePatient);
        }

        public void SaveActivePatientChanges()
        {
            if (ActivePatient == null) return;
            Repository.UpsertPatient(ActivePatient);
            if (DichopticRenderController.Instance != null)
            {
                DichopticRenderController.Instance.ApplyPatientProfile(ActivePatient);
            }
            OnActivePatientChanged?.Invoke(ActivePatient);
        }

        public TherapySessionRecord BeginTherapySession(string gameId, string gameTitle, TherapyCategory category, AgeThemeMode theme)
        {
            float startContrast = 1.0f;
            if (ActivePatient != null && DichopticRenderController.Instance != null)
            {
                EyeSide fellow = DichopticRenderController.Instance.GetFellowEye();
                startContrast = fellow == EyeSide.Left
                    ? DichopticRenderController.Instance.LeftProfile.contrast
                    : DichopticRenderController.Instance.RightProfile.contrast;
            }

            _sessionStartRealtime = Time.realtimeSinceStartup;
            CurrentSession = new TherapySessionRecord
            {
                patientId = ActivePatient?.patientId ?? "guest",
                gameId = gameId,
                gameTitle = gameTitle,
                category = category,
                themeUsed = theme,
                startedUtc = DateTime.UtcNow.ToString("o"),
                startingFellowContrast = startContrast,
                endingFellowContrast = startContrast
            };

            OnSessionStarted?.Invoke(CurrentSession);
            return CurrentSession;
        }

        public void CompleteTherapySession(TherapySessionRecord record)
        {
            if (record == null) return;

            record.endedUtc = DateTime.UtcNow.ToString("o");
            record.durationSeconds = Mathf.Max(1f, Time.realtimeSinceStartup - _sessionStartRealtime);

            if (DichopticRenderController.Instance != null)
            {
                EyeSide fellow = DichopticRenderController.Instance.GetFellowEye();
                record.endingFellowContrast = fellow == EyeSide.Left
                    ? DichopticRenderController.Instance.LeftProfile.contrast
                    : DichopticRenderController.Instance.RightProfile.contrast;
            }

            Repository.RecordSession(record);
            CurrentSession = null;
            OnSessionCompleted?.Invoke(record);
        }

        public void CompleteDiagnostic(DiagnosticResult result)
        {
            if (result == null) return;
            result.patientId = ActivePatient?.patientId ?? "guest";
            result.timestampUtc = DateTime.UtcNow.ToString("o");
            Repository.RecordDiagnostic(result);
            OnDiagnosticCompleted?.Invoke(result);
        }
    }
}
