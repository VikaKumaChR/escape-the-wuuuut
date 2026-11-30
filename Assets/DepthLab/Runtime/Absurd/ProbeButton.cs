using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>A 3D yes/no block for the probe question, pressed with the trigger or left mouse.</summary>
    [DisallowMultipleComponent]
    public sealed class ProbeButton : MonoBehaviour, IAbsurdClickable
    {
        public ProbeQuestion probe;
        public bool sameLocation;

        public bool CanClick(AbsurdPointer pointer, RaycastHit hit)
        {
            return probe != null && probe.CanAnswer;
        }

        public void Click(AbsurdPointer pointer, RaycastHit hit)
        {
            probe.Answer(sameLocation, pointer);
        }
    }
}
