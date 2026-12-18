using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.XR;

namespace VisionQuestVR.Diagnostics
{
    /// <summary>
    /// Virtual Maddox Rod / Dichoptic Phoria Alignment Diagnostic.
    /// Left eye sees a stationary central crosshair; Right eye sees a movable glowing dot.
    /// The patient uses the thumbstick/WASD to place the dot directly on the center of the crosshair.
    /// The residual offset is converted into Horizontal (Eso/Exo) and Vertical (Hyper/Hypo) phoria in Prism Diopters (Δ).
    /// </summary>
    public class PhoriaAlignmentDiagnostic : BaseDiagnosticModule
    {
        public override DiagnosticType DiagnosticType => DiagnosticType.PhoriaAlignment;
        public override string DisplayTitle => "Binocular Phoria & Alignment (Maddox VR)";
        public override string PatientInstruction =>
            "Use the thumbstick (or arrow keys) to move the glowing dot directly onto the center of the cross, then press Trigger.";

        [SerializeField] private float testDistanceMeters = 2.0f;
        [SerializeField] private float moveSpeedMetersPerSec = 0.25f;

        private GameObject _crosshairRoot;
        private GameObject _movableDot;
        private Vector3 _centerPos;
        private Vector2 _dotOffsetMeters;

        public override void BeginDiagnostic(Transform anchorRoot)
        {
            base.BeginDiagnostic(anchorRoot);
            _centerPos = TestRigRoot.position + TestRigRoot.forward * testDistanceMeters;
            // Start with a slight randomized offset so the patient must actively align
            _dotOffsetMeters = new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(-0.12f, 0.12f));
            SpawnAlignmentStimuli();
        }

        private void Update()
        {
            if (!IsRunning || XRGazeAndControllerInput.Instance == null || _movableDot == null) return;

            Vector2 input = XRGazeAndControllerInput.Instance.GetPrimary2DAxis();
            _dotOffsetMeters += input * (moveSpeedMetersPerSec * Time.deltaTime);
            _dotOffsetMeters.x = Mathf.Clamp(_dotOffsetMeters.x, -0.60f, 0.60f);
            _dotOffsetMeters.y = Mathf.Clamp(_dotOffsetMeters.y, -0.40f, 0.40f);

            _movableDot.transform.position =
                _centerPos + TestRigRoot.right * _dotOffsetMeters.x + TestRigRoot.up * _dotOffsetMeters.y;

            if (XRGazeAndControllerInput.Instance.GetSelectDown())
            {
                // Convert displacement at testDistanceMeters to Prism Diopters (1 Δ = 1cm at 1m)
                float horizDelta = (_dotOffsetMeters.x / testDistanceMeters) * 100f;
                float vertDelta = (_dotOffsetMeters.y / testDistanceMeters) * 100f;

                string hLabel = horizDelta > 0.5f ? $"{horizDelta:F1}Δ Esophoria"
                    : horizDelta < -0.5f ? $"{Mathf.Abs(horizDelta):F1}Δ Exophoria"
                    : "Orthophoric (Horizontal)";

                string vLabel = Mathf.Abs(vertDelta) > 0.5f
                    ? $"{Mathf.Abs(vertDelta):F1}Δ {(vertDelta > 0 ? "R-Hyper" : "L-Hyper")}"
                    : "Orthophoric (Vertical)";

                var result = new DiagnosticResult
                {
                    diagnosticType = DiagnosticType.PhoriaAlignment,
                    horizontalPhoriaDelta = horizDelta,
                    verticalPhoriaDelta = vertDelta,
                    notes = $"Phoria Alignment: {hLabel}, {vLabel}."
                };

                FinishDiagnostic(result);
            }
        }

        private void SpawnAlignmentStimuli()
        {
            CleanupStimuli();

            _crosshairRoot = new GameObject("Phoria_LeftEye_Crosshair");
            _crosshairRoot.transform.SetParent(TestRigRoot, true);
            _crosshairRoot.transform.position = _centerPos;
            _crosshairRoot.transform.rotation = TestRigRoot.rotation;

            CreateBar(_crosshairRoot.transform, new Vector3(0.28f, 0.012f, 0.01f), new Color(0.2f, 0.9f, 0.4f));
            CreateBar(_crosshairRoot.transform, new Vector3(0.012f, 0.28f, 0.01f), new Color(0.2f, 0.9f, 0.4f));
            _crosshairRoot.AddComponent<DichopticTargetTag>().SetEye(EyeSide.Left);

            _movableDot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _movableDot.name = "Phoria_RightEye_Dot";
            _movableDot.transform.SetParent(TestRigRoot, true);
            _movableDot.transform.localScale = Vector3.one * 0.036f;
            var rend = _movableDot.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                rend.material.color = new Color(1.0f, 0.25f, 0.25f);
            }
            _movableDot.AddComponent<DichopticTargetTag>().SetEye(EyeSide.Right);
        }

        private static void CreateBar(Transform parent, Vector3 scale, Color color)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.transform.SetParent(parent, false);
            bar.transform.localScale = scale;
            var rend = bar.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                rend.material.color = color;
            }
        }

        protected override void CleanupStimuli()
        {
            if (_crosshairRoot != null) Destroy(_crosshairRoot);
            if (_movableDot != null) Destroy(_movableDot);
        }
    }
}
