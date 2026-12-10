using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>Click (trigger or left mouse) to take the rod into this hand; click again to put it back.</summary>
    [DisallowMultipleComponent]
    public sealed class RodRack : MonoBehaviour, IAbsurdClickable
    {
        public const float MaxDistance = 8f;

        public AbsurdAnnex annex;
        public FishingRod rod;

        public bool CanClick(AbsurdPointer pointer, RaycastHit hit)
        {
            return annex != null && annex.Active && rod != null &&
                Vector3.Distance(annex.App.Head.position, hit.point) <= MaxDistance;
        }

        public void Click(AbsurdPointer pointer, RaycastHit hit)
        {
            if (rod.Pointer == pointer)
            {
                rod.Stow();
                annex.Log(new AbsurdEvent("stow", "rod") { inputMode = pointer.InputMode });
            }
            else
            {
                rod.Equip(pointer);
                if (rod.Pointer != pointer) return;
                annex.Log(new AbsurdEvent("equip", "rod") { inputMode = pointer.InputMode });
                annex.OnRodEquipped(pointer);
            }
            // Taking the rod is picking something up; putting it back is a plain click.
            if (annex.Sfx != null) annex.Sfx.Play(rod.Pointer == pointer ? SfxKind.Pickup : SfxKind.Click, hit.point, .9f);
            pointer.Haptic(.3f, .05f);
        }
    }
}
