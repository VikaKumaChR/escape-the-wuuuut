using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A prop that forced perspective or the fishing line can resize. Mass follows volume (m0·r³), so a crate that
    /// looked big lands like it is big. Whoever holds it (grab or rod) owns its collider and kinematic state.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class AbsurdBody : MonoBehaviour, IAbsurdResettable, IAbsurdFreezable, IAbsurdShootable
    {
        public AbsurdAnnex annex;
        public string id = "prop";
        public float authoredMass = 10f;
        public bool authoredKinematic;
        public float minRatio = .1f;
        public float maxRatio = 8f;
        public bool catchable = true;
        [Tooltip("Off for the key: it can only be grabbed after the rod has caught it once (no climbing shortcut).")]
        public bool grabBeforeCatch = true;
        [Tooltip("Hooking it plays the boot joke and it slips off the line.")]
        public bool decoy;
        [Tooltip("Drifts in the air (AbsurdFloat) until it is hooked or shot; from then on it falls like any prop. " +
            "A reset floats it again.")]
        public bool floatsUntilHooked;

        private Vector3 authoredPosition, authoredScale, stashedVelocity, stashedAngular;
        private Quaternion authoredRotation = Quaternion.identity;
        private bool initialized, frozen, dangling, ignoringPlayer, hasStash, pendingImpact, floating;
        private float lastThud;

        /// <summary>True while it still drifts where it was authored (not yet hooked, shot or dropped).</summary>
        public bool Floating => floating;

        public Rigidbody Body { get; private set; }
        public BoxCollider Box { get; private set; }
        public MonoBehaviour Owner { get; private set; }
        public bool Held => Owner != null;
        public bool Dangling => dangling;
        public bool Locked { get; private set; }
        public bool Caught { get; private set; }
        public float Ratio { get; private set; } = 1f;

        /// <summary>World half extents along the prop's own axes.</summary>
        public Vector3 HalfExtents
        {
            get
            {
                Initialize();
                Vector3 extents = Vector3.Scale(transform.lossyScale, Box.size) * .5f;
                return new Vector3(Mathf.Abs(extents.x), Mathf.Abs(extents.y), Mathf.Abs(extents.z));
            }
        }

        /// <summary>Largest world extent in metres (what the size socket judges).</summary>
        public float Size
        {
            get
            {
                Vector3 half = HalfExtents;
                return 2f * Mathf.Max(half.x, Mathf.Max(half.y, half.z));
            }
        }

        public Vector3 Center
        {
            get
            {
                Initialize();
                return transform.TransformPoint(Box.center);
            }
        }

        private static CharacterController Motor
        {
            get
            {
                DepthLabApp app = DepthLabApp.Instance;
                return app != null && app.input != null ? app.input.motor : null;
            }
        }

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            Body = GetComponent<Rigidbody>();
            Box = GetComponent<BoxCollider>();
            if (annex == null) annex = GetComponentInParent<AbsurdAnnex>();
            authoredPosition = transform.localPosition;
            authoredRotation = transform.localRotation;
            authoredScale = transform.localScale;
            floating = floatsUntilHooked;
            Body.mass = authoredMass;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.isKinematic = authoredKinematic || floating;
        }

        /// <summary>Takes the prop out of the simulation: kinematic, collider off, moved by its owner each frame.</summary>
        public void Acquire(MonoBehaviour owner)
        {
            Initialize();
            IgnorePlayer(false);
            floating = false;
            Owner = owner;
            dangling = false;
            pendingImpact = false;
            StopMotion();
            Box.enabled = false;
            Body.interpolation = RigidbodyInterpolation.None;
            ApplyKinematic();
        }

        /// <summary>A caught prop hangs from the rod with its collider on (sockets can see it) but never pushes the player.</summary>
        public void SetDangling(bool value)
        {
            Initialize();
            dangling = value && Held;
            Box.enabled = dangling || !Held;
            IgnorePlayer(dangling);
        }

        public void ReleaseOwner(MonoBehaviour owner)
        {
            Initialize();
            if (!ReferenceEquals(Owner, owner)) return;
            Owner = null;
            dangling = false;
            Box.enabled = true;
            ApplyKinematic();
            StopMotion();
            PushOutOfPlayer();
            IgnorePlayer(false);
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            pendingImpact = !Body.isKinematic;
        }

        public void SetLocked(bool value)
        {
            Initialize();
            Locked = value;
            ApplyKinematic();
        }

        internal void MarkCaught()
        {
            Caught = true;
        }

        /// <summary>A shot knocks a floating part out of the air; held or locked props only take the rifle's impulse.</summary>
        public void Shot(Vector3 point, Vector3 direction, AbsurdPointer pointer)
        {
            Initialize();
            if (!floating || Held || Locked) return;
            floating = false;
            ApplyKinematic();
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            pendingImpact = true;
            if (annex != null) annex.Log(new AbsurdEvent("knocked_down", id));
        }

        public void SetScaleRatio(float ratio)
        {
            Initialize();
            if (float.IsNaN(ratio) || float.IsInfinity(ratio)) return;
            Ratio = Mathf.Clamp(ratio, minRatio, maxRatio);
            transform.localScale = authoredScale * Ratio;
            Body.mass = ForcedPerspectiveMath.MassForScale(authoredMass, Ratio);
        }

        public void SetFrozen(bool value)
        {
            Initialize();
            if (frozen == value) return;
            if (value && !Body.isKinematic)
            {
                stashedVelocity = Body.linearVelocity;
                stashedAngular = Body.angularVelocity;
                hasStash = true;
            }
            frozen = value;
            ApplyKinematic();
            if (value) return;
            if (hasStash && !Body.isKinematic)
            {
                Body.linearVelocity = stashedVelocity;
                Body.angularVelocity = stashedAngular;
            }
            hasStash = false;
        }

        public void ResetState()
        {
            Initialize();
            IgnorePlayer(false);
            Owner = null;
            dangling = false;
            Locked = false;
            Caught = false;
            frozen = false;
            hasStash = false;
            pendingImpact = false;
            StopMotion();
            Body.isKinematic = true;
            transform.localPosition = authoredPosition;
            transform.localRotation = authoredRotation;
            transform.localScale = authoredScale;
            Ratio = 1f;
            Body.mass = authoredMass;
            Box.enabled = true;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            floating = floatsUntilHooked;
            Body.isKinematic = authoredKinematic || floating;
            lastThud = 0f;
        }

        private void Update()
        {
            if (Held || Locked || annex == null || !annex.Active) return;
            if (annex.transform.InverseTransformPoint(transform.position).y > -5f) return;
            ResetState();
            Physics.SyncTransforms();
            annex.Log(new AbsurdEvent("respawn", id));
            annex.Cue(AbsurdCue.Respawn, false);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (annex == null || !annex.Active) return;
            float speed = collision.relativeVelocity.magnitude;
            if (speed < 1.5f || Time.time - lastThud < .12f) return;
            lastThud = Time.time;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            float weight = Mathf.Clamp01(Mathf.Log10(1f + Body.mass) / 3f);
            if (annex.Sfx != null)
                annex.Sfx.Play(SfxKind.Thud, point, Mathf.Clamp01(speed / 6f) * Mathf.Lerp(.35f, 1f, weight),
                    Mathf.Clamp(1f / Mathf.Sqrt(Ratio), .5f, 2f));
            if (!pendingImpact) return;
            pendingImpact = false;
            annex.Log(new AbsurdEvent("impact", id) { speed = speed, mass = Body.mass, scaleRatio = Ratio });
        }

        private void ApplyKinematic()
        {
            bool kinematic = authoredKinematic || floating || Held || frozen || Locked;
            if (kinematic == Body.isKinematic) return;
            if (kinematic) StopMotion();
            Body.isKinematic = kinematic;
        }

        private void StopMotion()
        {
            if (Body.isKinematic) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }

        private void IgnorePlayer(bool ignore)
        {
            if (ignoringPlayer == ignore) return;
            CharacterController motor = Motor;
            if (motor == null || !Box.enabled)
            {
                ignoringPlayer = false;
                return;
            }
            Physics.IgnoreCollision(Box, motor, ignore);
            ignoringPlayer = ignore;
        }

        /// <summary>Separating-axis nudge so a prop released inside the player capsule pops out horizontally.</summary>
        private void PushOutOfPlayer()
        {
            CharacterController motor = Motor;
            if (motor == null || !motor.enabled || Locked) return;
            Transform motorTransform = motor.transform;
            Vector3 scale = motorTransform.lossyScale;
            float radius = motor.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float halfHeight = Mathf.Max(motor.height * Mathf.Abs(scale.y) * .5f, radius);
            Vector3 capsule = motorTransform.TransformPoint(motor.center);
            Vector3 center = Center;
            Vector3 half = HalfExtents;
            Quaternion rotation = transform.rotation;
            float halfY = ForcedPerspectiveMath.HalfDepthAlong(half, rotation, Vector3.up);
            if (center.y - halfY >= capsule.y + halfHeight || center.y + halfY <= capsule.y - halfHeight) return;
            Vector3 away = center - capsule;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-6f)
            {
                away = motorTransform.forward;
                away.y = 0f;
                if (away.sqrMagnitude < 1e-6f) away = Vector3.forward;
            }
            away.Normalize();
            float reach = ForcedPerspectiveMath.HalfDepthAlong(half, rotation, away) + radius + motor.skinWidth + .02f;
            float along = Vector3.Dot(center - capsule, away);
            if (along >= reach) return;
            transform.position += away * (reach - along);
            Physics.SyncTransforms();
        }
    }
}
