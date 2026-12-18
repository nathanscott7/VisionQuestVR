using System;
using System.Collections.Generic;

namespace VisionQuestVR.Core
{
    public enum EyeSide
    {
        Both = 0,
        Left = 1,
        Right = 2
    }

    public enum AgeThemeMode
    {
        Kids = 0,
        Adults = 1
    }

    public enum TherapyCategory
    {
        DichopticAmblyopia = 0,
        BinocularVergence = 1,
        StereopsisDepth = 2,
        OculomotorTracking = 3,
        PeripheralField = 4,
        VisualSpatialMemory = 5
    }

    public enum DiagnosticType
    {
        SuppressionCheck = 0,
        Stereoacuity = 1,
        PhoriaAlignment = 2,
        VisualAcuity = 3
    }

    public enum VergenceDirection
    {
        ConvergenceBaseOut = 0,
        DivergenceBaseIn = 1
    }

    [Serializable]
    public class EyeOpticalProfile
    {
        public EyeSide eyeSide;
        public float contrast = 1.0f;           // 0.05 to 1.50 (1.0 = normal)
        public float brightness = 1.0f;         // 0.10 to 1.50 (1.0 = normal)
        public float blurSigma = 0.0f;          // 0.0 to 4.0 (Gaussian blur for penalization)
        public float horizontalPrismDelta = 0f; // + = Base Out, - = Base In (prism diopters)
        public float verticalPrismDelta = 0f;   // + = Base Up, - = Base Down (prism diopters)
        public bool isAmblyopicEye = false;
        public bool isSuppressed = false;
        public bool enableAntiSuppressionFlicker = false;
        public float flickerHz = 6.0f;

        public EyeOpticalProfile Clone()
        {
            return (EyeOpticalProfile)MemberwiseClone();
        }
    }

    [Serializable]
    public class PatientProfile
    {
        public string patientId = Guid.NewGuid().ToString("N");
        public string displayName = "New Patient";
        public int ageYears = 10;
        public AgeThemeMode preferredTheme = AgeThemeMode.Kids;
        public float ipdMillimeters = 63.0f;
        public EyeOpticalProfile leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left };
        public EyeOpticalProfile rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right };
        public string clinicianNotes = string.Empty;
        public List<string> prescribedGameIds = new List<string>();
        public string createdUtc = DateTime.UtcNow.ToString("o");
        public string lastUpdatedUtc = DateTime.UtcNow.ToString("o");
    }

    [Serializable]
    public class DiagnosticResult
    {
        public string resultId = Guid.NewGuid().ToString("N");
        public string patientId = string.Empty;
        public DiagnosticType diagnosticType;
        public string timestampUtc = DateTime.UtcNow.ToString("o");

        // Suppression metrics
        public EyeSide suppressedEye = EyeSide.Both; // Both = no suppression
        public float binocularBalanceContrastRatio = 1.0f; // Fellow / Amblyopic contrast at balance point

        // Stereoacuity metrics
        public float stereoacuityArcSeconds = 800f;

        // Phoria metrics (Prism Diopters)
        public float horizontalPhoriaDelta = 0f; // + Esophoria, - Exophoria
        public float verticalPhoriaDelta = 0f;   // + Right Hyperphoria, - Left Hyperphoria

        // Visual Acuity metrics
        public float leftEyeLogMAR = 0.0f;
        public float rightEyeLogMAR = 0.0f;
        public float binocularLogMAR = 0.0f;
        public string snellenSummary = "20/20";

        public string notes = string.Empty;
    }

    [Serializable]
    public class TherapySessionRecord
    {
        public string sessionId = Guid.NewGuid().ToString("N");
        public string patientId = string.Empty;
        public string gameId = string.Empty;
        public string gameTitle = string.Empty;
        public TherapyCategory category;
        public AgeThemeMode themeUsed;
        public string startedUtc = DateTime.UtcNow.ToString("o");
        public string endedUtc = DateTime.UtcNow.ToString("o");
        public float durationSeconds = 0f;

        // Performance & clinical metrics
        public int score = 0;
        public int trialsAttempted = 0;
        public int trialsCorrect = 0;
        public float accuracyPercent => trialsAttempted > 0 ? (100f * trialsCorrect / trialsAttempted) : 0f;
        public float averageReactionTimeMs = 0f;
        public float startingFellowContrast = 1.0f;
        public float endingFellowContrast = 1.0f;
        public float peakConvergenceDelta = 0f;
        public float peakDivergenceDelta = 0f;
        public float bestStereoArcSeconds = 0f;
        public int adaptiveLevelReached = 1;
        public float[] peripheralQuadrantAccuracy = new float[4]; // TL, TR, BL, BR
        public string clinicianFlag = string.Empty;
    }

    [Serializable]
    public class ClinicianPreset
    {
        public string presetId;
        public string name;
        public string description;
        public AgeThemeMode defaultTheme;
        public EyeOpticalProfile leftEye;
        public EyeOpticalProfile rightEye;
        public List<string> recommendedGameIds = new List<string>();
    }

    [Serializable]
    public class PatientDatabase
    {
        public int schemaVersion = 1;
        public List<PatientProfile> patients = new List<PatientProfile>();
        public List<DiagnosticResult> diagnostics = new List<DiagnosticResult>();
        public List<TherapySessionRecord> sessions = new List<TherapySessionRecord>();
    }
}
