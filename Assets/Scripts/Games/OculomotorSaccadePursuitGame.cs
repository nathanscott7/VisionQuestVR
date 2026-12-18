using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// Oculomotor Tracking Game (Smooth Pursuits, Saccades & Fixation Stability):
    /// - Kids Mode: "Firefly Forest Chase"
    /// - Adults Mode: "Vector Track Pro"
    ///
    /// Clinical mechanism: Cycles between three oculomotor training phases:
    /// 1) Smooth Pursuit along Lissajous figure-8 curves (speed adapts via staircase),
    /// 2) Rapid Saccadic Jumps across +/- 30° visual field (measures saccadic reaction time in ms),
    /// 3) Steady Fixation Hold (requires holding gaze/pointer within 3.5° for 2 seconds).
    /// </summary>
    public class OculomotorSaccadePursuitGame : BaseTherapyGame
    {
        public override string GameId => "oculomotor_saccade_pursuit";
        public override string KidsTitle => "Firefly Forest Chase";
        public override string AdultsTitle => "Vector Track Pro";
        public override TherapyCategory Category => TherapyCategory.OculomotorTracking;
        public override string ClinicalObjective =>
            "Trains smooth pursuits, rapid saccadic accuracy, fixation stability, and visual reaction time.";

        private enum Phase { SmoothPursuit, SaccadeJump, FixationHold }

        [SerializeField] private float phaseDurationSeconds = 20f;
        [SerializeField] private float gazeLockThresholdDegrees = 4.5f;

        private GameObject _targetOrb;
        private Phase _currentPhase = Phase.SmoothPursuit;
        private float _phaseTimer;
        private float _pursuitTime;
        private float _saccadeSpawnTime;
        private float _fixationAccumulated;
        private AdaptiveStaircase _speedStaircase;

        protected override void OnGameStart()
        {
            _speedStaircase = new AdaptiveStaircase(
                startValue: 1.0f,
                minValue: 0.5f,
                maxValue: 3.0f,
                initialStepSize: 0.25f,
                minStepSize: 0.1f,
                downCount: 3,
                upCount: 1,
                higherIsHarder: true);

            SpawnTargetOrb();
            EnterPhase(Phase.SmoothPursuit);
        }

        protected override void OnGameTick(float dt)
        {
            if (_targetOrb == null || XRGazeAndControllerInput.Instance == null) return;

            _phaseTimer += dt;
            Vector3 center = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;
            float angularError = XRGazeAndControllerInput.Instance.GetGazeAngularErrorDegrees(_targetOrb.transform.position);
            bool onTarget = angularError <= gazeLockThresholdDegrees;

            switch (_currentPhase)
            {
                case Phase.SmoothPursuit:
                    _pursuitTime += dt * _speedStaircase.CurrentValue;
                    float x = Mathf.Sin(_pursuitTime * 1.1f) * 0.95f;
                    float y = Mathf.Sin(_pursuitTime * 2.2f) * 0.48f;
                    _targetOrb.transform.position = center + ArenaRoot.right * x + ArenaRoot.up * y;

                    if (onTarget && Mathf.FloorToInt(_phaseTimer * 2f) != Mathf.FloorToInt((_phaseTimer - dt) * 2f))
                    {
                        RecordTrialOutcome(true, 15);
                    }
                    break;

                case Phase.SaccadeJump:
                    if (onTarget || (XRGazeAndControllerInput.Instance.GetSelectDown() &&
                                     XRGazeAndControllerInput.Instance.RaycastPointer(out RaycastHit hit) &&
                                     hit.collider.gameObject == _targetOrb))
                    {
                        float rtMs = (Time.realtimeSinceStartup - _saccadeSpawnTime) * 1000f;
                        RecordTrialOutcome(true, 80, rtMs);
                        float nextSpeed = _speedStaircase.RecordTrial(true);
                        if (ActiveRecord != null) ActiveRecord.adaptiveLevelReached = Mathf.RoundToInt(nextSpeed * 5f);
                        JumpSaccadeTarget(center);
                    }
                    else if (Time.realtimeSinceStartup - _saccadeSpawnTime > 3.5f)
                    {
                        RecordTrialOutcome(false, 0);
                        _speedStaircase.RecordTrial(false);
                        JumpSaccadeTarget(center);
                    }
                    break;

                case Phase.FixationHold:
                    if (onTarget)
                    {
                        _fixationAccumulated += dt;
                        if (_fixationAccumulated >= 2.0f)
                        {
                            _fixationAccumulated = 0f;
                            RecordTrialOutcome(true, 100);
                            JumpSaccadeTarget(center);
                        }
                    }
                    else
                    {
                        _fixationAccumulated = Mathf.Max(0f, _fixationAccumulated - dt * 0.5f);
                    }
                    break;
            }

            if (_phaseTimer >= phaseDurationSeconds)
            {
                Phase next = (Phase)(((int)_currentPhase + 1) % 3);
                EnterPhase(next);
            }
        }

        private void EnterPhase(Phase phase)
        {
            _currentPhase = phase;
            _phaseTimer = 0f;
            _fixationAccumulated = 0f;
            Vector3 center = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;

            if (phase == Phase.SaccadeJump || phase == Phase.FixationHold)
            {
                JumpSaccadeTarget(center);
            }

            string label = phase switch
            {
                Phase.SmoothPursuit => "Smooth Pursuit — Follow the target smoothly without losing lock.",
                Phase.SaccadeJump => "Saccade Jumps — Snap your eyes quickly to each new target!",
                _ => "Fixation Hold — Keep your gaze steady on the target for 2 seconds."
            };
            EmitHudStatus(label);
        }

        private void JumpSaccadeTarget(Vector3 center)
        {
            float angleX = Random.Range(-1.05f, 1.05f);
            float angleY = Random.Range(-0.55f, 0.55f);
            _targetOrb.transform.position = center + ArenaRoot.right * angleX + ArenaRoot.up * angleY;
            _saccadeSpawnTime = Time.realtimeSinceStartup;
        }

        private void SpawnTargetOrb()
        {
            OnGameCleanup();
            _targetOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _targetOrb.name = "Oculomotor_TargetOrb";
            _targetOrb.transform.SetParent(ArenaRoot, true);
            _targetOrb.transform.localScale = Vector3.one * (0.14f * GetThemeScaleMultiplier());

            var rend = _targetOrb.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                rend.material.color = GetThemePrimaryColor();
            }
        }

        protected override void OnGameCleanup()
        {
            if (_targetOrb != null) Destroy(_targetOrb);
        }
    }
}
