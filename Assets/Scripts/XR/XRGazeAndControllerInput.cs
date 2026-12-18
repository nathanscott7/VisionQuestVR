using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace VisionQuestVR.XR
{
    /// <summary>
    /// Unified pointer and directional input provider supporting:
    /// 1) OpenXR Eye Tracking (Quest Pro / Vision Pro / PSVR2 when available),
    /// 2) XR Controller Ray Interactor,
    /// 3) Head-Gaze fallback, and
    /// 4) Desktop mouse/keyboard simulation for clinician testing without a headset.
    /// </summary>
    public class XRGazeAndControllerInput : MonoBehaviour
    {
        public static XRGazeAndControllerInput Instance { get; private set; }

        [Header("XR Transforms")]
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform rightControllerTransform;
        [SerializeField] private Transform leftControllerTransform;

        [Header("Raycast Settings")]
        [SerializeField] private float maxRayDistance = 25f;
        [SerializeField] private LayerMask interactableMask = ~0;

        public bool HasHardwareEyeTracking { get; private set; }
        public Vector3 CurrentGazeOrigin { get; private set; }
        public Vector3 CurrentGazeDirection { get; private set; } = Vector3.forward;
        public Vector3 PointerOrigin { get; private set; }
        public Vector3 PointerDirection { get; private set; } = Vector3.forward;

        private readonly List<InputDevice> _eyeDevices = new List<InputDevice>();
        private readonly List<InputDevice> _rightHandDevices = new List<InputDevice>();
        private bool _prevTriggerPressed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (headTransform == null && Camera.main != null)
            {
                headTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            UpdateEyeOrHeadGaze();
            UpdatePointerRay();
        }

        private void UpdateEyeOrHeadGaze()
        {
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.EyeTracking, _eyeDevices);
            if (_eyeDevices.Count > 0 && _eyeDevices[0].TryGetFeatureValue(CommonUsages.eyesData, out Eyes eyes))
            {
                if (eyes.TryGetFixationPoint(out Vector3 fixationPoint) && headTransform != null)
                {
                    HasHardwareEyeTracking = true;
                    CurrentGazeOrigin = headTransform.position;
                    CurrentGazeDirection = (fixationPoint - headTransform.position).normalized;
                    return;
                }
            }

            HasHardwareEyeTracking = false;
            if (headTransform != null)
            {
                CurrentGazeOrigin = headTransform.position;
                CurrentGazeDirection = headTransform.forward;
            }
        }

        private void UpdatePointerRay()
        {
            if (rightControllerTransform != null && rightControllerTransform.gameObject.activeInHierarchy)
            {
                PointerOrigin = rightControllerTransform.position;
                PointerDirection = rightControllerTransform.forward;
            }
            else if (Camera.main != null && !XRSettings.isDeviceActive)
            {
                Ray mouseRay = Camera.main.ScreenPointToRay(Input.mousePosition);
                PointerOrigin = mouseRay.origin;
                PointerDirection = mouseRay.direction;
            }
            else
            {
                PointerOrigin = CurrentGazeOrigin;
                PointerDirection = CurrentGazeDirection;
            }
        }

        /// <summary>
        /// Returns true on the frame the user presses the primary XR trigger, Spacebar, or Left Mouse Button.
        /// </summary>
        public bool GetSelectDown()
        {
            bool triggerNow = false;
            InputDevices.GetDevicesAtXRNode(XRNode.RightHand, _rightHandDevices);
            if (_rightHandDevices.Count > 0 &&
                _rightHandDevices[0].TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
            {
                triggerNow = pressed;
            }

            bool xrDown = triggerNow && !_prevTriggerPressed;
            _prevTriggerPressed = triggerNow;

            return xrDown || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
        }

        /// <summary>
        /// Reads 2D thumbstick / WASD / Arrow axis for calibration and game controls (e.g., paddle, phoria alignment, Tumbling-E).
        /// </summary>
        public Vector2 GetPrimary2DAxis()
        {
            InputDevices.GetDevicesAtXRNode(XRNode.RightHand, _rightHandDevices);
            if (_rightHandDevices.Count > 0 &&
                _rightHandDevices[0].TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick) &&
                stick.sqrMagnitude > 0.01f)
            {
                return stick;
            }

            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
            return new Vector2(x, y);
        }

        public bool RaycastPointer(out RaycastHit hit)
        {
            return Physics.Raycast(PointerOrigin, PointerDirection, out hit, maxRayDistance, interactableMask);
        }

        public bool RaycastGaze(out RaycastHit hit)
        {
            return Physics.Raycast(CurrentGazeOrigin, CurrentGazeDirection, out hit, maxRayDistance, interactableMask);
        }

        /// <summary>
        /// Computes angular error (degrees) between the user's current gaze ray and a world-space target.
        /// </summary>
        public float GetGazeAngularErrorDegrees(Vector3 worldTargetPosition)
        {
            Vector3 toTarget = (worldTargetPosition - CurrentGazeOrigin).normalized;
            return Vector3.Angle(CurrentGazeDirection, toTarget);
        }
    }
}
