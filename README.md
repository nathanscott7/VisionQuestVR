# VisionQuest VR — Vision Therapy & Diagnostic Suite (Unity / OpenXR)

A modular, dual-age (**Kids Mode** & **Adults Mode**) VR vision therapy and clinical diagnostics scaffold built for **Unity 6 LTS (URP + OpenXR + XR Interaction Toolkit)** targeting **Meta Quest (Standalone Android)** and **PCVR headsets**, with a built-in **Desktop Clinician Companion Dashboard**.

> **Clinical Disclaimer:** This software scaffold is intended for optometric prototyping, research, and vision-therapy engineering. Clinical deployment with patients should be supervised by a licensed optometrist or ophthalmologist and validated against applicable medical-device regulations.

---

## Architecture Overview

```
VisionQuestVR/
├── Packages/manifest.json              # URP, OpenXR, XR Interaction Toolkit, Input System, Newtonsoft.Json
├── ProjectSettings/TagManager.asset    # Pre-configured LeftEyeOnly, RightEyeOnly, BinocularShared layers
├── Assets/
│   ├── Shaders/
│   │   └── DichopticEyePostProcess.shader   # Single-Pass Instanced per-eye contrast/brightness/blur/prism/flicker
│   ├── Editor/
│   │   └── VisionQuestProjectSetup.cs       # One-click menu to generate MainSuite scene & theme assets
│   └── Scripts/
│       ├── Core/
│       │   ├── VisionModels.cs              # PatientProfile, EyeOpticalProfile, DiagnosticResult, TherapySessionRecord
│       │   └── VisionClinicalMath.cs        # Prism Δ, stereoacuity arcsec, LogMAR/Snellen, AdaptiveStaircase
│       ├── XR/
│       │   ├── DichopticRendererFeature.cs  # URP RenderGraph ScriptableRendererFeature
│       │   ├── DichopticRenderController.cs # Per-eye culling masks, live shader control, digital occlusion
│       │   ├── DichopticTargetTag.cs        # Per-object L/R/Binocular routing & anti-suppression auto-swap
│       │   └── XRGazeAndControllerInput.cs  # OpenXR eye tracking + XR controller ray + head-gaze + desktop mouse
│       ├── Data/
│       │   ├── LocalProfileRepository.cs    # Atomic local JSON persistence + backup + CSV clinician export
│       │   ├── ClinicianPresetLibrary.cs    # Built-in clinical presets (Amblyopia, CI, Post-Concussion, Sports)
│       │   └── SessionManager.cs            # Active patient & live session telemetry lifecycle
│       ├── Themes/
│       │   ├── AgeThemeConfig.cs            # ScriptableObject for Kids vs. Adults visual & reward styling
│       │   └── ThemeManager.cs              # Live Kids/Adults theme switcher
│       ├── Diagnostics/
│       │   ├── SuppressionDiagnostic.cs     # Dichoptic Worth 4-Dot & binocular contrast balance finder
│       │   ├── StereoacuityDiagnostic.cs    # 4-AFC angular-size-compensated stereo threshold (800" -> 20")
│       │   ├── PhoriaAlignmentDiagnostic.cs # Virtual Maddox Rod dichoptic phoria measurement (Δ)
│       │   └── VisualAcuityDiagnostic.cs    # Monocular (L/R digitally occluded) & Binocular Tumbling-E LogMAR
│       ├── Games/
│       │   ├── DichopticBrickBreakerGame.cs # Kids: Cosmic Bubble Pop | Adults: Prism Arkanoid
│       │   ├── VergenceTargetFusionGame.cs  # Kids: Dragon Ring Flight | Adults: Horizon Depth Gate
│       │   ├── StereoDepthCatcherGame.cs    # Kids: Starfish Reef Catch | Adults: Depth Matrix
│       │   ├── OculomotorSaccadePursuitGame.cs # Kids: Firefly Forest Chase | Adults: Vector Track Pro
│       │   ├── PeripheralFieldAwarenessGame.cs # Kids: Galaxy Defender | Adults: Perimeter Pulse
│       │   └── VisualSpatialMemoryGame.cs   # Kids: Magic Creature Match | Adults: Spatial Grid Recall
│       └── UI/
│           ├── VRHubMenuController.cs       # Activity coordinator for games & diagnostics
│           └── ClinicianDashboardController.cs # Desktop live optics, presets, patient manager & CSV export
└── Tests/
    └── VisionQuestVR.Tests/                 # Standalone .NET unit tests for clinical math, staircase & local storage
```

---

## Quick Start in Unity

1. Open `/home/antigravity/VisionQuestVR` in **Unity 6 LTS (`6000.0.32f1` or newer)**.
2. In **Project Settings -> XR Plug-in Management**, enable **OpenXR** (and **Meta Quest Support** under Android for standalone Quest builds).
3. In your URP Renderer asset, click **Add Renderer Feature -> DichopticRendererFeature** and assign a material using `VisionQuestVR/DichopticEyePostProcess`.
4. From the top menu bar, run:
   - **`VisionQuest VR -> 1. Generate Demo Therapy Suite Scene`**
   - **`VisionQuest VR -> 2. Generate Kids & Adults Theme Assets`**
5. Press **Play**:
   - Use the **Clinician Companion Dashboard** on screen (`Tab` to show/hide) to switch between **Leo (Pediatric Demo)** and **Maya (Adult Demo)**, adjust per-eye contrast/prism live, run any of the 4 diagnostics, or launch any of the 6 therapy games.
   - Desktop testing controls: **Mouse + Left Click / Space** (pointer/trigger) and **WASD / Arrow Keys** (thumbstick).

---

## Running Pure-C# Clinical Unit Tests

```bash
dotnet run --project Tests/VisionQuestVR.Tests/VisionQuestVR.Tests.csproj
```
