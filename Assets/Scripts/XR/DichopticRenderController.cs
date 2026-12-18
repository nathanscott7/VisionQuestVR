using System;
using UnityEngine;
using VisionQuestVR.Core;

namespace VisionQuestVR.XR
{
    /// <summary>
    /// Central controller for per-eye dichoptic optical adjustments, stereo layer routing,
    /// monocular occlusion (for acuity/suppression tests), and anti-suppression flicker.
    /// </summary>
    public class DichopticRenderController : MonoBehaviour
    {
        public static DichopticRenderController Instance { get; private set; }

        public const string LeftEyeLayerName = "LeftEyeOnly";
        public const string RightEyeLayerName = "RightEyeOnly";
        public const string BinocularLayerName = "BinocularShared";

        [Header("Stereo Cameras")]
        [SerializeField] private Camera leftEyeCamera;
        [SerializeField] private Camera rightEyeCamera;
        [SerializeField] private Camera desktopPreviewCamera;

        [Header("Dichoptic Post-Process Material")]
        [SerializeField] private Material dichopticMaterial;
        [SerializeField] private float headsetHorizontalFovDegrees = 96f;
        [SerializeField] private bool desktopSplitScreenPreview = true;

        [Header("Live Optical Profiles")]
        [SerializeField] private EyeOpticalProfile leftProfile = new EyeOpticalProfile { eyeSide = EyeSide.Left };
        [SerializeField] private EyeOpticalProfile rightProfile = new EyeOpticalProfile { eyeSide = EyeSide.Right };

        private bool _occludeLeft;
        private bool _occludeRight;

        private static readonly int PropLeftContrast = Shader.PropertyToID("_LeftContrast");
        private static readonly int PropRightContrast = Shader.PropertyToID("_RightContrast");
        private static readonly int PropLeftBrightness = Shader.PropertyToID("_LeftBrightness");
        private static readonly int PropRightBrightness = Shader.PropertyToID("_RightBrightness");
        private static readonly int PropLeftBlur = Shader.PropertyToID("_LeftBlur");
        private static readonly int PropRightBlur = Shader.PropertyToID("_RightBlur");
        private static readonly int PropLeftPrismUV = Shader.PropertyToID("_LeftPrismUV");
        private static readonly int PropRightPrismUV = Shader.PropertyToID("_RightPrismUV");
        private static readonly int PropLeftFlicker = Shader.PropertyToID("_LeftFlickerGain");
        private static readonly int PropRightFlicker = Shader.PropertyToID("_RightFlickerGain");
        private static readonly int PropDesktopSplit = Shader.PropertyToID("_DesktopPreviewSplit");

        public EyeOpticalProfile LeftProfile => leftProfile;
        public EyeOpticalProfile RightProfile => rightProfile;

        public event Action OnOpticalSettingsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ConfigureCameraCullingMasks();
            ApplyShaderParameters();
        }

        private void Update()
        {
            UpdateAntiSuppressionFlicker();
        }

        public void ConfigureCameraCullingMasks()
        {
            int leftLayer = LayerMask.NameToLayer(LeftEyeLayerName);
            int rightLayer = LayerMask.NameToLayer(RightEyeLayerName);

            if (leftEyeCamera != null && rightLayer >= 0)
            {
                leftEyeCamera.stereoTargetEye = StereoTargetEyeMask.Left;
                leftEyeCamera.cullingMask &= ~(1 << rightLayer);
                if (leftLayer >= 0) leftEyeCamera.cullingMask |= (1 << leftLayer);
            }

            if (rightEyeCamera != null && leftLayer >= 0)
            {
                rightEyeCamera.stereoTargetEye = StereoTargetEyeMask.Right;
                rightEyeCamera.cullingMask &= ~(1 << leftLayer);
                if (rightLayer >= 0) rightEyeCamera.cullingMask |= (1 << rightLayer);
            }
        }

        public void ApplyPatientProfile(PatientProfile profile)
        {
            if (profile == null) return;
            leftProfile = profile.leftEye != null ? profile.leftEye.Clone() : new EyeOpticalProfile { eyeSide = EyeSide.Left };
            rightProfile = profile.rightEye != null ? profile.rightEye.Clone() : new EyeOpticalProfile { eyeSide = EyeSide.Right };
            ClearOcclusion();
            ApplyShaderParameters();
            OnOpticalSettingsChanged?.Invoke();
        }

        public void SetEyeContrast(EyeSide side, float contrast)
        {
            float clamped = Mathf.Clamp(contrast, 0.05f, 1.50f);
            if (side == EyeSide.Left || side == EyeSide.Both) leftProfile.contrast = clamped;
            if (side == EyeSide.Right || side == EyeSide.Both) rightProfile.contrast = clamped;
            ApplyShaderParameters();
            OnOpticalSettingsChanged?.Invoke();
        }

        public void SetEyeBrightness(EyeSide side, float brightness)
        {
            float clamped = Mathf.Clamp(brightness, 0.10f, 1.50f);
            if (side == EyeSide.Left || side == EyeSide.Both) leftProfile.brightness = clamped;
            if (side == EyeSide.Right || side == EyeSide.Both) rightProfile.brightness = clamped;
            ApplyShaderParameters();
            OnOpticalSettingsChanged?.Invoke();
        }

        public void SetEyeBlur(EyeSide side, float blurSigma)
        {
            float clamped = Mathf.Clamp(blurSigma, 0.0f, 4.0f);
            if (side == EyeSide.Left || side == EyeSide.Both) leftProfile.blurSigma = clamped;
            if (side == EyeSide.Right || side == EyeSide.Both) rightProfile.blurSigma = clamped;
            ApplyShaderParameters();
            OnOpticalSettingsChanged?.Invoke();
        }

        public void SetPrismOffset(EyeSide side, float horizontalDelta, float verticalDelta)
        {
            if (side == EyeSide.Left || side == EyeSide.Both)
            {
                leftProfile.horizontalPrismDelta = Mathf.Clamp(horizontalDelta, -30f, 30f);
                leftProfile.verticalPrismDelta = Mathf.Clamp(verticalDelta, -15f, 15f);
            }
            if (side == EyeSide.Right || side == EyeSide.Both)
            {
                rightProfile.horizontalPrismDelta = Mathf.Clamp(horizontalDelta, -30f, 30f);
                rightProfile.verticalPrismDelta = Mathf.Clamp(verticalDelta, -15f, 15f);
            }
            ApplyShaderParameters();
            OnOpticalSettingsChanged?.Invoke();
        }

        /// <summary>
        /// Digitally occludes one eye (e.g., for monocular visual acuity testing) without requiring a physical patch.
        /// </summary>
        public void SetMonocularOcclusion(EyeSide occludedEye)
        {
            _occludeLeft = occludedEye == EyeSide.Left;
            _occludeRight = occludedEye == EyeSide.Right;
            ApplyShaderParameters();
        }

        public void ClearOcclusion()
        {
            _occludeLeft = false;
            _occludeRight = false;
            ApplyShaderParameters();
        }

        public EyeSide GetAmblyopicEye()
        {
            if (leftProfile.isAmblyopicEye && !rightProfile.isAmblyopicEye) return EyeSide.Left;
            if (rightProfile.isAmblyopicEye && !leftProfile.isAmblyopicEye) return EyeSide.Right;
            return EyeSide.Both;
        }

        public EyeSide GetFellowEye()
        {
            EyeSide amblyopic = GetAmblyopicEye();
            if (amblyopic == EyeSide.Left) return EyeSide.Right;
            if (amblyopic == EyeSide.Right) return EyeSide.Left;
            return EyeSide.Both;
        }

        public void ApplyShaderParameters()
        {
            if (dichopticMaterial == null) return;

            dichopticMaterial.SetFloat(PropLeftContrast, _occludeLeft ? 0f : leftProfile.contrast);
            dichopticMaterial.SetFloat(PropRightContrast, _occludeRight ? 0f : rightProfile.contrast);
            dichopticMaterial.SetFloat(PropLeftBrightness, _occludeLeft ? 0f : leftProfile.brightness);
            dichopticMaterial.SetFloat(PropRightBrightness, _occludeRight ? 0f : rightProfile.brightness);
            dichopticMaterial.SetFloat(PropLeftBlur, leftProfile.blurSigma);
            dichopticMaterial.SetFloat(PropRightBlur, rightProfile.blurSigma);

            Vector4 leftUv = new Vector4(
                VisionClinicalMath.PrismDeltaToUvOffset(leftProfile.horizontalPrismDelta, headsetHorizontalFovDegrees),
                VisionClinicalMath.PrismDeltaToUvOffset(leftProfile.verticalPrismDelta, headsetHorizontalFovDegrees),
                0f, 0f);
            Vector4 rightUv = new Vector4(
                VisionClinicalMath.PrismDeltaToUvOffset(-rightProfile.horizontalPrismDelta, headsetHorizontalFovDegrees),
                VisionClinicalMath.PrismDeltaToUvOffset(rightProfile.verticalPrismDelta, headsetHorizontalFovDegrees),
                0f, 0f);

            dichopticMaterial.SetVector(PropLeftPrismUV, leftUv);
            dichopticMaterial.SetVector(PropRightPrismUV, rightUv);
            dichopticMaterial.SetFloat(PropDesktopSplit, desktopSplitScreenPreview ? 1f : 0f);
        }

        private void UpdateAntiSuppressionFlicker()
        {
            if (dichopticMaterial == null) return;

            float leftGain = 1f;
            if (!_occludeLeft && leftProfile.enableAntiSuppressionFlicker && leftProfile.flickerHz > 0.5f)
            {
                leftGain = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * leftProfile.flickerHz * Mathf.PI * 2f);
            }

            float rightGain = 1f;
            if (!_occludeRight && rightProfile.enableAntiSuppressionFlicker && rightProfile.flickerHz > 0.5f)
            {
                rightGain = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * rightProfile.flickerHz * Mathf.PI * 2f);
            }

            dichopticMaterial.SetFloat(PropLeftFlicker, _occludeLeft ? 0f : leftGain);
            dichopticMaterial.SetFloat(PropRightFlicker, _occludeRight ? 0f : rightGain);
        }

        /// <summary>
        /// Assigns a GameObject (and all its children) to the appropriate stereo eye layer.
        /// </summary>
        public static void AssignObjectToEye(GameObject target, EyeSide eyeSide)
        {
            if (target == null) return;
            string layerName = eyeSide switch
            {
                EyeSide.Left => LeftEyeLayerName,
                EyeSide.Right => RightEyeLayerName,
                _ => BinocularLayerName
            };

            int layer = LayerMask.NameToLayer(layerName);
            if (layer < 0) layer = 0; // Fallback to Default if layers haven't been generated yet

            SetLayerRecursively(target.transform, layer);
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
            {
                SetLayerRecursively(root.GetChild(i), layer);
            }
        }
    }
}
