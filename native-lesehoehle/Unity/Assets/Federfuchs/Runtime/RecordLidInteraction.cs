using UnityEngine;

namespace Federfuchs.Native
{
    /// <summary>
    /// Controls the existing RecordDustCoverHinge node. The current model
    /// opens to 105°; its glass would contact the tonearm if lowered to zero.
    /// This version therefore supports open and safely parked, not sealed.
    /// </summary>
    public sealed class RecordLidInteraction : MonoBehaviour
    {
        public Transform Cover;
        public ReferenceRoomControls Controls;

        [SerializeField, Range(72f, 90f)] private float parkingAngle = 72f;
        [SerializeField, Range(60f, 200f)] private float angularSpeed = 128f;

        private const float AuthoredOpenAngle = 105f;
        private const float MinSafeParkAngle = 72f;

        private Transform boundCover;
        private Quaternion openPose, parkedPose;
        private bool hasValidPose, wantsOpen = true, refusedWhilePlaying;
        private float travelDegrees, phase = 1f;

        /// <summary>Call before starting playback; pausing never needs this guard.</summary>
        public bool IsOpenForPlayback
        {
            get
            {
                return EnsureBinding() && wantsOpen && phase >= .998f;
            }
        }

        public bool IsReady=>EnsureBinding();
        public bool IsSettled=>EnsureBinding()&&(wantsOpen?phase>=.998f:phase<=.002f);

        public string Status
        {
            get
            {
                if (!Cover) return "Haube nicht verbunden";
                if (!EnsureBinding()) return "Haubenwinkel nicht erkannt";
                if (refusedWhilePlaying && Controls && Controls.IsPlaying) return "Erst die Platte pausieren";
                if (!wantsOpen) return phase > .002f ? "Haube wird angelehnt" : "Haube angelehnt";
                return phase < .998f ? "Haube öffnet sich" : "Haube offen";
            }
        }

        private void Awake()
        {
            EnsureBinding();
        }

        public void Toggle()
        {
            if (!EnsureBinding()) return;
            if (!Controls || Controls.IsPlaying)
            {
                // With an unbound transport or playing record, only opening is safe.
                wantsOpen = true;
                refusedWhilePlaying = Controls && Controls.IsPlaying;
                return;
            }
            refusedWhilePlaying = false;
            wantsOpen = !wantsOpen;
        }

        private void Update()
        {
            if (!EnsureBinding()) return;
            // A linked transport may be started externally, not just by the
            // room UI. Fail open even if that caller forgot the guard.
            if (!Controls || Controls.IsPlaying) wantsOpen = true;
            if (!Controls || !Controls.IsPlaying) refusedWhilePlaying = false;
            float speed = Mathf.Clamp(angularSpeed, 60f, 200f);
            float target = wantsOpen ? 1f : 0f;
            phase = Mathf.MoveTowards(phase, target, Time.unscaledDeltaTime * speed / travelDegrees);
            float eased = Mathf.SmoothStep(0f, 1f, phase);
            Cover.localRotation = Quaternion.Slerp(parkedPose, openPose, eased);
        }

        private bool EnsureBinding()
        {
            if (!Cover) return false;
            if (Cover == boundCover) return hasValidPose;
            boundCover = Cover;
            hasValidPose = false;
            openPose = Cover.localRotation;
            // The authored transform is a pure local X hinge turn. Check the
            // imported open angle rather than baking a signed Euler angle that
            // can vary across importers. No dimensions or pivot positions change.
            openPose.ToAngleAxis(out float openDegrees, out Vector3 axis);
            if (openDegrees > 180f)
            {
                openDegrees = 360f - openDegrees;
                axis = -axis;
            }
            if (Mathf.Abs(openDegrees - AuthoredOpenAngle) > 3f ||
                Mathf.Abs(Vector3.Dot(axis, Vector3.right)) < .98f)
                return false;

            float safePark = Mathf.Clamp(parkingAngle, MinSafeParkAngle, 90f);
            travelDegrees = openDegrees - safePark;
            parkedPose = Quaternion.AngleAxis(safePark, axis);
            phase = 1f;
            wantsOpen = true;
            refusedWhilePlaying = false;
            hasValidPose = true;
            return true;
        }
    }
}
