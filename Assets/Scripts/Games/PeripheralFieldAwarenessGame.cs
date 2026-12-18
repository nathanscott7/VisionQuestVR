using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// Peripheral Awareness & Visual Field Expansion Game:
    /// - Kids Mode: "Galaxy Defender"
    /// - Adults Mode: "Perimeter Pulse"
    ///
    /// Clinical mechanism: Patient maintains central fixation on a glowing anchor ring while peripheral
    /// targets flash across 4 quadrants (Top-Left, Top-Right, Bottom-Left, Bottom-Right) at eccentricities
    /// from 15° to 50°. Records per-quadrant accuracy (visual field heatmap) and reaction time.
    /// </summary>
    public class PeripheralFieldAwarenessGame : BaseTherapyGame
    {
        public override string GameId => "peripheral_field_awareness";
        public override string KidsTitle => "Galaxy Defender";
        public override string AdultsTitle => "Perimeter Pulse";
        public override TherapyCategory Category => TherapyCategory.PeripheralField;
        public override string ClinicalObjective =>
            "Expands functional peripheral visual field, divided attention, and quadrant reaction speed.";

        [SerializeField] private float targetLifetimeSeconds = 2.6f;

        private GameObject _centralFixationAnchor;
        private GameObject _peripheralTarget;
        private int _activeQuadrant; // 0=TL, 1=TR, 2=BL, 3=BR
        private float _targetSpawnTime;
        private readonly int[] _quadrantAttempts = new int[4];
        private readonly int[] _quadrantHits = new int[4];
        private AdaptiveStaircase _eccentricityStaircase;

        protected override void OnGameStart()
        {
            for (int i = 0; i < 4; i++)
            {
                _quadrantAttempts[i] = 0;
                _quadrantHits[i] = 0;
            }

            _eccentricityStaircase = new AdaptiveStaircase(
                startValue: 18f, // degrees from center
                minValue: 12f,
                maxValue: 50f,
                initialStepSize: 5f,
                minStepSize: 2f,
                downCount: 2,
                upCount: 1,
                higherIsHarder: true);

            BuildCentralAnchor();
            SpawnPeripheralTarget();
        }

        protected override void OnGameTick(float dt)
        {
            if (_peripheralTarget == null || XRGazeAndControllerInput.Instance == null) return;

            bool hitByPointer = XRGazeAndControllerInput.Instance.GetSelectDown() &&
                                XRGazeAndControllerInput.Instance.RaycastPointer(out RaycastHit hit) &&
                                hit.collider.gameObject == _peripheralTarget;

            // Also allow directional thumbstick response toward the quadrant while keeping head/eyes centered
            Vector2 stick = XRGazeAndControllerInput.Instance.GetPrimary2DAxis();
            bool hitByQuadrantStick = stick.magnitude > 0.7f && MatchesQuadrant(stick, _activeQuadrant);

            if (hitByPointer || hitByQuadrantStick)
            {
                float rtMs = (Time.realtimeSinceStartup - _targetSpawnTime) * 1000f;
                _quadrantAttempts[_activeQuadrant]++;
                _quadrantHits[_activeQuadrant]++;
                UpdateQuadrantTelemetry();

                RecordTrialOutcome(true, 100, rtMs);
                float nextDeg = _eccentricityStaircase.RecordTrial(true);
                if (ActiveRecord != null) ActiveRecord.adaptiveLevelReached = Mathf.RoundToInt(nextDeg);

                EmitHudStatus($"{ThemeManager.Instance?.GetRandomFeedbackPhrase() ?? "Detected!"} Eccentricity: {Mathf.RoundToInt(nextDeg)}°");
                SpawnPeripheralTarget();
            }
            else if (Time.realtimeSinceStartup - _targetSpawnTime >= targetLifetimeSeconds)
            {
                _quadrantAttempts[_activeQuadrant]++;
                UpdateQuadrantTelemetry();
                RecordTrialOutcome(false, 0);
                _eccentricityStaircase.RecordTrial(false);
                EmitHudStatus("Missed peripheral flash — stay centered and scan wide!");
                SpawnPeripheralTarget();
            }
        }

        private void BuildCentralAnchor()
        {
            _centralFixationAnchor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _centralFixationAnchor.name = "Peripheral_CentralAnchor";
            _centralFixationAnchor.transform.SetParent(ArenaRoot, true);
            _centralFixationAnchor.transform.position = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;
            _centralFixationAnchor.transform.localScale = Vector3.one * 0.08f;

            var rend = _centralFixationAnchor.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                rend.material.color = Color.white;
            }
        }

        private void SpawnPeripheralTarget()
        {
            if (_peripheralTarget != null) Destroy(_peripheralTarget);

            _activeQuadrant = Random.Range(0, 4);
            _targetSpawnTime = Time.realtimeSinceStartup;

            float deg = _eccentricityStaircase.CurrentValue;
            float rad = deg * Mathf.Deg2Rad;
            float offsetMag = Mathf.Tan(rad) * arenaDistanceMeters * 0.707f;

            float signX = (_activeQuadrant == 1 || _activeQuadrant == 3) ? 1f : -1f;
            float signY = (_activeQuadrant == 0 || _activeQuadrant == 1) ? 1f : -1f;

            Vector3 center = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;
            _peripheralTarget = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _peripheralTarget.name = $"PeripheralTarget_Q{_activeQuadrant}";
            _peripheralTarget.transform.SetParent(ArenaRoot, true);
            _peripheralTarget.transform.position = center + ArenaRoot.right * (signX * offsetMag) + ArenaRoot.up * (signY * offsetMag);
            _peripheralTarget.transform.localScale = Vector3.one * (0.16f * GetThemeScaleMultiplier());

            var rend = _peripheralTarget.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                rend.material.color = GetThemeAccentColor();
            }
        }

        private static bool MatchesQuadrant(Vector2 dir, int quadrant)
        {
            return quadrant switch
            {
                0 => dir.x < -0.25f && dir.y > 0.25f,  // Top-Left
                1 => dir.x > 0.25f && dir.y > 0.25f,   // Top-Right
                2 => dir.x < -0.25f && dir.y < -0.25f, // Bottom-Left
                3 => dir.x > 0.25f && dir.y < -0.25f,  // Bottom-Right
                _ => false
            };
        }

        private void UpdateQuadrantTelemetry()
        {
            if (ActiveRecord == null) return;
            for (int i = 0; i < 4; i++)
            {
                ActiveRecord.peripheralQuadrantAccuracy[i] = _quadrantAttempts[i] > 0
                    ? (100f * _quadrantHits[i] / _quadrantAttempts[i])
                    : 0f;
            }
        }

        protected override void OnGameCleanup()
        {
            if (_centralFixationAnchor != null) Destroy(_centralFixationAnchor);
            if (_peripheralTarget != null) Destroy(_peripheralTarget);
        }
    }
}
