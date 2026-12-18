using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.XR;

namespace VisionQuestVR.Diagnostics
{
    /// <summary>
    /// VR Tumbling-E LogMAR Visual Acuity Diagnostic.
    /// Automatically tests Left Eye (Right digitally occluded), Right Eye (Left digitally occluded),
    /// and Binocular vision using a 4-direction adaptive staircase.
    /// </summary>
    public class VisualAcuityDiagnostic : BaseDiagnosticModule
    {
        public override DiagnosticType DiagnosticType => DiagnosticType.VisualAcuity;
        public override string DisplayTitle => "Visual Acuity Chart (LogMAR / Snellen)";
        public override string PatientInstruction =>
            "Push the thumbstick (or arrow keys) in the direction the legs of the 'E' are pointing.";

        [SerializeField] private float chartDistanceMeters = 3.0f;
        [SerializeField] private int trialsPerEyePhase = 8;

        private readonly EyeSide[] _phases = { EyeSide.Left, EyeSide.Right, EyeSide.Both };
        private readonly float[] _phaseResultsLogMAR = new float[3];

        private int _phaseIndex;
        private int _trialInPhase;
        private int _currentOrientation; // 0=Right, 1=Up, 2=Left, 3=Down
        private AdaptiveStaircase _staircase;
        private GameObject _optotypeRoot;
        private bool _waitingForInputRelease;

        public override void BeginDiagnostic(Transform anchorRoot)
        {
            base.BeginDiagnostic(anchorRoot);
            _phaseIndex = 0;
            StartPhase();
        }

        private void Update()
        {
            if (!IsRunning || XRGazeAndControllerInput.Instance == null) return;

            Vector2 axis = XRGazeAndControllerInput.Instance.GetPrimary2DAxis();
            if (_waitingForInputRelease)
            {
                if (axis.magnitude < 0.2f) _waitingForInputRelease = false;
                return;
            }

            int chosenDir = -1;
            if (axis.x > 0.65f) chosenDir = 0;       // Right
            else if (axis.y > 0.65f) chosenDir = 1;  // Up
            else if (axis.x < -0.65f) chosenDir = 2; // Left
            else if (axis.y < -0.65f) chosenDir = 3; // Down

            if (chosenDir >= 0)
            {
                _waitingForInputRelease = true;
                EvaluateTrial(chosenDir == _currentOrientation);
            }
        }

        private void StartPhase()
        {
            _trialInPhase = 0;
            _staircase = new AdaptiveStaircase(
                startValue: 0.6f,   // 20/80 starting optotype
                minValue: -0.1f,    // 20/16
                maxValue: 1.0f,     // 20/200
                initialStepSize: 0.15f,
                minStepSize: 0.05f,
                downCount: 2,
                upCount: 1,
                higherIsHarder: false);

            EyeSide testingEye = _phases[_phaseIndex];
            if (DichopticRenderController.Instance != null)
            {
                if (testingEye == EyeSide.Left) DichopticRenderController.Instance.SetMonocularOcclusion(EyeSide.Right);
                else if (testingEye == EyeSide.Right) DichopticRenderController.Instance.SetMonocularOcclusion(EyeSide.Left);
                else DichopticRenderController.Instance.ClearOcclusion();
            }

            SpawnTumblingE();
        }

        private void EvaluateTrial(bool correct)
        {
            _trialInPhase++;
            _staircase.RecordTrial(correct);

            float overallProgress = (_phaseIndex * trialsPerEyePhase + _trialInPhase) / (float)(_phases.Length * trialsPerEyePhase);
            NotifyProgress(overallProgress);

            if (_trialInPhase >= trialsPerEyePhase)
            {
                _phaseResultsLogMAR[_phaseIndex] = _staircase.CurrentValue;
                _phaseIndex++;

                if (_phaseIndex >= _phases.Length)
                {
                    DichopticRenderController.Instance?.ClearOcclusion();
                    string lSnellen = VisionClinicalMath.LogMARToSnellenString(_phaseResultsLogMAR[0]);
                    string rSnellen = VisionClinicalMath.LogMARToSnellenString(_phaseResultsLogMAR[1]);
                    string bSnellen = VisionClinicalMath.LogMARToSnellenString(_phaseResultsLogMAR[2]);

                    var result = new DiagnosticResult
                    {
                        diagnosticType = DiagnosticType.VisualAcuity,
                        leftEyeLogMAR = _phaseResultsLogMAR[0],
                        rightEyeLogMAR = _phaseResultsLogMAR[1],
                        binocularLogMAR = _phaseResultsLogMAR[2],
                        snellenSummary = $"L: {lSnellen} | R: {rSnellen} | OU: {bSnellen}",
                        notes = $"Tumbling-E Visual Acuity — Left {lSnellen}, Right {rSnellen}, Binocular {bSnellen}."
                    };
                    FinishDiagnostic(result);
                    return;
                }

                StartPhase();
                return;
            }

            SpawnTumblingE();
        }

        private void SpawnTumblingE()
        {
            CleanupStimuli();
            _currentOrientation = Random.Range(0, 4);

            float heightMeters = VisionClinicalMath.LogMARToOptotypeHeightMeters(_staircase.CurrentValue, chartDistanceMeters);
            float stroke = heightMeters / 5f;

            _optotypeRoot = new GameObject("TumblingE_Optotype");
            _optotypeRoot.transform.SetParent(TestRigRoot, true);
            _optotypeRoot.transform.position = TestRigRoot.position + TestRigRoot.forward * chartDistanceMeters;
            _optotypeRoot.transform.rotation = TestRigRoot.rotation * Quaternion.Euler(0f, 0f, _currentOrientation * 90f);

            // Build standard 5x5 Snellen 'E' geometry facing right at 0 degrees
            Material blackMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Color.black };
            AddPart(_optotypeRoot.transform, new Vector3(-2f * stroke, 0f, 0f), new Vector3(stroke, heightMeters, 0.005f), blackMat); // Spine
            AddPart(_optotypeRoot.transform, new Vector3(0.5f * stroke, 2f * stroke, 0f), new Vector3(4f * stroke, stroke, 0.005f), blackMat); // Top bar
            AddPart(_optotypeRoot.transform, new Vector3(0.5f * stroke, 0f, 0f), new Vector3(4f * stroke, stroke, 0.005f), blackMat); // Mid bar
            AddPart(_optotypeRoot.transform, new Vector3(0.5f * stroke, -2f * stroke, 0f), new Vector3(4f * stroke, stroke, 0.005f), blackMat); // Bottom bar

            string eyeLabel = _phases[_phaseIndex] switch
            {
                EyeSide.Left => "Left Eye",
                EyeSide.Right => "Right Eye",
                _ => "Both Eyes"
            };
            NotifyInstruction($"Testing {eyeLabel} ({VisionClinicalMath.LogMARToSnellenString(_staircase.CurrentValue)}). Point direction of 'E'.");
        }

        private static void AddPart(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPos;
            cube.transform.localScale = scale;
            var rend = cube.GetComponent<Renderer>();
            if (rend != null) rend.material = mat;
        }

        protected override void CleanupStimuli()
        {
            if (_optotypeRoot != null) Destroy(_optotypeRoot);
        }
    }
}
