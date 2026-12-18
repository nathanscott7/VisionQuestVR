using System;
using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;
using VisionQuestVR.Themes;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// Abstract base class shared by all VisionQuestVR therapy games.
    /// Handles session timing, eye-strain break reminders, dual-age naming/styling,
    /// telemetry aggregation, and automatic persistence to SessionManager.
    /// </summary>
    public abstract class BaseTherapyGame : MonoBehaviour
    {
        public abstract string GameId { get; }
        public abstract string KidsTitle { get; }
        public abstract string AdultsTitle { get; }
        public abstract TherapyCategory Category { get; }
        public abstract string ClinicalObjective { get; }

        [Header("Session Defaults")]
        [SerializeField] protected float defaultSessionDurationSeconds = 180f; // 3-minute clinical block
        [SerializeField] protected float arenaDistanceMeters = 2.5f;

        public bool IsPlaying { get; protected set; }
        public bool IsPaused { get; protected set; }
        public float ElapsedSeconds { get; protected set; }
        public float RemainingSeconds => Mathf.Max(0f, defaultSessionDurationSeconds - ElapsedSeconds);

        public string ActiveDisplayTitle =>
            (ThemeManager.Instance != null && ThemeManager.Instance.CurrentMode == AgeThemeMode.Adults)
                ? AdultsTitle
                : KidsTitle;

        public event Action<string> OnHudStatusChanged;
        public event Action<int> OnScoreChanged;
        public event Action<TherapySessionRecord> OnGameFinished;

        protected Transform ArenaRoot;
        protected TherapySessionRecord ActiveRecord;
        protected readonly List<float> ReactionTimesMs = new List<float>();

        public virtual void StartGame(Transform arenaAnchor, float? customDurationSeconds = null)
        {
            ArenaRoot = arenaAnchor != null ? arenaAnchor : transform;
            if (customDurationSeconds.HasValue && customDurationSeconds.Value > 10f)
            {
                defaultSessionDurationSeconds = customDurationSeconds.Value;
            }

            ElapsedSeconds = 0f;
            IsPlaying = true;
            IsPaused = false;
            ReactionTimesMs.Clear();

            AgeThemeMode mode = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentMode : AgeThemeMode.Kids;
            ActiveRecord = SessionManager.Instance != null
                ? SessionManager.Instance.BeginTherapySession(GameId, ActiveDisplayTitle, Category, mode)
                : new TherapySessionRecord { gameId = GameId, gameTitle = ActiveDisplayTitle, category = Category, themeUsed = mode };

            OnGameStart();
            EmitHudStatus($"{ActiveDisplayTitle} — Ready!");
        }

        public virtual void SetPaused(bool paused)
        {
            IsPaused = paused;
            EmitHudStatus(paused ? "Paused — Take a brief eye rest." : $"{ActiveDisplayTitle} — Resumed");
        }

        public virtual void StopGame()
        {
            if (!IsPlaying) return;
            IsPlaying = false;

            if (ReactionTimesMs.Count > 0 && ActiveRecord != null)
            {
                float sum = 0f;
                foreach (float rt in ReactionTimesMs) sum += rt;
                ActiveRecord.averageReactionTimeMs = sum / ReactionTimesMs.Count;
            }

            OnGameCleanup();

            if (SessionManager.Instance != null && ActiveRecord != null)
            {
                SessionManager.Instance.CompleteTherapySession(ActiveRecord);
            }

            OnGameFinished?.Invoke(ActiveRecord);
        }

        protected virtual void Update()
        {
            if (!IsPlaying || IsPaused) return;

            ElapsedSeconds += Time.deltaTime;
            OnGameTick(Time.deltaTime);

            if (ElapsedSeconds >= defaultSessionDurationSeconds)
            {
                StopGame();
            }
        }

        protected void RecordTrialOutcome(bool correct, int scoreDelta = 0, float reactionTimeMs = -1f)
        {
            if (ActiveRecord == null) return;
            ActiveRecord.trialsAttempted++;
            if (correct) ActiveRecord.trialsCorrect++;
            if (scoreDelta != 0)
            {
                ActiveRecord.score = Mathf.Max(0, ActiveRecord.score + scoreDelta);
                OnScoreChanged?.Invoke(ActiveRecord.score);
            }
            if (reactionTimeMs > 0f)
            {
                ReactionTimesMs.Add(reactionTimeMs);
            }
        }

        protected void EmitHudStatus(string status) => OnHudStatusChanged?.Invoke(status);

        protected Color GetThemePrimaryColor() =>
            ThemeManager.Instance?.ActiveTheme != null ? ThemeManager.Instance.ActiveTheme.primaryTargetColor : Color.cyan;

        protected Color GetThemeSecondaryColor() =>
            ThemeManager.Instance?.ActiveTheme != null ? ThemeManager.Instance.ActiveTheme.secondaryTargetColor : Color.yellow;

        protected Color GetThemeAccentColor() =>
            ThemeManager.Instance?.ActiveTheme != null ? ThemeManager.Instance.ActiveTheme.accentHighlightColor : Color.magenta;

        protected float GetThemeScaleMultiplier() =>
            ThemeManager.Instance?.ActiveTheme != null ? ThemeManager.Instance.ActiveTheme.targetScaleMultiplier : 1f;

        protected abstract void OnGameStart();
        protected abstract void OnGameTick(float deltaTime);
        protected abstract void OnGameCleanup();
    }
}
