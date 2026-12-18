using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// Stereopsis & Fine 3D Depth Discrimination Game:
    /// - Kids Mode: "Starfish Reef Catch"
    /// - Adults Mode: "Depth Matrix"
    ///
    /// Clinical mechanism: Spawns a 3x2 grid of angular-size-compensated targets (zero monocular size cues).
    /// One target floats closer (crossed disparity) or farther (uncrossed disparity) by an adaptive arcsecond threshold.
    /// Patient selects the target that pops out closest in 3D space.
    /// </summary>
    public class StereoDepthCatcherGame : BaseTherapyGame
    {
        public override string GameId => "stereo_depth_catcher";
        public override string KidsTitle => "Starfish Reef Catch";
        public override string AdultsTitle => "Depth Matrix";
        public override TherapyCategory Category => TherapyCategory.StereopsisDepth;
        public override string ClinicalObjective =>
            "Trains fine stereoscopic depth perception from 600\" down to 20\" arcseconds without monocular cues.";

        private readonly List<GameObject> _targets = new List<GameObject>();
        private AdaptiveStaircase _disparityStaircase;
        private int _closestTargetIndex;
        private float _roundStartTime;
        private float _bestArcSec = 600f;

        protected override void OnGameStart()
        {
            _bestArcSec = 600f;
            _disparityStaircase = new AdaptiveStaircase(
                startValue: 400f,
                minValue: 20f,
                maxValue: 800f,
                initialStepSize: 80f,
                minStepSize: 15f,
                downCount: 2,
                upCount: 1,
                higherIsHarder: false);

            SpawnDepthGrid();
        }

        protected override void OnGameTick(float dt)
        {
            if (XRGazeAndControllerInput.Instance == null) return;

            if (XRGazeAndControllerInput.Instance.GetSelectDown() &&
                XRGazeAndControllerInput.Instance.RaycastPointer(out RaycastHit hit))
            {
                int idx = _targets.IndexOf(hit.collider.gameObject);
                if (idx >= 0)
                {
                    bool correct = idx == _closestTargetIndex;
                    float rtMs = (Time.realtimeSinceStartup - _roundStartTime) * 1000f;

                    if (correct && _disparityStaircase.CurrentValue < _bestArcSec)
                    {
                        _bestArcSec = _disparityStaircase.CurrentValue;
                        if (ActiveRecord != null) ActiveRecord.bestStereoArcSeconds = _bestArcSec;
                    }

                    RecordTrialOutcome(correct, correct ? 120 : 0, rtMs);
                    float nextArcSec = _disparityStaircase.RecordTrial(correct);
                    if (ActiveRecord != null)
                    {
                        ActiveRecord.adaptiveLevelReached = Mathf.RoundToInt(Mathf.Clamp((800f - nextArcSec) / 40f, 1f, 20f));
                    }

                    string msg = correct
                        ? $"{ThemeManager.Instance?.GetRandomFeedbackPhrase() ?? "Nice!"} Next depth: {Mathf.RoundToInt(nextArcSec)}\""
                        : $"Try again — stepping to {Mathf.RoundToInt(nextArcSec)}\" depth.";
                    EmitHudStatus(msg);

                    SpawnDepthGrid();
                }
            }
        }

        private void SpawnDepthGrid()
        {
            OnGameCleanup();
            _roundStartTime = Time.realtimeSinceStartup;
            _closestTargetIndex = Random.Range(0, 6);

            float ipdMm = SessionManager.Instance?.ActivePatient?.ipdMillimeters ?? 63f;
            float depthOffset = VisionClinicalMath.StereoArcSecondsToDepthOffsetMeters(
                _disparityStaircase.CurrentValue, arenaDistanceMeters, ipdMm);

            Vector3 center = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;
            float baseRadius = 0.085f * GetThemeScaleMultiplier();

            int idx = 0;
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    float x = (c - 1) * 0.42f;
                    float y = (r == 0 ? 0.22f : -0.22f);
                    float zShift = (idx == _closestTargetIndex) ? depthOffset : 0f;
                    float actualDist = arenaDistanceMeters - zShift;
                    // Angular size compensation removes monocular size cheat
                    float radius = baseRadius * (actualDist / arenaDistanceMeters);

                    GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    obj.name = $"DepthTarget_{idx}";
                    obj.transform.SetParent(ArenaRoot, true);
                    obj.transform.position = center + ArenaRoot.right * x + ArenaRoot.up * y - ArenaRoot.forward * zShift;
                    obj.transform.localScale = Vector3.one * (radius * 2f);

                    var rend = obj.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        rend.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        rend.material.color = (idx % 2 == 0) ? GetThemePrimaryColor() : GetThemeSecondaryColor();
                    }

                    _targets.Add(obj);
                    idx++;
                }
            }

            EmitHudStatus($"Select the CLOSEST 3D target ({Mathf.RoundToInt(_disparityStaircase.CurrentValue)}\" arcsec).");
        }

        protected override void OnGameCleanup()
        {
            foreach (var t in _targets)
            {
                if (t != null) Destroy(t);
            }
            _targets.Clear();
        }
    }
}
