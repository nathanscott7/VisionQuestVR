using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Diagnostics;
using VisionQuestVR.Games;
using VisionQuestVR.Themes;

namespace VisionQuestVR.UI
{
    /// <summary>
    /// Central VR Hub & Activity Coordinator.
    /// Manages launching any registered Therapy Game or Diagnostic Module, switching Kids/Adults themes,
    /// and broadcasting live HUD status text to world-space VR canvases or the Clinician Dashboard.
    /// </summary>
    public class VRHubMenuController : MonoBehaviour
    {
        public static VRHubMenuController Instance { get; private set; }

        [Header("Anchor & Registered Modules")]
        [SerializeField] private Transform activityAnchorRoot;
        [SerializeField] private List<BaseTherapyGame> therapyGames = new List<BaseTherapyGame>();
        [SerializeField] private List<BaseDiagnosticModule> diagnosticModules = new List<BaseDiagnosticModule>();

        public BaseTherapyGame ActiveGame { get; private set; }
        public BaseDiagnosticModule ActiveDiagnostic { get; private set; }
        public string LatestStatusMessage { get; private set; } = "Welcome to VisionQuest VR. Select a diagnostic or therapy game.";

        public IReadOnlyList<BaseTherapyGame> TherapyGames => therapyGames;
        public IReadOnlyList<BaseDiagnosticModule> DiagnosticModules => diagnosticModules;

        public event Action<string> OnStatusMessageChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (activityAnchorRoot == null) activityAnchorRoot = transform;

            if (therapyGames.Count == 0)
            {
                therapyGames.AddRange(GetComponentsInChildren<BaseTherapyGame>(true));
            }
            if (diagnosticModules.Count == 0)
            {
                diagnosticModules.AddRange(GetComponentsInChildren<BaseDiagnosticModule>(true));
            }
        }

        public void LaunchGame(string gameId, float? customDurationSeconds = null)
        {
            StopCurrentActivity();

            var game = therapyGames.FirstOrDefault(g => g != null && g.GameId == gameId);
            if (game == null)
            {
                SetStatus($"Therapy game '{gameId}' not found.");
                return;
            }

            ActiveGame = game;
            ActiveGame.OnHudStatusChanged += SetStatus;
            ActiveGame.OnGameFinished += HandleGameFinished;
            ActiveGame.StartGame(activityAnchorRoot, customDurationSeconds);
        }

        public void LaunchDiagnostic(DiagnosticType type)
        {
            StopCurrentActivity();

            var diag = diagnosticModules.FirstOrDefault(d => d != null && d.DiagnosticType == type);
            if (diag == null)
            {
                SetStatus($"Diagnostic '{type}' not found.");
                return;
            }

            ActiveDiagnostic = diag;
            ActiveDiagnostic.OnInstructionUpdated += SetStatus;
            ActiveDiagnostic.OnCompleted += HandleDiagnosticCompleted;
            ActiveDiagnostic.BeginDiagnostic(activityAnchorRoot);
        }

        public void StopCurrentActivity()
        {
            if (ActiveGame != null)
            {
                ActiveGame.OnHudStatusChanged -= SetStatus;
                ActiveGame.OnGameFinished -= HandleGameFinished;
                if (ActiveGame.IsPlaying) ActiveGame.StopGame();
                ActiveGame = null;
            }

            if (ActiveDiagnostic != null)
            {
                ActiveDiagnostic.OnInstructionUpdated -= SetStatus;
                ActiveDiagnostic.OnCompleted -= HandleDiagnosticCompleted;
                if (ActiveDiagnostic.IsRunning) ActiveDiagnostic.CancelDiagnostic();
                ActiveDiagnostic = null;
            }
        }

        public void ToggleAgeTheme()
        {
            ThemeManager.Instance?.ToggleTheme();
            SetStatus($"Switched to {ThemeManager.Instance?.ActiveTheme?.themeDisplayName ?? "Default"} mode.");
        }

        private void HandleGameFinished(TherapySessionRecord record)
        {
            SetStatus($"Completed {record.gameTitle}! Score: {record.score} | Accuracy: {record.accuracyPercent:F0}%");
            if (ActiveGame != null)
            {
                ActiveGame.OnHudStatusChanged -= SetStatus;
                ActiveGame.OnGameFinished -= HandleGameFinished;
                ActiveGame = null;
            }
        }

        private void HandleDiagnosticCompleted(DiagnosticResult result)
        {
            SetStatus($"Diagnostic Saved: {result.notes}");
            if (ActiveDiagnostic != null)
            {
                ActiveDiagnostic.OnInstructionUpdated -= SetStatus;
                ActiveDiagnostic.OnCompleted -= HandleDiagnosticCompleted;
                ActiveDiagnostic = null;
            }
        }

        private void SetStatus(string message)
        {
            LatestStatusMessage = message;
            OnStatusMessageChanged?.Invoke(message);
        }
    }
}
