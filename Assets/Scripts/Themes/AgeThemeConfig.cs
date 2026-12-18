using UnityEngine;
using VisionQuestVR.Core;

namespace VisionQuestVR.Themes
{
    /// <summary>
    /// ScriptableObject defining visual, audio, and reward styling for Kids vs. Adults therapy modes.
    /// Allows every therapy game to run on the same clinical engine while adapting aesthetics and feedback.
    /// </summary>
    [CreateAssetMenu(fileName = "AgeThemeConfig", menuName = "VisionQuestVR/Age Theme Config")]
    public class AgeThemeConfig : ScriptableObject
    {
        public AgeThemeMode themeMode = AgeThemeMode.Kids;
        public string themeDisplayName = "Kids Adventure";

        [Header("Environment Palette")]
        public Color skyBackgroundColor = new Color(0.10f, 0.16f, 0.36f);
        public Color primaryTargetColor = new Color(1.0f, 0.72f, 0.15f);
        public Color secondaryTargetColor = new Color(0.25f, 0.88f, 0.75f);
        public Color accentHighlightColor = new Color(1.0f, 0.35f, 0.65f);
        public Color binocularAnchorColor = new Color(0.95f, 0.95f, 1.0f);

        [Header("Feedback & Rewards")]
        public bool enableConfettiAndStars = true;
        public bool enablePlayfulBounceAnimations = true;
        public float targetScaleMultiplier = 1.25f;
        public string[] positiveFeedbackPhrases =
        {
            "Awesome job!",
            "Super eyes!",
            "You got it!",
            "Star power!"
        };

        public static AgeThemeConfig CreateRuntimeDefault(AgeThemeMode mode)
        {
            var cfg = CreateInstance<AgeThemeConfig>();
            cfg.themeMode = mode;

            if (mode == AgeThemeMode.Kids)
            {
                cfg.themeDisplayName = "Kids Adventure";
                cfg.skyBackgroundColor = new Color(0.10f, 0.16f, 0.36f);
                cfg.primaryTargetColor = new Color(1.0f, 0.72f, 0.15f);
                cfg.secondaryTargetColor = new Color(0.25f, 0.88f, 0.75f);
                cfg.accentHighlightColor = new Color(1.0f, 0.35f, 0.65f);
                cfg.binocularAnchorColor = new Color(0.98f, 0.98f, 1.0f);
                cfg.enableConfettiAndStars = true;
                cfg.enablePlayfulBounceAnimations = true;
                cfg.targetScaleMultiplier = 1.25f;
                cfg.positiveFeedbackPhrases = new[] { "Awesome!", "Super Vision!", "Star Catch!", "Amazing Focus!" };
            }
            else
            {
                cfg.themeDisplayName = "Adults Zen Clinical";
                cfg.skyBackgroundColor = new Color(0.05f, 0.07f, 0.10f);
                cfg.primaryTargetColor = new Color(0.28f, 0.76f, 0.92f);
                cfg.secondaryTargetColor = new Color(0.55f, 0.85f, 0.72f);
                cfg.accentHighlightColor = new Color(0.92f, 0.65f, 0.35f);
                cfg.binocularAnchorColor = new Color(0.82f, 0.86f, 0.92f);
                cfg.enableConfettiAndStars = false;
                cfg.enablePlayfulBounceAnimations = false;
                cfg.targetScaleMultiplier = 1.0f;
                cfg.positiveFeedbackPhrases = new[] { "Locked", "Accurate", "Aligned", "Precision Hit" };
            }

            return cfg;
        }
    }
}
