using System;
using VisionQuestVR.Core;
using VisionQuestVR.Data;

namespace VisionQuestVR.Tests
{
    public static class ClinicalCoreTests
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            Run("PrismDiopters_RoundTrip", TestPrismDioptersRoundTrip);
            Run("PrismDiopters_SeparationAt2Meters", TestPrismSeparation);
            Run("Stereoacuity_ArcSecRoundTrip", TestStereoArcSecRoundTrip);
            Run("VisualAcuity_LogMARAndSnellen", TestLogMARAndSnellen);
            Run("AdaptiveStaircase_HigherIsHarder", TestStaircaseHigherIsHarder);
            Run("AdaptiveStaircase_LowerIsHarder_Reversals", TestStaircaseLowerIsHarder);
            Run("ClinicianPresets_ApplyAndCloneIsolation", TestClinicianPresets);

            Console.WriteLine($"\n=== VisionQuestVR Clinical Core Tests: {_passed} passed, {_failed} failed ===");
            return _failed == 0 ? 0 : 1;
        }

        private static void TestPrismDioptersRoundTrip()
        {
            float deg = VisionClinicalMath.PrismDioptersToDegrees(10f);
            float delta = VisionClinicalMath.DegreesToPrismDiopters(deg);
            AssertApprox(10f, delta, 0.01f, "10Δ round-trip");
            AssertApprox(5.7106f, deg, 0.01f, "10Δ in degrees");
        }

        private static void TestPrismSeparation()
        {
            // 10 Δ at 2.0m = 0.20m separation
            float sep = VisionClinicalMath.PrismDioptersToSeparationMeters(10f, 2.0f);
            AssertApprox(0.20f, sep, 0.0001f, "10Δ at 2m separation");
        }

        private static void TestStereoArcSecRoundTrip()
        {
            float[] testArcSecs = { 20f, 60f, 200f, 400f, 800f };
            foreach (float arcSec in testArcSecs)
            {
                float dz = VisionClinicalMath.StereoArcSecondsToDepthOffsetMeters(arcSec, 2.0f, 63.0f);
                float back = VisionClinicalMath.DepthOffsetToStereoArcSeconds(dz, 2.0f, 63.0f);
                AssertApprox(arcSec, back, 0.25f, $"Stereo {arcSec}\" round-trip");
            }
        }

        private static void TestLogMARAndSnellen()
        {
            AssertEqual("20/20", VisionClinicalMath.LogMARToSnellenString(0.0f), "LogMAR 0.0");
            AssertEqual("20/40", VisionClinicalMath.LogMARToSnellenString(0.301f), "LogMAR 0.301");
            AssertEqual("20/200", VisionClinicalMath.LogMARToSnellenString(1.0f), "LogMAR 1.0");

            // At 3.0m, 20/20 (5 arcmin) optotype height ≈ 4.36mm
            float height = VisionClinicalMath.LogMARToOptotypeHeightMeters(0.0f, 3.0f);
            AssertApprox(0.004363f, height, 0.0001f, "20/20 height at 3m");
        }

        private static void TestStaircaseHigherIsHarder()
        {
            var s = new AdaptiveStaircase(0.40f, 0.15f, 1.0f, 0.10f, 0.02f, downCount: 2, upCount: 1, higherIsHarder: true);
            s.RecordTrial(true);
            AssertApprox(0.40f, s.CurrentValue, 0.001f, "1 correct should not step yet");
            s.RecordTrial(true);
            AssertApprox(0.50f, s.CurrentValue, 0.001f, "2 consecutive correct should step harder");
            s.RecordTrial(false);
            AssertEqual(1, s.Reversals, "Should record 1 reversal");
            AssertApprox(0.435f, s.CurrentValue, 0.001f, "Reversal should shrink step size by 0.65x");
        }

        private static void TestStaircaseLowerIsHarder()
        {
            var s = new AdaptiveStaircase(400f, 20f, 800f, 100f, 20f, downCount: 2, upCount: 1, higherIsHarder: false);
            s.RecordTrial(true);
            s.RecordTrial(true);
            AssertApprox(300f, s.CurrentValue, 0.01f, "Stereo staircase steps down on 2 correct");
            s.RecordTrial(false);
            AssertApprox(365f, s.CurrentValue, 0.01f, "Stereo staircase steps up with reduced step after reversal");
        }

        private static void TestClinicianPresets()
        {
            var presets = ClinicianPresetLibrary.GetDefaultPresets();
            if (presets.Count < 5) throw new Exception("Expected at least 5 default clinical presets.");

            var patient = new PatientProfile { displayName = "Test Kid" };
            ClinicianPresetLibrary.ApplyPresetToPatient(patient, presets[0]);

            AssertEqual(AgeThemeMode.Kids, patient.preferredTheme, "Preset theme applied");
            AssertApprox(0.40f, patient.rightEye.contrast, 0.001f, "Fellow eye contrast applied");

            // Ensure mutating patient does not mutate the preset
            patient.rightEye.contrast = 0.99f;
            AssertApprox(0.40f, presets[0].rightEye.contrast, 0.001f, "Preset clone isolation");
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void AssertApprox(float expected, float actual, float tolerance, string msg)
        {
            if (Math.Abs(expected - actual) > tolerance)
                throw new Exception($"{msg} — expected {expected}, got {actual}");
        }

        private static void AssertEqual<T>(T expected, T actual, string msg)
        {
            if (!Equals(expected, actual))
                throw new Exception($"{msg} — expected {expected}, got {actual}");
        }
    }
}
