using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;
using VisionQuestVR.XR;

namespace VisionQuestVR.Diagnostics
{
    /// <summary>
    /// 4-Alternative Forced Choice (4-AFC) Stereoacuity Exam (inspired by Wirt Circles).
    /// Presents 4 angular-size-compensated spheres so monocular size cues are eliminated;
    /// one sphere has crossed binocular disparity (pops forward in 3D). Uses an adaptive staircase
    /// from 800 arcseconds down to 20 arcseconds.
    /// </summary>
    public class StereoacuityDiagnostic : BaseDiagnosticModule
    {
        public override DiagnosticType DiagnosticType => DiagnosticType.Stereoacuity;
        public override string DisplayTitle => "Stereoacuity (3D Depth Threshold)";
        public override string PatientInstruction =>
            "Point at the circle that floats CLOSER to you than the other three, and press Trigger.";

        [SerializeField] private float fixationDistanceMeters = 2.0f;
        [SerializeField] private float ringRadiusMeters = 0.24f;
        [SerializeField] private float baseSphereRadiusMeters = 0.055f;
        [SerializeField] private int maxTrials = 14;

        private readonly List<GameObject> _circles = new List<GameObject>();
        private AdaptiveStaircase _staircase;
        private int _targetIndex;
        private int _trialCount;
        private float _bestPassedArcSec = 800f;

        public override void BeginDiagnostic(Transform anchorRoot)
        {
            base.BeginDiagnostic(anchorRoot);
            _trialCount = 0;
            _bestPassedArcSec = 800f;
            _staircase = new AdaptiveStaircase(
                startValue: 400f,
                minValue: 20f,
                maxValue: 800f,
                initialStepSize: 120f,
                minStepSize: 15f,
                downCount: 2,
                upCount: 1,
                higherIsHarder: false);

            SpawnTrial();
        }

        private void Update()
        {
            if (!IsRunning || XRGazeAndControllerInput.Instance == null) return;

            if (XRGazeAndControllerInput.Instance.GetSelectDown() &&
                XRGazeAndControllerInput.Instance.RaycastPointer(out RaycastHit hit))
            {
                int selectedIdx = _circles.IndexOf(hit.collider.gameObject);
                if (selectedIdx >= 0)
                {
                    EvaluateResponse(selectedIdx == _targetIndex);
                }
            }
        }

        private void EvaluateResponse(bool correct)
        {
            if (correct && _staircase.CurrentValue < _bestPassedArcSec)
            {
                _bestPassedArcSec = _staircase.CurrentValue;
            }

            _trialCount++;
            _staircase.RecordTrial(correct);
            NotifyProgress((float)_trialCount / maxTrials);

            if (_trialCount >= maxTrials || _staircase.Reversals >= 6)
            {
                var result = new DiagnosticResult
                {
                    diagnosticType = DiagnosticType.Stereoacuity,
                    stereoacuityArcSeconds = Mathf.Round(_staircase.CurrentValue),
                    notes = $"4-AFC Stereoacuity threshold: {Mathf.Round(_staircase.CurrentValue)}\" (Best passed: {Mathf.Round(_bestPassedArcSec)}\")."
                };
                FinishDiagnostic(result);
                return;
            }

            SpawnTrial();
        }

        private void SpawnTrial()
        {
            CleanupStimuli();
            _targetIndex = Random.Range(0, 4);

            float ipdMm = SessionManager.Instance?.ActivePatient?.ipdMillimeters ?? 63f;
            float depthOffset = VisionClinicalMath.StereoArcSecondsToDepthOffsetMeters(
                _staircase.CurrentValue, fixationDistanceMeters, ipdMm);

            Vector3 center = TestRigRoot.position + TestRigRoot.forward * fixationDistanceMeters;
            Vector3[] offsets = { Vector3.up, Vector3.right, Vector3.down, Vector3.left };

            for (int i = 0; i < 4; i++)
            {
                float zOffset = (i == _targetIndex) ? depthOffset : 0f;
                float actualDistance = fixationDistanceMeters - zOffset;
                // Compensate physical scale by distance ratio to eliminate monocular angular-size cues!
                float compensatedRadius = baseSphereRadiusMeters * (actualDistance / fixationDistanceMeters);

                GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = $"StereoCircle_{i}";
                sphere.transform.SetParent(TestRigRoot, true);
                sphere.transform.position = center + offsets[i] * ringRadiusMeters - TestRigRoot.forward * zOffset;
                sphere.transform.localScale = Vector3.one * (compensatedRadius * 2f);

                var rend = sphere.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    rend.material.color = new Color(0.25f, 0.72f, 0.95f);
                }

                _circles.Add(sphere);
            }

            NotifyInstruction($"Trial {_trialCount + 1}/{maxTrials} — Testing {Mathf.Round(_staircase.CurrentValue)}\" arcsec. Select the closest circle.");
        }

        protected override void CleanupStimuli()
        {
            foreach (var obj in _circles)
            {
                if (obj != null) Destroy(obj);
            }
            _circles.Clear();
        }
    }
}
