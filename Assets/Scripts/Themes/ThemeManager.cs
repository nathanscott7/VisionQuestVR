using System;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;

namespace VisionQuestVR.Themes
{
    /// <summary>
    /// Manages switching between Kids Mode and Adults Mode across the VR Hub and all therapy games.
    /// </summary>
    public class ThemeManager : MonoBehaviour
    {
        public static ThemeManager Instance { get; private set; }

        [SerializeField] private AgeThemeConfig kidsTheme;
        [SerializeField] private AgeThemeConfig adultsTheme;

        public AgeThemeConfig ActiveTheme { get; private set; }
        public AgeThemeMode CurrentMode => ActiveTheme != null ? ActiveTheme.themeMode : AgeThemeMode.Kids;

        public event Action<AgeThemeConfig> OnThemeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (kidsTheme == null) kidsTheme = AgeThemeConfig.CreateRuntimeDefault(AgeThemeMode.Kids);
            if (adultsTheme == null) adultsTheme = AgeThemeConfig.CreateRuntimeDefault(AgeThemeMode.Adults);

            SetTheme(AgeThemeMode.Kids);
        }

        private void Start()
        {
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.OnActivePatientChanged += HandlePatientChanged;
                if (SessionManager.Instance.ActivePatient != null)
                {
                    SetTheme(SessionManager.Instance.ActivePatient.preferredTheme);
                }
            }
        }

        private void OnDestroy()
        {
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.OnActivePatientChanged -= HandlePatientChanged;
            }
        }

        private void HandlePatientChanged(PatientProfile profile)
        {
            if (profile != null)
            {
                SetTheme(profile.preferredTheme);
            }
        }

        public void SetTheme(AgeThemeMode mode)
        {
            ActiveTheme = mode == AgeThemeMode.Kids ? kidsTheme : adultsTheme;
            if (Camera.main != null && ActiveTheme != null)
            {
                Camera.main.backgroundColor = ActiveTheme.skyBackgroundColor;
            }
            OnThemeChanged?.Invoke(ActiveTheme);
        }

        public void ToggleTheme()
        {
            SetTheme(CurrentMode == AgeThemeMode.Kids ? AgeThemeMode.Adults : AgeThemeMode.Kids);
        }

        public string GetRandomFeedbackPhrase()
        {
            if (ActiveTheme == null || ActiveTheme.positiveFeedbackPhrases == null || ActiveTheme.positiveFeedbackPhrases.Length == 0)
            {
                return "Good!";
            }
            return ActiveTheme.positiveFeedbackPhrases[UnityEngine.Random.Range(0, ActiveTheme.positiveFeedbackPhrases.Length)];
        }
    }
}
