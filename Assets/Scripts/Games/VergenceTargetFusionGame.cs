using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// Binocular Vergence Fusion Therapy Game:
    /// - Kids Mode: "Dragon Ring Flight"
    /// - Adults Mode: "Horizon Depth Gate"
    ///
    /// Clinical mechanism: Left and Right dichoptic ring halves drift apart horizontally
    /// (Base-Out convergence or Base-In divergence measured in Prism Diopters Δ).
    /// Patient keeps the two images fused into a single 3D ring with a central suppression check symbol
    /// (Left sees top wing, Right sees bottom wing) and presses Trigger while fused to advance prism demand.
    /// Tracks peak convergence Δ and peak divergence Δ.
    /// </summary>
    public class VergenceTargetFusionGame : BaseTherapyGame
    {
        public override string GameId => "vergence_target_fusion";
        public override string KidsTitle => "Dragon Ring Flight";
        public override string AdultsTitle => "Horizon Depth Gate";
        public override TherapyCategory Category => TherapyCategory.BinocularVergence;
        public override string ClinicalObjective =>
            "Expands fusional vergence reserves (Base-Out convergence & Base-In divergence in Δ).";

        [SerializeField] private VergenceDirection direction = VergenceDirection.ConvergenceBaseOut;
        [SerializeField] private float maxPrismDelta = 24f;

        private GameObject _rigRoot;
        private GameObject _leftHalf;
        private GameObject _rightHalf;
        private AdaptiveStaircase _vergenceStaircase;
        private float _currentPrismDelta;
        private float _trialStartTime;

        protected override void OnGameStart()
        {
            _vergenceStaircase = new AdaptiveStaircase(
                startValue: 2.0f,
                minValue: 0.5f,
                maxValue: maxPrismDelta,
                initialStepSize: 2.0f,
                minStepSize: 0.5f,
                downCount: 2,
                upCount: 1,
                higherIsHarder: true);

            BuildDichopticRings();
            ApplyPrismSeparation(_vergenceStaircase.CurrentValue);
        }

        protected override void OnGameTick(float dt)
        {
            if (_rigRoot == null || XRGazeAndControllerInput.Instance == null) return;

            // Gentle breathing animation for Kids mode
            if (ThemeManager.Instance != null && ThemeManager.Instance.ActiveTheme.enablePlayfulBounceAnimations)
            {
                float pulse = 1f + 0.04f * Mathf.Sin(Time.time * 3f);
                _rigRoot.transform.localScale = Vector3.one * pulse;
            }

            // Trigger = "I see ONE single fused ring with both suppression wings!"
            if (XRGazeAndControllerInput.Instance.GetSelectDown())
            {
                float rtMs = (Time.realtimeSinceStartup - _trialStartTime) * 1000f;
                RecordTrialOutcome(correct: true, scoreDelta: Mathf.RoundToInt(50 + _currentPrismDelta * 10f), reactionTimeMs: rtMs);

                if (ActiveRecord != null)
                {
                    if (direction == VergenceDirection.ConvergenceBaseOut)
                        ActiveRecord.peakConvergenceDelta = Mathf.Max(ActiveRecord.peakConvergenceDelta, _currentPrismDelta);
                    else
                        ActiveRecord.peakDivergenceDelta = Mathf.Max(ActiveRecord.peakDivergenceDelta, _currentPrismDelta);

                    ActiveRecord.adaptiveLevelReached = Mathf.RoundToInt(_currentPrismDelta);
                }

                float nextDelta = _vergenceStaircase.RecordTrial(true);
                // Alternate convergence / divergence every 4 steps for balanced fusional flexibility
                if (ActiveRecord != null && ActiveRecord.trialsCorrect % 4 == 0)
                {
                    direction = direction == VergenceDirection.ConvergenceBaseOut
                        ? VergenceDirection.DivergenceBaseIn
                        : VergenceDirection.ConvergenceBaseOut;
                }

                ApplyPrismSeparation(nextDelta);
            }

            // Down input = "Image broke into two (diplopia)" -> step back to recovery point
            if (XRGazeAndControllerInput.Instance.GetPrimary2DAxis().y < -0.7f)
            {
                RecordTrialOutcome(correct: false, scoreDelta: 0);
                float easierDelta = _vergenceStaircase.RecordTrial(false);
                ApplyPrismSeparation(easierDelta);
            }
        }

        private void ApplyPrismSeparation(float prismDelta)
        {
            _currentPrismDelta = prismDelta;
            _trialStartTime = Time.realtimeSinceStartup;

            float signedDelta = direction == VergenceDirection.ConvergenceBaseOut ? prismDelta : -prismDelta;
            float totalSep = VisionClinicalMath.PrismDioptersToSeparationMeters(signedDelta, arenaDistanceMeters);
            float halfSep = totalSep * 0.5f;

            // For Base-Out (convergence), left image shifts right (+halfSep) and right image shifts left (-halfSep)
            _leftHalf.transform.localPosition = new Vector3(halfSep, 0f, 0f);
            _rightHalf.transform.localPosition = new Vector3(-halfSep, 0f, 0f);

            string dirLabel = direction == VergenceDirection.ConvergenceBaseOut ? "BO Convergence" : "BI Divergence";
            EmitHudStatus($"{dirLabel}: {prismDelta:F1}Δ — Fuse into 1 ring & press Trigger (Down if double).");
        }

        private void BuildDichopticRings()
        {
            OnGameCleanup();
            _rigRoot = new GameObject("VergenceFusion_Rig");
            _rigRoot.transform.SetParent(ArenaRoot, true);
            _rigRoot.transform.position = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;
            _rigRoot.transform.rotation = ArenaRoot.rotation;

            _leftHalf = CreateRingHalf("LeftEye_RingHalf", EyeSide.Left, GetThemePrimaryColor(), topWing: true);
            _rightHalf = CreateRingHalf("RightEye_RingHalf", EyeSide.Right, GetThemeSecondaryColor(), topWing: false);
        }

        private GameObject CreateRingHalf(string label, EyeSide eye, Color color, bool topWing)
        {
            GameObject root = new GameObject(label);
            root.transform.SetParent(_rigRoot.transform, false);

            // Outer fusion cylinder/ring proxy
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(root.transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(0.32f, 0.015f, 0.32f) * GetThemeScaleMultiplier();
            ApplyColor(ring, color);

            // Anti-suppression control mark (top wing = Left eye only, bottom wing = Right eye only)
            GameObject wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wing.transform.SetParent(root.transform, false);
            wing.transform.localPosition = new Vector3(0f, topWing ? 0.24f : -0.24f, 0f);
            wing.transform.localScale = new Vector3(0.05f, 0.14f, 0.03f);
            ApplyColor(wing, GetThemeAccentColor());

            root.AddComponent<DichopticTargetTag>().SetEye(eye);
            return root;
        }

        private static void ApplyColor(GameObject obj, Color color)
        {
            var r = obj.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                r.material.color = color;
            }
        }

        protected override void OnGameCleanup()
        {
            if (_rigRoot != null) Destroy(_rigRoot);
        }
    }
}
