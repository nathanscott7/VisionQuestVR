using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// 3D Visual-Spatial Memory & Dichoptic Scanning Game:
    /// - Kids Mode: "Magic Creature Match"
    /// - Adults Mode: "Spatial Grid Recall"
    ///
    /// Clinical mechanism: Displays a 3x3 array of 3D tiles arranged across subtle stereoscopic depth planes,
    /// with alternating tiles routed dichoptically to Left and Right eyes. A sequence of tiles lights up;
    /// the patient recalls and selects the exact sequence, training visual working memory, sequential
    /// scanning, and binocular integration.
    /// </summary>
    public class VisualSpatialMemoryGame : BaseTherapyGame
    {
        public override string GameId => "visual_spatial_memory";
        public override string KidsTitle => "Magic Creature Match";
        public override string AdultsTitle => "Spatial Grid Recall";
        public override TherapyCategory Category => TherapyCategory.VisualSpatialMemory;
        public override string ClinicalObjective =>
            "Strengthens 3D visual-spatial working memory, sequential scanning, and binocular integration.";

        private readonly List<GameObject> _tiles = new List<GameObject>();
        private readonly List<int> _sequence = new List<int>();
        private int _sequenceLength = 3;
        private int _playbackIndex;
        private int _recallIndex;
        private float _playbackTimer;
        private bool _isPlayingSequence;
        private float _recallStepStartTime;

        protected override void OnGameStart()
        {
            _sequenceLength = 3;
            BuildSpatialGrid();
            StartNewRound();
        }

        protected override void OnGameTick(float dt)
        {
            if (_tiles.Count == 0) return;

            if (_isPlayingSequence)
            {
                _playbackTimer += dt;
                if (_playbackTimer >= 0.85f)
                {
                    _playbackTimer = 0f;
                    ResetTileColors();

                    if (_playbackIndex < _sequence.Count)
                    {
                        HighlightTile(_sequence[_playbackIndex], GetThemeAccentColor());
                        _playbackIndex++;
                    }
                    else
                    {
                        _isPlayingSequence = false;
                        _recallIndex = 0;
                        _recallStepStartTime = Time.realtimeSinceStartup;
                        EmitHudStatus($"Your turn! Repeat the {_sequence.Count}-step 3D pattern.");
                    }
                }
                return;
            }

            if (XRGazeAndControllerInput.Instance != null &&
                XRGazeAndControllerInput.Instance.GetSelectDown() &&
                XRGazeAndControllerInput.Instance.RaycastPointer(out RaycastHit hit))
            {
                int chosenIdx = _tiles.IndexOf(hit.collider.gameObject);
                if (chosenIdx < 0) return;

                float rtMs = (Time.realtimeSinceStartup - _recallStepStartTime) * 1000f;
                _recallStepStartTime = Time.realtimeSinceStartup;

                if (chosenIdx == _sequence[_recallIndex])
                {
                    HighlightTile(chosenIdx, Color.green);
                    _recallIndex++;

                    if (_recallIndex >= _sequence.Count)
                    {
                        RecordTrialOutcome(true, _sequenceLength * 60, rtMs);
                        _sequenceLength = Mathf.Min(8, _sequenceLength + 1);
                        if (ActiveRecord != null) ActiveRecord.adaptiveLevelReached = _sequenceLength;
                        EmitHudStatus($"{ThemeManager.Instance?.GetRandomFeedbackPhrase() ?? "Correct!"} Advancing to {_sequenceLength} tiles.");
                        StartNewRound();
                    }
                }
                else
                {
                    HighlightTile(chosenIdx, Color.red);
                    RecordTrialOutcome(false, 0, rtMs);
                    _sequenceLength = Mathf.Max(2, _sequenceLength - 1);
                    EmitHudStatus($"Sequence mismatch — trying {_sequenceLength} tiles.");
                    StartNewRound();
                }
            }
        }

        private void StartNewRound()
        {
            _sequence.Clear();
            for (int i = 0; i < _sequenceLength; i++)
            {
                _sequence.Add(Random.Range(0, _tiles.Count));
            }

            _playbackIndex = 0;
            _playbackTimer = 0.25f;
            _isPlayingSequence = true;
            ResetTileColors();
            EmitHudStatus($"Watch closely ({_sequenceLength} steps)...");
        }

        private void BuildSpatialGrid()
        {
            OnGameCleanup();
            Vector3 center = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;

            int idx = 0;
            for (int r = -1; r <= 1; r++)
            {
                for (int c = -1; c <= 1; c++)
                {
                    // Stagger Z-depth across columns for subtle 3D stereoscopic engagement
                    float zDepth = (c == 0) ? -0.10f : 0.08f;
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"MemoryTile_{idx}";
                    tile.transform.SetParent(ArenaRoot, true);
                    tile.transform.position = center + ArenaRoot.right * (c * 0.36f) + ArenaRoot.up * (r * 0.36f) + ArenaRoot.forward * zDepth;
                    tile.transform.localScale = new Vector3(0.24f, 0.24f, 0.05f) * GetThemeScaleMultiplier();

                    // Alternate dichoptic eye presentation on outer tiles while keeping center binocular
                    EyeSide eye = idx == 4 ? EyeSide.Both : (idx % 2 == 0 ? EyeSide.Left : EyeSide.Right);
                    tile.AddComponent<DichopticTargetTag>().SetEye(eye);
                    _tiles.Add(tile);
                    idx++;
                }
            }
            ResetTileColors();
        }

        private void ResetTileColors()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                HighlightTile(i, i % 2 == 0 ? GetThemePrimaryColor() : GetThemeSecondaryColor());
            }
        }

        private void HighlightTile(int idx, Color color)
        {
            if (idx < 0 || idx >= _tiles.Count || _tiles[idx] == null) return;
            var r = _tiles[idx].GetComponent<Renderer>();
            if (r != null)
            {
                r.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                r.material.color = color;
            }
        }

        protected override void OnGameCleanup()
        {
            foreach (var t in _tiles)
            {
                if (t != null) Destroy(t);
            }
            _tiles.Clear();
        }
    }
}
