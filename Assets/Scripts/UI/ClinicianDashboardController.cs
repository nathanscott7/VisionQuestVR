using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.UI
{
    /// <summary>
    /// Desktop Clinician Companion Dashboard (visible on the therapist's monitor while the patient wears the VR headset).
    /// Provides real-time per-eye contrast/brightness/blur/prism overrides, patient profile switching,
    /// clinical preset application, remote game/diagnostic launching, session history inspection, and CSV export.
    /// </summary>
    public class ClinicianDashboardController : MonoBehaviour
    {
        [SerializeField] private bool showDashboardOnDesktop = true;
        [SerializeField] private KeyCode toggleDashboardKey = KeyCode.Tab;

        private Vector2 _scrollPos;
        private string _newPatientName = string.Empty;
        private int _newPatientAge = 10;
        private string _lastExportMessage = string.Empty;
        private int _selectedTab; // 0=Live Controls, 1=Activities, 2=Profiles & Presets, 3=History & Reports
        private readonly string[] _tabLabels = { "Live Optics", "Diagnostics & Games", "Patients & Presets", "History & CSV" };
        private List<ClinicianPreset> _presets;

        private void Start()
        {
            _presets = ClinicianPresetLibrary.GetDefaultPresets();
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleDashboardKey))
            {
                showDashboardOnDesktop = !showDashboardOnDesktop;
            }
        }

        private void OnGUI()
        {
            if (!showDashboardOnDesktop) return;

            GUI.Box(new Rect(14, 14, 460, Screen.height - 28), "VisionQuest VR — Clinician Companion Dashboard");
            GUILayout.BeginArea(new Rect(24, 44, 440, Screen.height - 68));

            DrawHeaderBar();
            _selectedTab = GUILayout.Toolbar(_selectedTab, _tabLabels);
            GUILayout.Space(8);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);
            switch (_selectedTab)
            {
                case 0: DrawLiveOpticsTab(); break;
                case 1: DrawActivitiesTab(); break;
                case 2: DrawPatientsAndPresetsTab(); break;
                case 3: DrawHistoryAndReportsTab(); break;
            }
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        private void DrawHeaderBar()
        {
            var patient = SessionManager.Instance?.ActivePatient;
            string modeStr = ThemeManager.Instance?.CurrentMode.ToString() ?? "Kids";
            GUILayout.Label($"<b>Patient:</b> {patient?.displayName ?? "None"}  |  <b>Mode:</b> {modeStr}");
            if (VRHubMenuController.Instance != null)
            {
                GUILayout.Label($"<i>Status: {VRHubMenuController.Instance.LatestStatusMessage}</i>");
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Toggle Kids / Adults Mode"))
            {
                VRHubMenuController.Instance?.ToggleAgeTheme();
            }
            if (GUILayout.Button("Stop Active Exercise"))
            {
                VRHubMenuController.Instance?.StopCurrentActivity();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        private void DrawLiveOpticsTab()
        {
            var ctrl = DichopticRenderController.Instance;
            if (ctrl == null)
            {
                GUILayout.Label("DichopticRenderController not present in scene.");
                return;
            }

            DrawEyeOpticsPanel("Left Eye (OS)", EyeSide.Left, ctrl.LeftProfile, ctrl);
            GUILayout.Space(10);
            DrawEyeOpticsPanel("Right Eye (OD)", EyeSide.Right, ctrl.RightProfile, ctrl);

            GUILayout.Space(10);
            if (GUILayout.Button("Save Live Optics to Patient Profile"))
            {
                var p = SessionManager.Instance?.ActivePatient;
                if (p != null)
                {
                    p.leftEye = ctrl.LeftProfile.Clone();
                    p.rightEye = ctrl.RightProfile.Clone();
                    SessionManager.Instance.SaveActivePatientChanges();
                }
            }
        }

        private static void DrawEyeOpticsPanel(string title, EyeSide side, EyeOpticalProfile eye, DichopticRenderController ctrl)
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label($"<b>{title}</b>");

            GUILayout.Label($"Contrast: {eye.contrast:P0}");
            float newContrast = GUILayout.HorizontalSlider(eye.contrast, 0.05f, 1.50f);
            if (!Mathf.Approximately(newContrast, eye.contrast)) ctrl.SetEyeContrast(side, newContrast);

            GUILayout.Label($"Brightness: {eye.brightness:P0}");
            float newBright = GUILayout.HorizontalSlider(eye.brightness, 0.10f, 1.50f);
            if (!Mathf.Approximately(newBright, eye.brightness)) ctrl.SetEyeBrightness(side, newBright);

            GUILayout.Label($"Penalization Blur: {eye.blurSigma:F2}");
            float newBlur = GUILayout.HorizontalSlider(eye.blurSigma, 0f, 4.0f);
            if (!Mathf.Approximately(newBlur, eye.blurSigma)) ctrl.SetEyeBlur(side, newBlur);

            GUILayout.Label($"Horizontal Prism: {eye.horizontalPrismDelta:F1}Δ  |  Vertical: {eye.verticalPrismDelta:F1}Δ");
            float newHPrism = GUILayout.HorizontalSlider(eye.horizontalPrismDelta, -20f, 20f);
            float newVPrism = GUILayout.HorizontalSlider(eye.verticalPrismDelta, -10f, 10f);
            if (!Mathf.Approximately(newHPrism, eye.horizontalPrismDelta) || !Mathf.Approximately(newVPrism, eye.verticalPrismDelta))
            {
                ctrl.SetPrismOffset(side, newHPrism, newVPrism);
            }

            eye.enableAntiSuppressionFlicker = GUILayout.Toggle(eye.enableAntiSuppressionFlicker, "Anti-Suppression Flicker (6 Hz)");
            GUILayout.EndVertical();
        }

        private void DrawActivitiesTab()
        {
            var hub = VRHubMenuController.Instance;
            if (hub == null)
            {
                GUILayout.Label("VRHubMenuController not found in scene.");
                return;
            }

            GUILayout.Label("<b>Diagnostic Suite</b>");
            foreach (var diag in hub.DiagnosticModules)
            {
                if (diag == null) continue;
                if (GUILayout.Button($"Run: {diag.DisplayTitle}"))
                {
                    hub.LaunchDiagnostic(diag.DiagnosticType);
                }
            }

            GUILayout.Space(12);
            GUILayout.Label("<b>Therapy Games (Auto-Themed for Active Age Mode)</b>");
            foreach (var game in hub.TherapyGames)
            {
                if (game == null) continue;
                GUILayout.BeginVertical("box");
                GUILayout.Label($"<b>{game.ActiveDisplayTitle}</b> [{game.Category}]");
                GUILayout.Label($"<i>{game.ClinicalObjective}</i>");
                if (GUILayout.Button($"Launch {game.ActiveDisplayTitle}"))
                {
                    hub.LaunchGame(game.GameId);
                }
                GUILayout.EndVertical();
            }
        }

        private void DrawPatientsAndPresetsTab()
        {
            var sm = SessionManager.Instance;
            if (sm == null || sm.Repository == null) return;

            GUILayout.Label("<b>Select Patient Profile</b>");
            foreach (var p in sm.Repository.GetAllPatients())
            {
                string activeTag = sm.ActivePatient?.patientId == p.patientId ? " [ACTIVE]" : "";
                if (GUILayout.Button($"{p.displayName} (Age {p.ageYears}, {p.preferredTheme}){activeTag}"))
                {
                    sm.SelectPatient(p.patientId);
                }
            }

            GUILayout.Space(8);
            GUILayout.BeginVertical("box");
            GUILayout.Label("<b>Create New Patient</b>");
            _newPatientName = GUILayout.TextField(_newPatientName);
            GUILayout.Label($"Age: {_newPatientAge}");
            _newPatientAge = Mathf.RoundToInt(GUILayout.HorizontalSlider(_newPatientAge, 4, 85));
            if (GUILayout.Button("Add Patient") && !string.IsNullOrWhiteSpace(_newPatientName))
            {
                var created = sm.Repository.UpsertPatient(new PatientProfile
                {
                    displayName = _newPatientName.Trim(),
                    ageYears = _newPatientAge,
                    preferredTheme = _newPatientAge < 15 ? AgeThemeMode.Kids : AgeThemeMode.Adults,
                    ipdMillimeters = _newPatientAge < 12 ? 56f : 63f
                });
                _newPatientName = string.Empty;
                sm.SelectPatient(created.patientId);
            }
            GUILayout.EndVertical();

            GUILayout.Space(10);
            GUILayout.Label("<b>One-Click Clinical Presets</b>");
            foreach (var preset in _presets)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label($"<b>{preset.name}</b>");
                GUILayout.Label(preset.description);
                if (GUILayout.Button("Apply to Active Patient") && sm.ActivePatient != null)
                {
                    ClinicianPresetLibrary.ApplyPresetToPatient(sm.ActivePatient, preset);
                    sm.SaveActivePatientChanges();
                }
                GUILayout.EndVertical();
            }
        }

        private void DrawHistoryAndReportsTab()
        {
            var sm = SessionManager.Instance;
            if (sm == null || sm.ActivePatient == null) return;

            if (GUILayout.Button("Export Patient Session History to CSV"))
            {
                string path = sm.Repository.ExportPatientSessionsCsv(sm.ActivePatient.patientId);
                _lastExportMessage = $"Exported: {path}";
            }
            if (!string.IsNullOrEmpty(_lastExportMessage))
            {
                GUILayout.Label(_lastExportMessage);
            }

            GUILayout.Space(8);
            GUILayout.Label("<b>Recent Diagnostics</b>");
            var diags = sm.Repository.GetDiagnosticsForPatient(sm.ActivePatient.patientId);
            foreach (var d in diags)
            {
                GUILayout.Label($"• [{d.diagnosticType}] {d.notes}");
            }

            GUILayout.Space(8);
            GUILayout.Label("<b>Recent Therapy Sessions</b>");
            var sessions = sm.Repository.GetSessionsForPatient(sm.ActivePatient.patientId);
            foreach (var s in sessions)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label($"<b>{s.gameTitle}</b> ({s.themeUsed}) — {s.durationSeconds:F0}s");
                GUILayout.Label($"Score: {s.score} | Acc: {s.accuracyPercent:F0}% | RT: {s.averageReactionTimeMs:F0}ms | Lvl: {s.adaptiveLevelReached}");
                GUILayout.EndVertical();
            }
        }
    }
}
