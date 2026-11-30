using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Spatial-updating probe: after the U-shaped walk, the next press anywhere records the signed horizontal error
    /// between the pointing ray and the lobby spawn (positive = pointed to the right of the true direction).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PointingTask : MonoBehaviour, IAbsurdClickCapture, IAbsurdResettable
    {
        public AbsurdAnnex annex;

        private float armedAt;

        public bool Armed { get; private set; }
        public bool Done { get; private set; }
        public float LastError { get; private set; } = float.NaN;

        public void Arm()
        {
            if (Armed || Done || annex == null || annex.interaction == null) return;
            Armed = true;
            armedAt = Time.time;
            annex.interaction.Capture = this;
        }

        public bool TryCapture(AbsurdPointer pointer)
        {
            if (!Armed || Done || annex == null || !annex.Active) return false;
            Vector3 target = annex.transform.TransformPoint(AbsurdLayout.Spawn);
            Vector3 origin = pointer.Ray.origin;
            LastError = ForcedPerspectiveMath.SignedAzimuthError(origin, pointer.Ray.direction, target);
            Armed = false;
            Done = true;
            ReleaseCapture();
            Vector3 flat = target - origin;
            flat.y = 0f;
            annex.Log(new AbsurdEvent("point", "lobby_spawn")
            {
                errorDeg = LastError,
                rtMs = (Time.time - armedAt) * 1000f,
                distance = flat.magnitude,
                inputMode = pointer.InputMode
            });
            pointer.Haptic(.4f, .06f);
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Click, origin + pointer.Ray.direction, .8f);
            annex.OnPoint(LastError);
            return true;
        }

        public void ResetState()
        {
            Armed = Done = false;
            LastError = float.NaN;
            ReleaseCapture();
        }

        private void ReleaseCapture()
        {
            if (annex != null && annex.interaction != null && ReferenceEquals(annex.interaction.Capture, this))
                annex.interaction.Capture = null;
        }
    }
}
