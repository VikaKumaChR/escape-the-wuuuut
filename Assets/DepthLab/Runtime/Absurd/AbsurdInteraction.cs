using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Reads the desktop cursor or both Quest controllers into AbsurdPointers and routes each press:
    /// UI → modal capture (pointing task) → nearest clickable prop → fishing rod. Runs after head tracking.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class AbsurdInteraction : MonoBehaviour
    {
        public const float PressThreshold = .55f;
        public const float ReleaseThreshold = .35f;
        public const float MaxClickDistance = 60f;

        public AbsurdAnnex annex;
        [Tooltip("Optional; resolved from the rig's \"Left Controller\"/\"Right Controller\" UI rays when empty.")]
        public XRRayInteractor leftRay, rightRay;

        private readonly AbsurdPointer mouse = new AbsurdPointer(PointerKind.Mouse);
        private readonly AbsurdPointer left = new AbsurdPointer(PointerKind.LeftHand);
        private readonly AbsurdPointer right = new AbsurdPointer(PointerKind.RightHand);
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private bool wasActive, wasXR;
        private int nextRayLookup;

        /// <summary>A modal task that receives presses before world clickables while set.</summary>
        public IAbsurdClickCapture Capture { get; set; }
        public AbsurdPointer MousePointer => mouse;
        public AbsurdPointer LeftPointer => left;
        public AbsurdPointer RightPointer => right;

        private void LateUpdate()
        {
            DepthLabApp app = annex != null ? annex.App : null;
            bool active = app != null && app.headCamera != null && annex.Active && !app.IsPaused &&
                Application.isFocused;
            if (!active)
            {
                if (wasActive) CancelAll();
                wasActive = false;
                return;
            }
            // Buttons still held from the menu click that opened the annex must be released first.
            if (!wasActive) CancelAll();
            wasActive = true;

            bool xr = DepthLabInput.IsXRActive;
            annex.Telemetry.IsXR = xr;
            if (xr != wasXR)
            {
                if (xr) Retire(mouse);
                else
                {
                    Retire(left);
                    Retire(right);
                }
                wasXR = xr;
            }

            float deltaTime = Time.deltaTime;
            if (xr)
            {
                ResolveRays(app);
                if (ReadController(left, leftRay)) Process(left, app, deltaTime);
                if (ReadController(right, rightRay)) Process(right, app, deltaTime);
            }
            else if (ReadMouse(mouse, app)) Process(mouse, app, deltaTime);
        }

        public void CancelAll()
        {
            Cancel(mouse);
            Cancel(left);
            Cancel(right);
        }

        /// <summary>Puts every held rod and gun back (leaving the annex, restart).</summary>
        public void StowAll()
        {
            Retire(mouse);
            Retire(left);
            Retire(right);
        }

        private static void Cancel(AbsurdPointer pointer)
        {
            IAbsurdHolder holder = pointer.Holder;
            pointer.Holder = null;
            if (holder != null) holder.Release(pointer, true);
            if (pointer.Rod != null) pointer.Rod.CancelInput();
            pointer.ResetButtons();
        }

        private static void Retire(AbsurdPointer pointer)
        {
            Cancel(pointer);
            if (pointer.Rod != null) pointer.Rod.Stow();
            if (pointer.Rifle != null) pointer.Rifle.Stow();
        }

        private void Process(AbsurdPointer pointer, DepthLabApp app, float deltaTime)
        {
            if (pointer.Holder != null)
            {
                if (pointer.TriggerDown) pointer.Holder.Tick(pointer, deltaTime);
                else
                {
                    IAbsurdHolder holder = pointer.Holder;
                    pointer.Holder = null;
                    holder.Release(pointer, false);
                }
            }
            else if (pointer.TriggerPressed)
            {
                Physics.SyncTransforms();
                if (IsOverUI(pointer, app)) pointer.PressConsumed = true;
                else if (Capture != null && Capture.TryCapture(pointer)) pointer.PressConsumed = true;
                else if (TryClick(pointer)) pointer.PressConsumed = true;
            }
            if (pointer.Rod != null) pointer.Rod.Tick(pointer, deltaTime, pointer.Holder == null);
            if (pointer.Rifle != null) pointer.Rifle.Tick(pointer, deltaTime, pointer.Holder == null);
        }

        private static bool IsOverUI(AbsurdPointer pointer, DepthLabApp app)
        {
            if (pointer.IsXR) return pointer.Interactor != null && pointer.Interactor.IsOverUIGameObject();
            return app.input != null && app.input.IsPointerOverUI();
        }

        private bool TryClick(AbsurdPointer pointer)
        {
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            if (!AbsurdPhysics.Raycast(physics, pointer.Ray.origin, pointer.Ray.direction, MaxClickDistance, hits, null,
                    out RaycastHit hit))
                return false;
            IAbsurdClickable clickable = hit.collider.GetComponentInParent<IAbsurdClickable>();
            if (clickable == null || !clickable.CanClick(pointer, hit)) return false;
            // With the rifle in hand a prop is a target, not something to grab: let the shot have the press.
            if (pointer.Rifle != null && clickable is ForcedPerspectiveGrab) return false;
            clickable.Click(pointer, hit);
            return true;
        }

        private bool ReadController(AbsurdPointer pointer, XRRayInteractor ray)
        {
            pointer.Interactor = ray;
            pointer.ClearEdges();
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(pointer.Node);
            Transform origin = ray == null ? null : ray.rayOriginTransform != null ? ray.rayOriginTransform : ray.transform;
            bool tracked = device.isValid && origin != null && origin.gameObject.activeInHierarchy;
            if (tracked && device.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked)) tracked = isTracked;
            if (!tracked)
            {
                if (pointer.Tracked) Cancel(pointer);
                pointer.Tracked = false;
                return false;
            }
            pointer.Tracked = true;
            device.TryGetFeatureValue(CommonUsages.trigger, out float trigger);
            pointer.SetTrigger(pointer.TriggerDown ? trigger > ReleaseThreshold : trigger >= PressThreshold);
            device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primary);
            pointer.SetPrimary(primary);
            device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondary);
            pointer.SetSecondary(secondary);
            pointer.Ray = new Ray(origin.position, origin.forward);
            pointer.Aim = new Pose(origin.position, origin.rotation);
            return true;
        }

        private static bool ReadMouse(AbsurdPointer pointer, DepthLabApp app)
        {
            pointer.ClearEdges();
            Mouse device = Mouse.current;
            if (device == null)
            {
                if (pointer.Tracked) Cancel(pointer);
                pointer.Tracked = false;
                return false;
            }
            Keyboard keyboard = Keyboard.current;
            pointer.Tracked = true;
            pointer.SetTrigger(device.leftButton.isPressed);
            pointer.SetPrimary(keyboard != null && keyboard.spaceKey.isPressed);
            pointer.SetSecondary(keyboard != null && keyboard.fKey.isPressed);
            pointer.ScrollNotches = ForcedPerspectiveMath.ScrollNotches(device.scroll.ReadValue().y);
            Camera camera = app.headCamera;
            pointer.Ray = camera.ScreenPointToRay(device.position.ReadValue());
            Transform head = camera.transform;
            pointer.Aim = new Pose(head.position, head.rotation);
            return true;
        }

        private void ResolveRays(DepthLabApp app)
        {
            if (leftRay != null && rightRay != null) return;
            if (Time.frameCount < nextRayLookup || app.playerRoot == null) return;
            nextRayLookup = Time.frameCount + 60;
            foreach (XRRayInteractor ray in app.playerRoot.GetComponentsInChildren<XRRayInteractor>(true))
            {
                Transform parent = ray.transform.parent;
                if (parent == null) continue;
                if (leftRay == null && parent.name == "Left Controller") leftRay = ray;
                else if (rightRay == null && parent.name == "Right Controller") rightRay = ray;
            }
        }
    }
}
