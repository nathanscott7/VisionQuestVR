#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;
using VisionQuestVR.Diagnostics;
using VisionQuestVR.Games;
using VisionQuestVR.Themes;
using VisionQuestVR.UI;
using VisionQuestVR.XR;

namespace VisionQuestVR.Editor
{
    /// <summary>
    /// One-click Unity Editor setup utilities to bootstrap the VisionQuest VR Therapy Suite scene
    /// and ScriptableObject theme assets without manual wiring.
    /// </summary>
    public static class VisionQuestProjectSetup
    {
        [MenuItem("VisionQuest VR/1. Generate Demo Therapy Suite Scene")]
        public static void CreateDemoTherapyScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Core Managers Root
            GameObject managers = new GameObject("VisionQuest_Managers");
            managers.AddComponent<SessionManager>();
            managers.AddComponent<ThemeManager>();
            managers.AddComponent<XRGazeAndControllerInput>();
            managers.AddComponent<DichopticRenderController>();
            managers.AddComponent<ClinicianDashboardController>();

            // Hub + Anchor Root
            GameObject hubObj = new GameObject("VisionQuest_Hub");
            hubObj.transform.position = new Vector3(0f, 1.4f, 0f);
            hubObj.AddComponent<VRHubMenuController>();

            // Register all 4 Diagnostics
            GameObject diagContainer = new GameObject("Diagnostics");
            diagContainer.transform.SetParent(hubObj.transform, false);
            diagContainer.AddComponent<SuppressionDiagnostic>();
            diagContainer.AddComponent<StereoacuityDiagnostic>();
            diagContainer.AddComponent<PhoriaAlignmentDiagnostic>();
            diagContainer.AddComponent<VisualAcuityDiagnostic>();

            // Register all 6 Therapy Games
            GameObject gamesContainer = new GameObject("TherapyGames");
            gamesContainer.transform.SetParent(hubObj.transform, false);
            gamesContainer.AddComponent<DichopticBrickBreakerGame>();
            gamesContainer.AddComponent<VergenceTargetFusionGame>();
            gamesContainer.AddComponent<StereoDepthCatcherGame>();
            gamesContainer.AddComponent<OculomotorSaccadePursuitGame>();
            gamesContainer.AddComponent<PeripheralFieldAwarenessGame>();
            gamesContainer.AddComponent<VisualSpatialMemoryGame>();

            // Position Main Camera at VR eye height for immediate Desktop / XR preview
            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(0f, 1.4f, 0f);
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.08f, 0.12f, 0.22f);
            }

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/VisionQuest_MainSuite.unity");
            Debug.Log("[VisionQuest VR] Created and saved Assets/Scenes/VisionQuest_MainSuite.unity! Press Play to test with Clinician Dashboard (Tab to toggle).");
        }

        [MenuItem("VisionQuest VR/2. Generate Kids & Adults Theme Assets")]
        public static void GenerateThemeAssets()
        {
            System.IO.Directory.CreateDirectory("Assets/ScriptableObjects/Themes");

            var kids = AgeThemeConfig.CreateRuntimeDefault(AgeThemeMode.Kids);
            AssetDatabase.CreateAsset(kids, "Assets/ScriptableObjects/Themes/KidsAdventureTheme.asset");

            var adults = AgeThemeConfig.CreateRuntimeDefault(AgeThemeMode.Adults);
            AssetDatabase.CreateAsset(adults, "Assets/ScriptableObjects/Themes/AdultsZenClinicalTheme.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VisionQuest VR] Generated Kids & Adults AgeThemeConfig assets in Assets/ScriptableObjects/Themes/.");
        }
    }
}
#endif
