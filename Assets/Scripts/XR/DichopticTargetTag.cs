using UnityEngine;
using VisionQuestVR.Core;

namespace VisionQuestVR.XR
{
    /// <summary>
    /// Attach to any 3D therapy object to route it exclusively to the Left eye, Right eye,
    /// or Both eyes (BinocularShared). Supports dynamic eye-swapping for anti-suppression training.
    /// </summary>
    public class DichopticTargetTag : MonoBehaviour
    {
        [SerializeField] private EyeSide assignedEye = EyeSide.Both;
        [SerializeField] private bool autoSwapEyes = false;
        [SerializeField] private float swapIntervalSeconds = 4.0f;

        private float _swapTimer;

        public EyeSide AssignedEye => assignedEye;

        private void OnEnable()
        {
            ApplyLayer();
        }

        private void Update()
        {
            if (!autoSwapEyes || assignedEye == EyeSide.Both) return;

            _swapTimer += Time.deltaTime;
            if (_swapTimer >= swapIntervalSeconds)
            {
                _swapTimer = 0f;
                assignedEye = assignedEye == EyeSide.Left ? EyeSide.Right : EyeSide.Left;
                ApplyLayer();
            }
        }

        public void SetEye(EyeSide eyeSide)
        {
            assignedEye = eyeSide;
            ApplyLayer();
        }

        public void EnableAutoSwap(bool enabled, float intervalSeconds = 4.0f)
        {
            autoSwapEyes = enabled;
            swapIntervalSeconds = Mathf.Max(0.5f, intervalSeconds);
            _swapTimer = 0f;
        }

        private void ApplyLayer()
        {
            DichopticRenderController.AssignObjectToEye(gameObject, assignedEye);
        }
    }
}
