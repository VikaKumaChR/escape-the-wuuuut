using UnityEngine;

namespace DepthLab.Absurd
{
    public enum RodState { Stowed, Idle, Charging, Flying, Landed, Hooked, Caught }

    /// <summary>
    /// "How to Fish"-style remote manipulation. Cast the bobber, hook a prop, then reel: every metre of line pulls the
    /// prop closer and shrinks it so its visual angle stays constant. Hand input and object motion are deliberately
    /// non-isomorphic (wrist twist or wheel notches become metres of line).
    /// Quest: hold trigger, swing, release to cast; twist the wrist or hold A/X to reel; B/Y drops or stows.
    /// Desktop: hold left mouse to charge, release to cast at the cursor; wheel or Space reels; F drops or stows.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FishingRod : MonoBehaviour, IAbsurdResettable
    {
        public const float ReelMetresPerTurn = 1.5f;
        public const float TwistDeadbandDeg = .3f;
        public const float HeldReelSpeed = 2.5f;
        public const float NotchMetres = .3f;
        public const float CatchLine = .6f;
        public const float HangBelowTip = .35f;
        public const float MaxLine = 60f;
        public const float FlightTimeout = 5f;
        public const float BobberRadius = .06f;
        public const float DecoyDropDelay = .8f;
        private const int LinePoints = 12;
        private const int TipSamples = 8;
        private const float VelocityWindow = .08f;

        private static readonly Vector3 DesktopOffset = new Vector3(.25f, -.25f, .5f);
        private static readonly Vector3 DesktopEuler = new Vector3(-25f, -8f, 0f);

        public AbsurdAnnex annex;
        public Transform tip;
        public Transform bobber;
        public LineRenderer line;
        public Transform rackAnchor;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly Vector3[] points = new Vector3[LinePoints];
        private readonly Vector3[] tipPositions = new Vector3[TipSamples];
        private readonly float[] tipTimes = new float[TipSamples];
        private int tipCount, tipHead;
        private Vector3 hookLocal, flightVelocity;
        private Quaternion lastAim = Quaternion.identity;
        private bool hasAim;
        private float chargeStart, nextChargeTick, flightStart, hookTime, reeled, castSpeed;

        public RodState State { get; private set; } = RodState.Stowed;
        public AbsurdPointer Pointer { get; private set; }
        public AbsurdBody Hooked { get; private set; }

        private static float Gravity => Physics.gravity.y < -.01f ? -Physics.gravity.y : 9.81f;

        private void Awake()
        {
            if (line != null)
            {
                line.useWorldSpace = true;
                line.positionCount = LinePoints;
            }
            SetLineVisible(State != RodState.Stowed);
        }

        public void Equip(AbsurdPointer pointer)
        {
            if (pointer == null || annex == null || Pointer == pointer) return;
            Transform parent = AimParent(pointer);
            if (parent == null) return;
            if (Pointer != null) Stow();
            if (pointer.Rod != null && pointer.Rod != this) pointer.Rod.Stow();
            Pointer = pointer;
            pointer.Rod = this;
            transform.SetParent(parent, false);
            if (pointer.IsXR)
            {
                transform.localPosition = new Vector3(0f, 0f, .05f);
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                transform.localPosition = DesktopOffset;
                transform.localRotation = Quaternion.Euler(DesktopEuler);
            }
            State = RodState.Idle;
            tipCount = 0;
            hasAim = false;
            SetLineVisible(true);
            PlaceBobberAtTip();
        }

        public void Stow()
        {
            DropHooked("stow", true);
            if (Pointer != null && Pointer.Rod == this) Pointer.Rod = null;
            Pointer = null;
            State = RodState.Stowed;
            if (rackAnchor != null)
            {
                transform.SetParent(rackAnchor, false);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
            SetLineVisible(false);
            PlaceBobberAtTip();
        }

        /// <summary>Lets go of a hooked or caught prop without dropping it (a grab or the socket takes over).</summary>
        public void Detach(AbsurdBody body)
        {
            if (body == null || body != Hooked) return;
            Hooked = null;
            body.ReleaseOwner(this);
            if (State == RodState.Hooked || State == RodState.Caught) State = RodState.Idle;
            PlaceBobberAtTip();
        }

        public void CancelInput()
        {
            if (State == RodState.Charging) State = RodState.Idle;
            hasAim = false;
        }

        public void ResetState()
        {
            AbsurdBody body = Hooked;
            Hooked = null;
            if (body != null) body.ReleaseOwner(this);
            Stow();
        }

        internal void Tick(AbsurdPointer pointer, float deltaTime, bool acceptInput)
        {
            if (State == RodState.Stowed || pointer != Pointer || tip == null || bobber == null || annex == null) return;
            SampleTip();
            float reel = acceptInput ? ReelInput(pointer, deltaTime) : 0f;
            switch (State)
            {
                case RodState.Idle:
                    PlaceBobberAtTip();
                    if (!acceptInput) break;
                    if (pointer.SecondaryPressed)
                    {
                        Stow();
                        annex.Log(new AbsurdEvent("stow", "rod") { inputMode = pointer.InputMode });
                        return;
                    }
                    if (pointer.TriggerPressed && !pointer.PressConsumed) BeginCharge();
                    break;
                case RodState.Charging:
                    PlaceBobberAtTip();
                    if (!acceptInput) State = RodState.Idle;
                    else if (!pointer.TriggerDown) Cast(pointer);
                    else if (!pointer.IsXR && Time.time >= nextChargeTick) ChargeTick();
                    break;
                case RodState.Flying:
                    Fly(pointer, deltaTime);
                    if (State == RodState.Flying && acceptInput && pointer.SecondaryPressed) Retract(pointer, "cancelled");
                    break;
                case RodState.Landed:
                    if (acceptInput && pointer.SecondaryPressed) Retract(pointer, "cancelled");
                    else if (acceptInput && pointer.TriggerPressed && !pointer.PressConsumed) BeginCharge();
                    else if (reel > 0f) ReelBobber(reel);
                    break;
                case RodState.Hooked:
                    if (Hooked == null) State = RodState.Idle;
                    else if (Hooked.decoy && Time.time - hookTime >= DecoyDropDelay) DropHooked("decoy", true);
                    else if (acceptInput && pointer.SecondaryPressed) DropHooked("unhooked", true);
                    else
                    {
                        if (reel > 0f) Pull(pointer, reel);
                        if (State == RodState.Hooked) bobber.position = Hooked.transform.TransformPoint(hookLocal);
                    }
                    break;
                case RodState.Caught:
                    if (Hooked == null) State = RodState.Idle;
                    else if (acceptInput && pointer.SecondaryPressed) DropHooked("dropped", true);
                    else Hang();
                    break;
            }
            if (pointer.IsXR)
            {
                lastAim = pointer.Aim.rotation;
                hasAim = true;
            }
            UpdateLine();
        }

        private Transform AimParent(AbsurdPointer pointer)
        {
            if (!pointer.IsXR)
                return annex.App != null && annex.App.headCamera != null ? annex.App.Head : null;
            if (pointer.Interactor == null) return null;
            return pointer.Interactor.rayOriginTransform != null
                ? pointer.Interactor.rayOriginTransform : pointer.Interactor.transform;
        }

        private float ReelInput(AbsurdPointer pointer, float deltaTime)
        {
            float metres = pointer.PrimaryHeld ? HeldReelSpeed * deltaTime : 0f;
            if (!pointer.IsXR) return metres + Mathf.Abs(pointer.ScrollNotches) * NotchMetres;
            if (!hasAim) return metres;
            float twist = Mathf.Abs(ForcedPerspectiveMath.TwistAboutForward(lastAim, pointer.Aim.rotation));
            return twist > TwistDeadbandDeg ? metres + twist * ReelMetresPerTurn / 360f : metres;
        }

        private void BeginCharge()
        {
            State = RodState.Charging;
            chargeStart = Time.time;
            nextChargeTick = Time.time;
        }

        private void ChargeTick()
        {
            nextChargeTick = Time.time + .15f;
            float charge = Mathf.Clamp01((Time.time - chargeStart) / 1.2f);
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Tick, tip.position, .4f, 1f + charge);
        }

        private void Cast(AbsurdPointer pointer)
        {
            Vector3 origin = tip.position;
            Vector3 velocity;
            float aimDistance = float.NaN;
            // Both devices aim with their pointer ray; effort (desktop charge, Quest swing speed) only sets the power,
            // so a weak throw falls short instead of changing direction.
            castSpeed = pointer.IsXR
                ? Mathf.Clamp(TipSpeed() * 2.5f, 3f, 18f)
                : ForcedPerspectiveMath.DesktopCastSpeed(Time.time - chargeStart);
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            bool hasTarget = AbsurdPhysics.Raycast(physics, pointer.Ray.origin, pointer.Ray.direction, MaxLine, hits,
                null, out RaycastHit hit);
            Vector3 aim = hasTarget ? hit.point : pointer.Ray.GetPoint(30f);
            Vector3 delta = aim - origin;
            Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
            float x = horizontal.magnitude;
            Vector3 flat = x > 1e-3f ? horizontal / x : Flatten(pointer.Ray.direction, annex.App.Head.forward);
            float elevation = hasTarget || !pointer.IsXR
                ? ForcedPerspectiveMath.LaunchElevation(x, delta.y, castSpeed, Gravity) : float.NaN;
            bool aimed = !float.IsNaN(elevation);
            if (aimed) aimDistance = delta.magnitude;
            else if (pointer.IsXR)
            {
                Vector3 forward = pointer.Aim.rotation * Vector3.forward;
                flat = Flatten(forward, annex.App.Head.forward);
                elevation = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg, 10f, 60f) *
                    Mathf.Deg2Rad;
            }
            else elevation = 45f * Mathf.Deg2Rad;
            velocity = (flat * Mathf.Cos(elevation) + Vector3.up * Mathf.Sin(elevation)) * castSpeed;
            flightVelocity = velocity;
            flightStart = Time.time;
            bobber.position = origin;
            State = RodState.Flying;
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Whoosh, origin, .7f, Mathf.Lerp(.8f, 1.3f, castSpeed / 18f));
            pointer.Haptic(.25f, .05f);
            annex.Log(new AbsurdEvent("cast", "rod")
            {
                speed = castSpeed, distance = aimDistance, inputMode = pointer.InputMode,
                response = aimed ? "aimed" : "out_of_reach"
            });
        }

        private void Fly(AbsurdPointer pointer, float deltaTime)
        {
            Vector3 position = bobber.position;
            flightVelocity += Vector3.down * (Gravity * deltaTime);
            Vector3 step = flightVelocity * deltaTime;
            float length = step.magnitude;
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            if (length > 1e-5f && AbsurdPhysics.SphereCast(physics, position, BobberRadius, step / length, length, hits,
                    null, out RaycastHit hit))
            {
                bobber.position = position + step / length * hit.distance;
                AbsurdBody body = hit.collider.GetComponentInParent<AbsurdBody>();
                if (body != null && body.catchable && !body.Held && !body.Locked) Hook(pointer, body, hit.point);
                else Land(pointer, hit);
                return;
            }
            bobber.position = position + step;
            if (Time.time - flightStart > FlightTimeout ||
                annex.transform.InverseTransformPoint(bobber.position).y < -5f ||
                Vector3.Distance(bobber.position, tip.position) > MaxLine)
                Retract(pointer, "lost");
        }

        private void Hook(AbsurdPointer pointer, AbsurdBody body, Vector3 point)
        {
            Hooked = body;
            body.Acquire(this);
            hookLocal = body.transform.InverseTransformPoint(point);
            hookTime = Time.time;
            reeled = 0f;
            State = RodState.Hooked;
            pointer.Haptic(.6f, .1f);
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Plop, point, .8f);
            annex.Log(new AbsurdEvent("hook", body.id)
            {
                distance = Vector3.Distance(annex.App.Head.position, point),
                line = Vector3.Distance(tip.position, point),
                speed = castSpeed,
                scaleRatio = body.Ratio,
                mass = body.Body.mass,
                inputMode = pointer.InputMode,
                response = body.decoy ? "decoy" : null
            });
            annex.OnHooked(body);
        }

        private void Land(AbsurdPointer pointer, RaycastHit hit)
        {
            State = RodState.Landed;
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Plop, bobber.position, .5f, 1.2f);
            annex.Log(new AbsurdEvent("land", hit.collider.name)
            {
                line = Vector3.Distance(tip.position, bobber.position), speed = castSpeed, inputMode = pointer.InputMode
            });
        }

        private void ReelBobber(float metres)
        {
            Vector3 anchor = tip.position + Vector3.down * HangBelowTip;
            bobber.position = Vector3.MoveTowards(bobber.position, anchor, metres);
            if ((bobber.position - anchor).sqrMagnitude < .09f) State = RodState.Idle;
        }

        private void Retract(AbsurdPointer pointer, string reason)
        {
            State = RodState.Idle;
            PlaceBobberAtTip();
            annex.Log(new AbsurdEvent("retract", "rod") { response = reason, inputMode = pointer.InputMode });
        }

        /// <summary>Reel step: move the hook point toward the tip and rescale by the eye-distance ratio (constant visual angle).</summary>
        private void Pull(AbsurdPointer pointer, float metres)
        {
            Transform target = Hooked.transform;
            Vector3 hook = target.TransformPoint(hookLocal);
            Vector3 tipPosition = tip.position;
            float length = Vector3.Distance(hook, tipPosition);
            float step = Mathf.Min(metres, Mathf.Max(0f, length - CatchLine));
            if (step > 0f)
            {
                Vector3 next = Vector3.MoveTowards(hook, tipPosition, step);
                Vector3 eye = annex.App.Head.position;
                float before = Vector3.Distance(hook, eye);
                if (before > 1e-3f) Hooked.SetScaleRatio(Hooked.Ratio * Vector3.Distance(next, eye) / before);
                target.position += next - target.TransformPoint(hookLocal);
                reeled += step;
            }
            if (length - step <= CatchLine + 1e-3f) Catch(pointer);
        }

        private void Catch(AbsurdPointer pointer)
        {
            State = RodState.Caught;
            Hooked.MarkCaught();
            Hooked.SetDangling(true);
            Hang();
            float seconds = Time.time - hookTime;
            pointer.Haptic(.5f, .08f);
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Chime, tip.position, .5f, 1.4f);
            annex.Log(new AbsurdEvent("catch", Hooked.id)
            {
                line = reeled,
                speed = seconds > 1e-3f ? reeled / seconds : float.NaN,
                rtMs = seconds * 1000f,
                scaleRatio = Hooked.Ratio,
                mass = Hooked.Body.mass,
                inputMode = pointer.InputMode
            });
            annex.OnCaught(Hooked);
        }

        private void Hang()
        {
            Transform target = Hooked.transform;
            Vector3 anchor = tip.position + Vector3.down * HangBelowTip;
            target.position += anchor - target.TransformPoint(hookLocal);
            bobber.position = anchor;
        }

        private void DropHooked(string reason, bool log)
        {
            AbsurdBody body = Hooked;
            if (body == null) return;
            Hooked = null;
            body.ReleaseOwner(this);
            if (State == RodState.Hooked || State == RodState.Caught) State = RodState.Idle;
            PlaceBobberAtTip();
            if (!log || annex == null) return;
            annex.Log(new AbsurdEvent("drop", body.id)
            {
                response = reason,
                scaleRatio = body.Ratio,
                mass = body.Body.mass,
                inputMode = Pointer != null ? Pointer.InputMode : null
            });
        }

        private void PlaceBobberAtTip()
        {
            if (bobber != null && tip != null) bobber.position = tip.position + Vector3.down * HangBelowTip;
        }

        private void SetLineVisible(bool visible)
        {
            if (line != null) line.enabled = visible;
            if (bobber != null) bobber.gameObject.SetActive(visible);
        }

        /// <summary>Tip samples in player-root space, so walking or snap-turning never adds cast speed.</summary>
        private void SampleTip()
        {
            Transform root = annex.App != null ? annex.App.playerRoot : null;
            tipHead = (tipHead + 1) % TipSamples;
            tipPositions[tipHead] = root != null ? root.InverseTransformPoint(tip.position) : tip.position;
            tipTimes[tipHead] = Time.unscaledTime;
            if (tipCount < TipSamples) tipCount++;
        }

        private float TipSpeed()
        {
            if (tipCount < 2) return 0f;
            float now = tipTimes[tipHead];
            int oldest = tipHead;
            for (int i = 1; i < tipCount; i++)
            {
                oldest = (tipHead - i + TipSamples) % TipSamples;
                if (now - tipTimes[oldest] >= VelocityWindow) break;
            }
            float elapsed = now - tipTimes[oldest];
            return elapsed > 1e-4f ? Vector3.Distance(tipPositions[tipHead], tipPositions[oldest]) / elapsed : 0f;
        }

        private void UpdateLine()
        {
            if (line == null) return;
            Vector3 start = tip.position;
            Vector3 end = bobber.position;
            float length = Vector3.Distance(start, end);
            float sag = State == RodState.Flying || State == RodState.Landed ? Mathf.Min(length * .08f, 1.5f) :
                State == RodState.Hooked ? Mathf.Min(length * .02f, .5f) : 0f;
            for (int i = 0; i < LinePoints; i++)
            {
                float t = i / (float)(LinePoints - 1);
                points[i] = Vector3.Lerp(start, end, t) + Vector3.down * (sag * 4f * t * (1f - t));
            }
            line.positionCount = LinePoints;
            line.SetPositions(points);
        }

        private static Vector3 Flatten(Vector3 direction, Vector3 fallback)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f)
            {
                direction = fallback;
                direction.y = 0f;
            }
            return direction.sqrMagnitude < 1e-6f ? Vector3.forward : direction.normalized;
        }
    }
}
