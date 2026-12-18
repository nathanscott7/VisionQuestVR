using System;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Data;

namespace VisionQuestVR.Diagnostics
{
    /// <summary>
    /// Base class for all VR clinical diagnostic exams (Suppression, Stereoacuity, Phoria, Visual Acuity).
    /// </summary>
    public abstract class BaseDiagnosticModule : MonoBehaviour
    {
        public abstract DiagnosticType DiagnosticType { get; }
        public abstract string DisplayTitle { get; }
        public abstract string PatientInstruction { get; }

        public bool IsRunning { get; protected set; }

        public event Action<string> OnInstructionUpdated;
        public event Action<float> OnProgressUpdated;
        public event Action<DiagnosticResult> OnCompleted;

        protected Transform TestRigRoot;

        public virtual void BeginDiagnostic(Transform anchorRoot)
        {
            TestRigRoot = anchorRoot != null ? anchorRoot : transform;
            IsRunning = true;
            NotifyInstruction(PatientInstruction);
            NotifyProgress(0f);
        }

        public virtual void CancelDiagnostic()
        {
            IsRunning = false;
            CleanupStimuli();
        }

        protected void FinishDiagnostic(DiagnosticResult result)
        {
            IsRunning = false;
            CleanupStimuli();
            NotifyProgress(1f);

            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.CompleteDiagnostic(result);
            }

            OnCompleted?.Invoke(result);
        }

        protected void NotifyInstruction(string text) => OnInstructionUpdated?.Invoke(text);
        protected void NotifyProgress(float normalized01) => OnProgressUpdated?.Invoke(Mathf.Clamp01(normalized01));
        protected abstract void CleanupStimuli();
    }
}
