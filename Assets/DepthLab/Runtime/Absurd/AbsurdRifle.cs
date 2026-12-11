using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The assault rifle. Click (or trigger) it on its stand to take it; the trigger then fires along the pointer ray
    /// (cursor ray on desktop, controller ray in Quest): muzzle flash from the pack's particle sheet, the given
    /// gunshot sound, a controller pulse, and an impulse on any movable prop that is hit. Recoil kicks only the gun
    /// model, never the camera. Unlimited ammunition. F (desktop) or B/Y (Quest) drops it with physics; out of reach
    /// it goes back to its stand.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdRifle : MonoBehaviour, IAbsurdClickable, IAbsurdResettable
    {
        public const float Range = 60f;
        private static readonly Vector3 DesktopOffset = new Vector3(.24f, -.24f, .48f);
        private static readonly Vector3 DesktopEuler = new Vector3(0f, -3f, 0f);

        public AbsurdAnnex annex;
        [Tooltip("The visible model; recoil moves only this.")]
        public Transform model;
        public Transform muzzle;
        public Transform stand;
        public ParticleSystem muzzleFlash;
        public ParticleSystem impact;
        [Range(0f, 20f)] public float impulse = 6f;
        [Range(.05f, 1f)] public float cooldown = .2f;
        [Tooltip("Set for a gun that floats in the hall (the AK-47): it is fished out first, and goes back to " +
            "floating instead of to a stand.")]
        public AbsurdBody floatingBody;
        [Tooltip("Telemetry id of this gun.")]
        public string id = "rifle";
        [Tooltip("This gun's own shot sounds (one picked per shot); empty uses the shared gunshot sounds.")]
        public AudioClip[] shotClips = new AudioClip[0];
        [Range(0f, 1.5f)] public float shotVolume = .75f;
        [Tooltip("A floating gun's size in the hand relative to its size in the air (the mobile-suit guns are huge).")]
        [Range(.1f, 2f)] public float heldRatio = 1f;

        private readonly RaycastHit[] hits = new RaycastHit[24];
        private Rigidbody body;
        private Collider[] colliders;
        private Transform home;
        private Vector3 modelRest;
        private Quaternion modelRestRotation = Quaternion.identity;
        private float nextShot, kick, lostTime;
        private bool cached;

        public AbsurdPointer Pointer { get; private set; }
        public bool Dropped { get; private set; }

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>(true);
            home = transform.parent;
            if (model != null)
            {
                modelRest = model.localPosition;
                modelRestRotation = model.localRotation;
            }
        }

        public bool CanClick(AbsurdPointer pointer, RaycastHit hit)
        {
            // A floating gun must be fished (or shot) down first; once it has fallen it can be clicked like the AK-12.
            if (floatingBody != null && floatingBody.Floating) return false;
            return annex != null && annex.Active && Pointer == null;
        }

        public void Click(AbsurdPointer pointer, RaycastHit hit)
        {
            Equip(pointer);
        }

        public void Equip(AbsurdPointer pointer)
        {
            Cache();
            Transform parent = AimParent(pointer);
            if (parent == null) return;
            if (pointer.Rod != null) pointer.Rod.Stow();
            if (pointer.Rifle != null && pointer.Rifle != this) pointer.Rifle.Stow();
            if (Pointer != null && Pointer != pointer) Pointer.Rifle = null;
            Pointer = pointer;
            pointer.Rifle = this;
            Dropped = false;
            if (floatingBody != null)
            {
                // Reeling shrank it to keep its visual angle; in the hand it is a full-size gun again (a mobile-suit
                // gun is brought down to something a person can still hold).
                floatingBody.Acquire(this);
                floatingBody.SetScaleRatio(heldRatio);
            }
            SetPhysical(false);
            // A collider riding on the head or controller would bump the player's own motor and the props.
            SetColliders(false);
            transform.SetParent(parent, false);
            if (pointer.IsXR)
            {
                transform.localPosition = new Vector3(0f, -.03f, .02f);
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                transform.localPosition = DesktopOffset;
                transform.localRotation = Quaternion.Euler(DesktopEuler);
            }
            // While held, the gun must not stop its own shots or the cast line.
            SetLayer(2);
            nextShot = Time.time + .25f;
            if (annex != null)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Pickup, parent.position, .9f);
                annex.Log(new AbsurdEvent("equip", id) { inputMode = pointer.InputMode });
                annex.OnRifleEquipped(pointer);
            }
        }

        /// <summary>Back on the stand (reset, unreachable, or the rod was taken by the same hand).</summary>
        public void Stow()
        {
            Cache();
            if (Pointer != null && Pointer.Rifle == this) Pointer.Rifle = null;
            Pointer = null;
            Dropped = false;
            SetPhysical(false);
            SetColliders(true);
            SetLayer(0);
            if (floatingBody != null)
            {
                // Back up into the air where it was found, drifting again.
                transform.SetParent(home, false);
                floatingBody.ResetState();
            }
            else if (stand != null)
            {
                transform.SetParent(stand, false);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
            kick = 0f;
            ApplyKick();
        }

        public void ResetState()
        {
            Stow();
        }

        internal void Tick(AbsurdPointer pointer, float deltaTime, bool acceptInput)
        {
            if (pointer != Pointer) return;
            if (acceptInput && pointer.SecondaryPressed)
            {
                Drop(pointer);
                return;
            }
            if (acceptInput && pointer.TriggerPressed && !pointer.PressConsumed && Time.time >= nextShot)
                Fire(pointer);
            kick = Mathf.MoveTowards(kick, 0f, deltaTime * 9f);
            ApplyKick();
        }

        private void Fire(AbsurdPointer pointer)
        {
            nextShot = Time.time + cooldown;
            kick = 1f;
            ApplyKick();
            Vector3 from = muzzle != null ? muzzle.position : transform.position;
            if (muzzleFlash != null)
            {
                muzzleFlash.transform.SetPositionAndRotation(from, Quaternion.LookRotation(pointer.Ray.direction));
                muzzleFlash.Play(true);
            }
            pointer.Haptic(.7f, .07f);
            string target = "miss";
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            if (AbsurdPhysics.Raycast(physics, pointer.Ray.origin, pointer.Ray.direction, Range, hits, null,
                    out RaycastHit hit))
            {
                target = hit.collider.name;
                if (impact != null)
                {
                    impact.transform.SetPositionAndRotation(hit.point + hit.normal * .02f,
                        Quaternion.LookRotation(hit.normal));
                    impact.Play(true);
                }
                AbsurdExplosive explosive = hit.collider.GetComponentInParent<AbsurdExplosive>();
                if (explosive != null) explosive.Explode("shot");
                // Statues, the guard and floating parts react first (a floating part falls), then the impulse.
                IAbsurdShootable shootable = hit.collider.GetComponentInParent<IAbsurdShootable>();
                if (shootable != null && !ReferenceEquals(shootable, this))
                    shootable.Shot(hit.point, pointer.Ray.direction, pointer);
                Rigidbody struck = hit.rigidbody;
                if (struck != null && !struck.isKinematic && !AbsurdPhysics.IsPlayer(hit.collider))
                    struck.AddForceAtPosition(pointer.Ray.direction.normalized * impulse * Mathf.Clamp(struck.mass, .5f, 8f),
                        hit.point, ForceMode.Impulse);
                if (annex != null && annex.Sfx != null) annex.Sfx.Play(SfxKind.Thud, hit.point, .45f, 1.3f);
            }
            if (annex != null)
            {
                if (annex.Sfx != null)
                {
                    AudioClip own = shotClips != null && shotClips.Length > 0
                        ? shotClips[Random.Range(0, shotClips.Length)] : null;
                    if (own != null) annex.Sfx.PlayClip(own, from, shotVolume);
                    else annex.Sfx.Play(SfxKind.Gunshot, from, shotVolume);
                }
                annex.Log(new AbsurdEvent("shot", target) { inputMode = pointer.InputMode, response = id });
            }
        }

        private void Drop(AbsurdPointer pointer)
        {
            Transform head = annex != null && annex.App != null ? annex.App.Head : null;
            Vector3 toss = head != null ? head.forward * 1.2f : Vector3.forward;
            Pointer = null;
            if (pointer.Rifle == this) pointer.Rifle = null;
            transform.SetParent(annex != null ? annex.transform : null, true);
            Dropped = true;
            lostTime = 0f;
            SetLayer(0);
            SetColliders(true);
            SetPhysical(true);
            if (floatingBody != null) floatingBody.ReleaseOwner(this);
            if (body != null) body.linearVelocity = toss + Vector3.up * .5f;
            kick = 0f;
            ApplyKick();
            if (annex != null) annex.Log(new AbsurdEvent("drop", id) { inputMode = pointer.InputMode });
        }

        private void Update()
        {
            if (!Dropped || annex == null || annex.App != null && annex.App.IsPaused) return;
            // Unreachable: fell out of the walkable floor plan or through the floor. Back to the stand after a beat.
            Vector3 local = annex.transform.InverseTransformPoint(transform.position);
            bool reachable = local.y > -.5f && AbsurdLayout.ZoneAt(local) != AbsurdZone.Outside;
            lostTime = reachable ? 0f : lostTime + Time.deltaTime;
            if (lostTime > 2f)
            {
                annex.Log(new AbsurdEvent("respawn", id));
                Stow();
            }
        }

        /// <summary>A floating gun the rod just reeled in: the rod goes back to its rack and the gun is in the hand.</summary>
        public void TakeFromLine(AbsurdPointer pointer)
        {
            Cache();
            Dropped = false;
            Equip(pointer);
        }

        private Transform AimParent(AbsurdPointer pointer)
        {
            if (annex == null) return null;
            if (!pointer.IsXR)
                return annex.App != null && annex.App.headCamera != null ? annex.App.Head : null;
            if (pointer.Interactor == null) return null;
            return pointer.Interactor.rayOriginTransform != null
                ? pointer.Interactor.rayOriginTransform : pointer.Interactor.transform;
        }

        private void SetPhysical(bool physical)
        {
            if (body != null)
            {
                body.isKinematic = !physical;
                body.useGravity = physical;
                if (!physical) body.interpolation = RigidbodyInterpolation.None;
                else body.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        private void SetColliders(bool enabled)
        {
            foreach (Collider part in colliders)
                if (part != null) part.enabled = enabled;
        }

        private void SetLayer(int layer)
        {
            foreach (Transform part in GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
        }

        private void ApplyKick()
        {
            if (model == null) return;
            model.localPosition = modelRest + Vector3.back * (.035f * kick);
            model.localRotation = modelRestRotation * Quaternion.Euler(-5f * kick, 0f, 0f);
        }
    }
}
