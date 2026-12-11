using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The tank jammed in the quiz room's exit takes bullets: a few hits during the finale blow it and the wall plug
    /// out (AbsurdFinale.JamShot), so a player who shoots the obvious obstacle is not stuck.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdFinaleJam : MonoBehaviour, IAbsurdShootable
    {
        public AbsurdFinale finale;

        public void Shot(Vector3 point, Vector3 direction, AbsurdPointer pointer)
        {
            if (finale != null) finale.JamShot(point, pointer);
        }
    }
}
