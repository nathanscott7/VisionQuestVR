using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using VisionQuestVR.Core;

namespace VisionQuestVR.Data
{
    /// <summary>
    /// Local JSON repository for patient profiles, diagnostic baselines, therapy session history,
    /// and clinician CSV exports. Pure C# with atomic file writes and automatic backup.
    /// </summary>
    public class LocalProfileRepository
    {
        private readonly string _storageDirectory;
        private readonly string _databaseFilePath;
        private readonly string _backupFilePath;
        private PatientDatabase _database;

        public string DatabaseFilePath => _databaseFilePath;

        public LocalProfileRepository(string storageDirectory)
        {
            _storageDirectory = storageDirectory;
            Directory.CreateDirectory(_storageDirectory);
            _databaseFilePath = Path.Combine(_storageDirectory, "visionquest_patients.json");
            _backupFilePath = Path.Combine(_storageDirectory, "visionquest_patients.bak.json");
            Load();
        }

        public void Load()
        {
            if (File.Exists(_databaseFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_databaseFilePath, Encoding.UTF8);
                    _database = JsonConvert.DeserializeObject<PatientDatabase>(json) ?? new PatientDatabase();
                    return;
                }
                catch
                {
                    if (File.Exists(_backupFilePath))
                    {
                        string backupJson = File.ReadAllText(_backupFilePath, Encoding.UTF8);
                        _database = JsonConvert.DeserializeObject<PatientDatabase>(backupJson) ?? new PatientDatabase();
                        return;
                    }
                }
            }

            _database = new PatientDatabase();
            SeedDefaultProfiles();
            Save();
        }

        public void Save()
        {
            string tempPath = _databaseFilePath + ".tmp";
            string json = JsonConvert.SerializeObject(_database, Formatting.Indented);
            File.WriteAllText(tempPath, json, Encoding.UTF8);

            if (File.Exists(_databaseFilePath))
            {
                File.Copy(_databaseFilePath, _backupFilePath, overwrite: true);
            }

            if (File.Exists(_databaseFilePath))
            {
                File.Delete(_databaseFilePath);
            }
            File.Move(tempPath, _databaseFilePath);
        }

        public IReadOnlyList<PatientProfile> GetAllPatients() => _database.patients;

        public PatientProfile GetPatient(string patientId)
        {
            return _database.patients.FirstOrDefault(p => p.patientId == patientId);
        }

        public PatientProfile UpsertPatient(PatientProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (string.IsNullOrWhiteSpace(profile.patientId))
            {
                profile.patientId = Guid.NewGuid().ToString("N");
            }

            profile.lastUpdatedUtc = DateTime.UtcNow.ToString("o");
            int existingIdx = _database.patients.FindIndex(p => p.patientId == profile.patientId);
            if (existingIdx >= 0)
            {
                _database.patients[existingIdx] = profile;
            }
            else
            {
                _database.patients.Add(profile);
            }

            Save();
            return profile;
        }

        public bool DeletePatient(string patientId)
        {
            int removed = _database.patients.RemoveAll(p => p.patientId == patientId);
            if (removed > 0)
            {
                _database.diagnostics.RemoveAll(d => d.patientId == patientId);
                _database.sessions.RemoveAll(s => s.patientId == patientId);
                Save();
                return true;
            }
            return false;
        }

        public void RecordDiagnostic(DiagnosticResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            _database.diagnostics.Add(result);
            Save();
        }

        public List<DiagnosticResult> GetDiagnosticsForPatient(string patientId, DiagnosticType? filterType = null)
        {
            return _database.diagnostics
                .Where(d => d.patientId == patientId && (!filterType.HasValue || d.diagnosticType == filterType.Value))
                .OrderByDescending(d => d.timestampUtc)
                .ToList();
        }

        public void RecordSession(TherapySessionRecord session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            _database.sessions.Add(session);
            Save();
        }

        public List<TherapySessionRecord> GetSessionsForPatient(string patientId, TherapyCategory? filterCategory = null)
        {
            return _database.sessions
                .Where(s => s.patientId == patientId && (!filterCategory.HasValue || s.category == filterCategory.Value))
                .OrderByDescending(s => s.startedUtc)
                .ToList();
        }

        /// <summary>
        /// Exports a patient's therapy session history to a clinician-friendly CSV file.
        /// </summary>
        public string ExportPatientSessionsCsv(string patientId, string outputFilePath = null)
        {
            var patient = GetPatient(patientId);
            var sessions = GetSessionsForPatient(patientId);

            if (string.IsNullOrWhiteSpace(outputFilePath))
            {
                string safeName = patient != null
                    ? string.Concat(patient.displayName.Where(char.IsLetterOrDigit))
                    : patientId;
                outputFilePath = Path.Combine(_storageDirectory, $"report_{safeName}_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
            }

            var sb = new StringBuilder();
            sb.AppendLine("SessionId,StartedUtc,GameId,Category,Theme,DurationSec,Score,AccuracyPct,AvgReactionMs,StartContrast,EndContrast,PeakConvDelta,PeakDivDelta,BestStereoArcSec,AdaptiveLevel");
            foreach (var s in sessions)
            {
                sb.AppendLine(string.Join(",",
                    s.sessionId,
                    s.startedUtc,
                    s.gameId,
                    s.category,
                    s.themeUsed,
                    s.durationSeconds.ToString("F1"),
                    s.score,
                    s.accuracyPercent.ToString("F1"),
                    s.averageReactionTimeMs.ToString("F0"),
                    s.startingFellowContrast.ToString("F2"),
                    s.endingFellowContrast.ToString("F2"),
                    s.peakConvergenceDelta.ToString("F1"),
                    s.peakDivergenceDelta.ToString("F1"),
                    s.bestStereoArcSeconds.ToString("F0"),
                    s.adaptiveLevelReached));
            }

            File.WriteAllText(outputFilePath, sb.ToString(), Encoding.UTF8);
            return outputFilePath;
        }

        private void SeedDefaultProfiles()
        {
            _database.patients.Add(new PatientProfile
            {
                patientId = "demo-kid-01",
                displayName = "Leo (Pediatric Demo)",
                ageYears = 8,
                preferredTheme = AgeThemeMode.Kids,
                ipdMillimeters = 56.0f,
                leftEye = new EyeOpticalProfile
                {
                    eyeSide = EyeSide.Left,
                    contrast = 1.0f,
                    brightness = 1.0f,
                    isAmblyopicEye = true,
                    enableAntiSuppressionFlicker = true,
                    flickerHz = 6.0f
                },
                rightEye = new EyeOpticalProfile
                {
                    eyeSide = EyeSide.Right,
                    contrast = 0.45f,
                    brightness = 0.85f,
                    isAmblyopicEye = false
                },
                clinicianNotes = "Left-eye amblyopia starter profile. Begin fellow eye at 45% contrast.",
                prescribedGameIds = new List<string> { "dichoptic_brick_breaker", "vergence_target_fusion", "oculomotor_saccade_pursuit" }
            });

            _database.patients.Add(new PatientProfile
            {
                patientId = "demo-adult-01",
                displayName = "Maya (Adult Demo)",
                ageYears = 32,
                preferredTheme = AgeThemeMode.Adults,
                ipdMillimeters = 63.5f,
                leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left, contrast = 1.0f, brightness = 1.0f },
                rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right, contrast = 1.0f, brightness = 1.0f },
                clinicianNotes = "Convergence insufficiency & post-screen fatigue oculomotor training.",
                prescribedGameIds = new List<string> { "vergence_target_fusion", "stereo_depth_catcher", "peripheral_field_awareness" }
            });
        }
    }
}
