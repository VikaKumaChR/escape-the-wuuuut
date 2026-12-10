using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A redstone-lamp block over a door: off while the door is shut, lit and green-tinted once it opens, so the
    /// "stage cleared" signal lives in the room instead of on a head-locked panel. Can also be driven directly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdDoorLamp : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdDoor door;
        public Renderer lamp;
        public Material offMaterial, onMaterial;
        public Light glow;

        private bool lit, forced;

        public bool Lit => lit;

        public void SetLit(bool value)
        {
            forced = value;
            Apply(value);
        }

        public void ResetState()
        {
            forced = false;
            Apply(false);
        }

        private void Start()
        {
            Apply(door != null && door.IsOpen);
        }

        private void Update()
        {
            bool wanted = forced || door != null && door.IsOpen;
            if (wanted != lit) Apply(wanted);
        }

        private void Apply(bool value)
        {
            lit = value;
            if (lamp != null)
            {
                Material material = value ? onMaterial : offMaterial;
                if (material != null) lamp.sharedMaterial = material;
            }
            if (glow != null) glow.enabled = value;
        }
    }
}
