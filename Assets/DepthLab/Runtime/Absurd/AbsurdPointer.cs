using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DepthLab.Absurd
{
    /// <summary>
    /// One logical input channel: the desktop cursor or one Quest controller. Both devices fill the same fields, so
    /// every puzzle reads a single mapping (HMI: one control model, two physical devices).
    /// Desktop: left mouse = trigger, Space = primary, F = secondary, wheel = reel.
    /// Quest: trigger = trigger, A/X = primary, B/Y = secondary, wrist twist = reel.
    /// </summary>
    public sealed class AbsurdPointer
    {
        public readonly PointerKind Kind;
        public readonly XRNode Node;
        public XRRayInteractor Interactor;
        public IAbsurdHolder Holder;
        public FishingRod Rod;
        public AbsurdRifle Rifle;

        public bool TriggerDown, TriggerPressed, TriggerReleased;
        /// <summary>The current trigger press was used by a click or capture; the rod ignores it until release.</summary>
        public bool PressConsumed;
        public bool PrimaryHeld, PrimaryPressed, SecondaryHeld, SecondaryPressed;
        public float ScrollNotches;
        /// <summary>World-space picking ray: cursor ray on desktop, controller ray in XR.</summary>
        public Ray Ray;
        /// <summary>World pose the rod hangs from: camera on desktop, controller ray origin in XR.</summary>
        public Pose Aim;
        public bool Tracked;

        public AbsurdPointer(PointerKind kind)
        {
            Kind = kind;
            Node = kind == PointerKind.LeftHand ? XRNode.LeftHand :
                kind == PointerKind.RightHand ? XRNode.RightHand : XRNode.Head;
        }

        public bool IsXR => Kind != PointerKind.Mouse;

        /// <summary>Value of the CSV input_mode column.</summary>
        public string InputMode => Kind == PointerKind.Mouse ? "mouse" :
            Kind == PointerKind.LeftHand ? "left_controller" : "right_controller";

        public void Haptic(float amplitude, float duration)
        {
            if (!IsXR) return;
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(Node);
            if (!device.isValid || !device.TryGetHapticCapabilities(out HapticCapabilities capabilities) ||
                !capabilities.supportsImpulse)
                return;
            device.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), Mathf.Max(0f, duration));
        }

        internal void ClearEdges()
        {
            TriggerPressed = TriggerReleased = PrimaryPressed = SecondaryPressed = false;
            ScrollNotches = 0f;
        }

        /// <summary>A trigger still held from a menu click must be released before it counts as an annex press.</summary>
        private bool suppressed;

        internal void SetTrigger(bool down)
        {
            if (suppressed)
            {
                if (!down) suppressed = false;
                down = false;
            }
            TriggerPressed = down && !TriggerDown;
            TriggerReleased = !down && TriggerDown;
            TriggerDown = down;
            if (TriggerPressed) PressConsumed = false;
        }

        internal void SetPrimary(bool down)
        {
            PrimaryPressed = down && !PrimaryHeld;
            PrimaryHeld = down;
        }

        internal void SetSecondary(bool down)
        {
            SecondaryPressed = down && !SecondaryHeld;
            SecondaryHeld = down;
        }

        internal void ResetButtons()
        {
            TriggerDown = PrimaryHeld = SecondaryHeld = PressConsumed = false;
            suppressed = true;
            ClearEdges();
        }
    }
}
