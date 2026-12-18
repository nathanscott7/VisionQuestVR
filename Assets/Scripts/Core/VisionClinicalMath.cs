using System;

namespace VisionQuestVR.Core
{
    /// <summary>
    /// Pure C# optometric and psychophysical math utilities for VR vision therapy.
    /// Designed with zero UnityEngine dependencies for full unit-testability.
    /// </summary>
    public static class VisionClinicalMath
    {
        public const double ArcSecondsPerRadian = 206264.80624709636;
        public const double DegreesPerRadian = 180.0 / Math.PI;
        public const double RadiansPerDegree = Math.PI / 180.0;

        /// <summary>
        /// Converts prism diopters (Δ) to angular deviation in degrees.
        /// 1 Δ = 1 cm displacement at 100 cm => atan(Δ / 100).
        /// </summary>
        public static float PrismDioptersToDegrees(float prismDelta)
        {
            return (float)(Math.Atan(prismDelta / 100.0) * DegreesPerRadian);
        }

        /// <summary>
        /// Converts angular deviation in degrees to prism diopters (Δ).
        /// </summary>
        public static float DegreesToPrismDiopters(float degrees)
        {
            return (float)(Math.Tan(degrees * RadiansPerDegree) * 100.0);
        }

        /// <summary>
        /// Computes total horizontal separation (meters) between left-eye and right-eye dichoptic
        /// half-images at a given viewing distance to induce a specific prism diopter demand.
        /// Positive prismDelta = Base-Out (convergence), Negative = Base-In (divergence).
        /// </summary>
        public static float PrismDioptersToSeparationMeters(float prismDelta, float viewingDistanceMeters)
        {
            if (viewingDistanceMeters <= 0.05f) viewingDistanceMeters = 0.05f;
            return (prismDelta / 100.0f) * viewingDistanceMeters;
        }

        /// <summary>
        /// Computes the depth offset Δz (meters) required to produce a target retinal disparity
        /// in arcseconds for a given IPD (millimeters) and fixation distance (meters).
        /// Formula: η (rad) ≈ (IPD * Δz) / (D * (D - Δz)) => Δz = (η * D^2) / (IPD + η * D).
        /// Positive arcSeconds => crossed disparity (closer than fixation plane).
        /// </summary>
        public static float StereoArcSecondsToDepthOffsetMeters(
            float arcSeconds,
            float viewingDistanceMeters,
            float ipdMillimeters = 63.0f)
        {
            double ipdMeters = Math.Max(0.045, ipdMillimeters / 1000.0);
            double d = Math.Max(0.25, viewingDistanceMeters);
            double etaRadians = arcSeconds / ArcSecondsPerRadian;

            double denominator = ipdMeters + etaRadians * d;
            if (Math.Abs(denominator) < 1e-9) return 0f;

            return (float)((etaRadians * d * d) / denominator);
        }

        /// <summary>
        /// Computes binocular retinal disparity in arcseconds from a depth offset Δz (meters)
        /// relative to the fixation plane D (meters).
        /// </summary>
        public static float DepthOffsetToStereoArcSeconds(
            float depthOffsetMeters,
            float viewingDistanceMeters,
            float ipdMillimeters = 63.0f)
        {
            double ipdMeters = Math.Max(0.045, ipdMillimeters / 1000.0);
            double d = Math.Max(0.25, viewingDistanceMeters);
            double targetDist = Math.Max(0.1, d - depthOffsetMeters);
            double etaRadians = ipdMeters * (1.0 / targetDist - 1.0 / d);
            return (float)(etaRadians * ArcSecondsPerRadian);
        }

        /// <summary>
        /// Computes the physical optotype height (meters) for a LogMAR visual acuity value
        /// at a given virtual viewing distance (meters).
        /// At LogMAR 0.0 (20/20), stroke width = 1 arcmin, total optotype height = 5 arcmin.
        /// </summary>
        public static float LogMARToOptotypeHeightMeters(float logMAR, float viewingDistanceMeters)
        {
            double marArcMin = Math.Pow(10.0, logMAR);
            double totalAngleRadians = (5.0 * marArcMin / 60.0) * RadiansPerDegree;
            return (float)(2.0 * Math.Max(0.25, viewingDistanceMeters) * Math.Tan(totalAngleRadians / 2.0));
        }

        /// <summary>
        /// Formats a LogMAR value into standard US Snellen notation (e.g., 0.0 -> "20/20", 0.3 -> "20/40").
        /// </summary>
        public static string LogMARToSnellenString(float logMAR)
        {
            int denominator = (int)Math.Round(20.0 * Math.Pow(10.0, logMAR));
            denominator = Math.Max(10, denominator);
            return $"20/{denominator}";
        }

        /// <summary>
        /// Converts a prism shift (Δ) into normalized screen-space UV offset given horizontal FOV (degrees).
        /// </summary>
        public static float PrismDeltaToUvOffset(float prismDelta, float fieldOfViewDegrees = 96.0f)
        {
            float halfFovRad = (float)(Math.Max(20.0, fieldOfViewDegrees) * 0.5 * RadiansPerDegree);
            float tanHalfFov = (float)Math.Tan(halfFovRad);
            float shiftNormalized = (prismDelta / 100.0f) / (2.0f * tanHalfFov);
            return Math.Clamp(shiftNormalized, -0.25f, 0.25f);
        }

        /// <summary>
        /// Computes the recommended initial fellow-eye contrast from a measured binocular balance ratio.
        /// Clamped safely between 0.15 and 1.00.
        /// </summary>
        public static float ComputeRecommendedFellowContrast(float balanceRatio)
        {
            return Math.Clamp(balanceRatio, 0.15f, 1.0f);
        }
    }

    /// <summary>
    /// Configurable N-down / M-up psychophysical adaptive staircase (e.g., 2-down 1-up converges ~70.7%,
    /// 3-down 1-up converges ~79.4%). Used across diagnostics and therapy games.
    /// </summary>
    [Serializable]
    public class AdaptiveStaircase
    {
        public float CurrentValue { get; private set; }
        public float MinValue { get; }
        public float MaxValue { get; }
        public float StepSize { get; private set; }
        public float MinStepSize { get; }
        public int DownCount { get; }
        public int UpCount { get; }
        public bool HigherIsHarder { get; }
        public int Reversals { get; private set; }

        private int _consecutiveCorrect;
        private int _consecutiveIncorrect;
        private int _lastDirection; // +1 harder, -1 easier, 0 none

        public AdaptiveStaircase(
            float startValue,
            float minValue,
            float maxValue,
            float initialStepSize,
            float minStepSize,
            int downCount = 2,
            int upCount = 1,
            bool higherIsHarder = true)
        {
            MinValue = minValue;
            MaxValue = maxValue;
            CurrentValue = Math.Clamp(startValue, minValue, maxValue);
            StepSize = Math.Max(0.0001f, initialStepSize);
            MinStepSize = Math.Max(0.0001f, minStepSize);
            DownCount = Math.Max(1, downCount);
            UpCount = Math.Max(1, upCount);
            HigherIsHarder = higherIsHarder;
        }

        /// <summary>
        /// Records a trial outcome and returns the updated stimulus/difficulty value.
        /// </summary>
        public float RecordTrial(bool isCorrect)
        {
            if (isCorrect)
            {
                _consecutiveCorrect++;
                _consecutiveIncorrect = 0;

                if (_consecutiveCorrect >= DownCount)
                {
                    _consecutiveCorrect = 0;
                    ApplyStep(makeHarder: true);
                }
            }
            else
            {
                _consecutiveIncorrect++;
                _consecutiveCorrect = 0;

                if (_consecutiveIncorrect >= UpCount)
                {
                    _consecutiveIncorrect = 0;
                    ApplyStep(makeHarder: false);
                }
            }

            return CurrentValue;
        }

        private void ApplyStep(bool makeHarder)
        {
            int direction = makeHarder ? 1 : -1;
            if (_lastDirection != 0 && _lastDirection != direction)
            {
                Reversals++;
                StepSize = Math.Max(MinStepSize, StepSize * 0.65f);
            }

            _lastDirection = direction;
            float delta = (HigherIsHarder ? direction : -direction) * StepSize;
            CurrentValue = Math.Clamp(CurrentValue + delta, MinValue, MaxValue);
        }
    }
}
