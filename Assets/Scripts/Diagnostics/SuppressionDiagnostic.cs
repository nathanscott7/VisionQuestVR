using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.XR;

namespace VisionQuestVR.Diagnostics
{
    /// <summary>
    /// Dichoptic Worth 4-Dot & Binocular Contrast Balance diagnostic.
    /// Presents 1 binocular white anchor dot, 2 green dots to the Left eye, and 1 red dot to the Right eye.
    /// If one eye is suppressed, steps down fellow-eye contrast until all 4 dots are simultaneously visible,
    /// outputting the patient's suppression status and recommended starting dichoptic contrast ratio.
    /// </summary>
    public class SuppressionDiagnostic : BaseDiagnosticModule
    {
        public override DiagnosticType DiagnosticType => DiagnosticType.SuppressionCheck;
        public override string DisplayTitle => "Dichoptic Suppression & Balance Check";
        public override string PatientInstruction =>
            "Look at the center ring. Use Left/Right to lower contrast if any dots disappear, then press Trigger when you clearly see all 4 dots (or press Up if one color never appears).";

        [SerializeField] private float viewingDistanceMeters = 2.0f;
        [SerializeField] private float dotSpacingMeters = 0.14f;
        [SerializeField] private float dotRadiusMeters = 0.032f;

        private readonly List<GameObject> _stimuli = new List<GameObject>();
        private float _fellowContrast = 1.0f;
        private EyeSide _suspectedSuppressedEye = EyeSide.Both;

        public override void BeginDiagnostic(Transform anchorRoot)
        {
            base.BeginDiagnostic(anchorRoot);
            _fellowContrast = 1.0f;
            _suspectedSuppressedEye = DichopticRenderController.Instance != null
                ? DichopticRenderController.Instance.GetAmblyopicEye()
                : EyeSide.Left;

            SpawnWorthFourDots();
        }

        private void Update()
        {
            if (!IsRunning || XRGazeAndControllerInput.Instance == null) return;

            Vector2 axis = XRGazeAndControllerInput.Instance.GetPrimary2DAxis();
            if (Mathf.Abs(axis.x) > 0.2f)
            {
                _fellowContrast = Mathf.Clamp(_fellowContrast + axis.x * Time.deltaTime * 0.35f, 0.10f, 1.0f);
                EyeSide fellow = _suspectedSuppressedEye == EyeSide.Left ? EyeSide.Right : EyeSide.Left;
                DichopticRenderController.Instance?.SetEyeContrast(fellow, _fellowContrast);
                NotifyInstruction($"Adjusting fellow-eye contrast: {Mathf.RoundToInt(_fellowContrast * 100f)}%. Press Trigger when all 4 dots are balanced.");
                NotifyProgress(1f - (_fellowContrast - 0.1f) / 0.9f);
            }

            if (XRGazeAndControllerInput.Instance.GetSelectDown())
            {
                bool hasSuppression = _fellowContrast < 0.95f;
                var result = new DiagnosticResult
                {
                    diagnosticType = DiagnosticType.SuppressionCheck,
                    suppressedEye = hasSuppression ? _suspectedSuppressedEye : EyeSide.Both,
                    binocularBalanceContrastRatio = VisionClinicalMath.ComputeRecommendedFellowContrast(_fellowContrast),
                    notes = hasSuppression
                        ? $"Suppression detected ({_suspectedSuppressedEye}). Binocular balance achieved at {_fellowContrast:P0} fellow-eye contrast."
                        : "Normal binocular fusion (all 4 dots visible at 100% contrast)."
                };
                FinishDiagnostic(result);
            }
        }

        private void SpawnWorthFourDots()
        {
            CleanupStimuli();
            Vector3 center = TestRigRoot.position + TestRigRoot.forward * viewingDistanceMeters;

            // Top: Binocular White (Anchor)
            CreateDot("Dot_BinocularWhite", center + Vector3.up * dotSpacingMeters, Color.white, EyeSide.Both);
            // Left & Right: Left Eye Only (Green)
            CreateDot("Dot_LeftEye_1", center + Vector3.left * dotSpacingMeters, new Color(0.15f, 0.95f, 0.35f), EyeSide.Left);
            CreateDot("Dot_LeftEye_2", center + Vector3.right * dotSpacingMeters, new Color(0.15f, 0.95f, 0.35f), EyeSide.Left);
            // Bottom: Right Eye Only (Red)
            CreateDot("Dot_RightEye_1", center + Vector3.down * dotSpacingMeters, new Color(0.95f, 0.20f, 0.20f), EyeSide.Right);
        }

        private void CreateDot(string label, Vector3 pos, Color color, EyeSide eye)
        {
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = label;
            dot.transform.SetParent(TestRigRoot, true);
            dot.transform.position = pos;
            dot.transform.localScale = Vector3.one * (dotRadiusMeters * 2f);

            var renderer = dot.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                renderer.material.color = color;
            }

            var tag = dot.AddComponent<DichopticTargetTag>();
            tag.SetEye(eye);
            _stimuli.Add(dot);
        }

        protected override void CleanupStimuli()
        {
            foreach (var obj in _stimuli)
            {
                if (obj != null) Destroy(obj);
            }
            _stimuli.Clear();
        }
    }
}
