using System.Collections.Generic;
using VisionQuestVR.Core;

namespace VisionQuestVR.Data
{
    /// <summary>
    /// Built-in optometric starting presets that clinicians can apply to any patient profile in one click.
    /// </summary>
    public static class ClinicianPresetLibrary
    {
        public static List<ClinicianPreset> GetDefaultPresets()
        {
            return new List<ClinicianPreset>
            {
                new ClinicianPreset
                {
                    presetId = "amblyopia_left_moderate",
                    name = "Amblyopia — Left Eye (Moderate)",
                    description = "Reduces right (fellow) eye contrast to 40% with gentle anti-suppression flicker on left eye.",
                    defaultTheme = AgeThemeMode.Kids,
                    leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left, contrast = 1.0f, brightness = 1.05f, isAmblyopicEye = true, enableAntiSuppressionFlicker = true, flickerHz = 6f },
                    rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right, contrast = 0.40f, brightness = 0.85f, blurSigma = 0.5f },
                    recommendedGameIds = new List<string> { "dichoptic_brick_breaker", "stereo_depth_catcher", "visual_spatial_memory" }
                },
                new ClinicianPreset
                {
                    presetId = "amblyopia_right_mild",
                    name = "Amblyopia — Right Eye (Mild)",
                    description = "Reduces left (fellow) eye contrast to 70% for mild suppression break and binocular integration.",
                    defaultTheme = AgeThemeMode.Kids,
                    leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left, contrast = 0.70f, brightness = 0.95f },
                    rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right, contrast = 1.0f, brightness = 1.0f, isAmblyopicEye = true },
                    recommendedGameIds = new List<string> { "dichoptic_brick_breaker", "vergence_target_fusion", "stereo_depth_catcher" }
                },
                new ClinicianPreset
                {
                    presetId = "convergence_insufficiency",
                    name = "Convergence Insufficiency (CI)",
                    description = "Balanced binocular contrast; emphasizes Base-Out vergence fusion and stereoscopic depth.",
                    defaultTheme = AgeThemeMode.Adults,
                    leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left, contrast = 1.0f, brightness = 1.0f },
                    rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right, contrast = 1.0f, brightness = 1.0f },
                    recommendedGameIds = new List<string> { "vergence_target_fusion", "stereo_depth_catcher" }
                },
                new ClinicianPreset
                {
                    presetId = "post_concussion_oculomotor",
                    name = "Post-Concussion / Neuro-Optometric",
                    description = "Softened luminance (80%) for photophobia comfort; focuses on smooth pursuits, saccades, and peripheral awareness.",
                    defaultTheme = AgeThemeMode.Adults,
                    leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left, contrast = 0.90f, brightness = 0.80f },
                    rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right, contrast = 0.90f, brightness = 0.80f },
                    recommendedGameIds = new List<string> { "oculomotor_saccade_pursuit", "peripheral_field_awareness", "visual_spatial_memory" }
                },
                new ClinicianPreset
                {
                    presetId = "sports_vision_adult",
                    name = "Adult Sports & Performance Vision",
                    description = "Full binocular clarity targeting high-speed saccades, peripheral reaction, and fine stereoacuity.",
                    defaultTheme = AgeThemeMode.Adults,
                    leftEye = new EyeOpticalProfile { eyeSide = EyeSide.Left, contrast = 1.05f, brightness = 1.0f },
                    rightEye = new EyeOpticalProfile { eyeSide = EyeSide.Right, contrast = 1.05f, brightness = 1.0f },
                    recommendedGameIds = new List<string> { "oculomotor_saccade_pursuit", "peripheral_field_awareness", "stereo_depth_catcher" }
                }
            };
        }

        public static void ApplyPresetToPatient(PatientProfile patient, ClinicianPreset preset)
        {
            if (patient == null || preset == null) return;
            patient.preferredTheme = preset.defaultTheme;
            patient.leftEye = preset.leftEye.Clone();
            patient.rightEye = preset.rightEye.Clone();
            patient.prescribedGameIds = new List<string>(preset.recommendedGameIds);
        }
    }
}
