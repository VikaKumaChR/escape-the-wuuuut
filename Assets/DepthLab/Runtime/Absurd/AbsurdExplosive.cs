using System;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A catchable tank that blows up when it is reeled into the player's hand (after a short fuse) or shot. The blast is local: particles made
    /// from the pack's particle sheet, a short point-light pulse, the explosion sound and an impulse on nearby props.
    /// It never moves or shakes the camera and never harms the player. Ordinary tanks come back after a while; the
    /// finale tank stays gone. Requires the AbsurdBody that the fishing rod hooks.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AbsurdBody))]
    public sealed class AbsurdExplosive : MonoBehaviour, IAbsurdResettable
    {
        public enum State { Idle, Fusing, Gone }

        public AbsurdAnnex annex;
        [Range(.2f, 3f)] public float fuseSeconds = .9f;
        [Range(1f, 12f)] public float radius = 6f;
        [Tooltip("Impulse at the centre, scaled by each prop's mass (clamped) and falling off with distance.")]
        [Range(0f, 30f)] public float impulse = 7f;
        [Tooltip("0 keeps it gone (the finale tank).")]
        public float respawnSeconds = 10f;
        public bool finale;
        public ParticleSystem blast;
        public ParticleSystem smoke;
        public Light flash;
        [Range(0f, 8f)] public float flashIntensity = 3f;

        private readonly Collider[] nearby = new Collider[48];
        private AbsurdBody body;
        private Renderer[] renderers;
        private Collider[] colliders;
        private float timer, flashTimer, blastSize = -1f, smokeSize = -1f;
        private Vector3 restScale;
        private bool cached, respawnOnce;

        public State Current { get; private set; } = State.Idle;
        public event Action<AbsurdExplosive> Exploded;

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            body = GetComponent<AbsurdBody>();
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            restScale = transform.localScale;
            if (flash != null) flash.enabled = false;
        }

        /// <summary>Lights the fuse (the catch reached the hand). Ignored unless idle.</summary>
        public void Arm()
        {
            Cache();
            if (Current != State.Idle) return;
            Current = State.Fusing;
            timer = fuseSeconds;
            if (annex != null)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Fuse, body.Center, .9f);
                annex.Log(new AbsurdEvent("fuse", body.id));
            }
        }

        /// <summary>Blows up now (shot, or the fuse ran out).</summary>
        public void Explode(string cause)
        {
            Cache();
            if (Current == State.Gone) return;
            Current = State.Gone;
            timer = respawnSeconds;
            Vector3 centre = body.Center;
            if (annex != null && annex.rod != null && annex.rod.Hooked == body) annex.rod.Detach(body);
            transform.localScale = restScale;
            SetPresent(false);
            // Comfort: the closer the head, the smaller the cloud, so a blast never fills the view (full size from
            // 5 m, a third at 1.5 m and closer). The flash dims the same way.
            float near = ProximityScale(centre);
            if (blast != null)
            {
                if (blastSize < 0f) blastSize = blast.main.startSizeMultiplier;
                ParticleSystem.MainModule main = blast.main;
                main.startSizeMultiplier = blastSize * near;
                blast.transform.position = centre;
                blast.Play(true);
            }
            if (smoke != null)
            {
                if (smokeSize < 0f) smokeSize = smoke.main.startSizeMultiplier;
                ParticleSystem.MainModule main = smoke.main;
                main.startSizeMultiplier = smokeSize * near;
                smoke.transform.position = centre;
                smoke.Play(true);
            }
            if (flash != null)
            {
                flash.transform.position = centre + Vector3.up * .5f;
                flash.enabled = true;
                flashTimer = .35f;
                flash.intensity = flashIntensity * near;
            }
            Push(centre);
            if (annex != null)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Explosion, centre, 1f);
                annex.Log(new AbsurdEvent("explode", body.id) { response = cause });
                annex.OnExploded(this);
            }
            Exploded?.Invoke(this);
        }

        /// <summary>
        /// Brings a tank that never respawns (the finale's) back once, after <paramref name="seconds"/>: it was blown
        /// up before the finale needed it, and without it the breach could never open.
        /// </summary>
        public void RespawnIn(float seconds)
        {
            Cache();
            if (Current != State.Gone) return;
            respawnOnce = true;
            timer = Mathf.Max(.1f, seconds);
        }

        public void ResetState()
        {
            Cache();
            respawnOnce = false;
            Current = State.Idle;
            timer = flashTimer = 0f;
            transform.localScale = restScale;
            SetPresent(true);
            if (flash != null) flash.enabled = false;
            if (blast != null) blast.Clear(true);
            if (smoke != null) smoke.Clear(true);
        }

        private void Update()
        {
            if (annex != null && annex.App != null && annex.App.IsPaused) return;
            float deltaTime = Time.deltaTime;
            if (flash != null && flash.enabled)
            {
                flashTimer -= deltaTime;
                flash.intensity = Mathf.Max(0f, flashIntensity * flashTimer / .35f);
                if (flashTimer <= 0f) flash.enabled = false;
            }
            switch (Current)
            {
                case State.Fusing:
                    timer -= deltaTime;
                    // A small throb (±4 %) so the player sees which catch is about to go.
                    transform.localScale = restScale * (1f + .04f * Mathf.Sin(Time.time * 40f));
                    if (timer <= 0f) Explode("fuse");
                    break;
                case State.Gone:
                    if (respawnSeconds <= 0f && !respawnOnce) break;
                    timer -= deltaTime;
                    if (timer <= 0f)
                    {
                        body.ResetState();
                        ResetState();
                        if (annex != null) annex.Log(new AbsurdEvent("respawn", body.id));
                    }
                    break;
            }
        }

        private float ProximityScale(Vector3 centre)
        {
            DepthLabApp app = annex != null ? annex.App : DepthLabApp.Instance;
            if (app == null || app.headCamera == null) return 1f;
            float distance = Vector3.Distance(app.Head.position, centre);
            return Mathf.Lerp(.33f, 1f, Mathf.InverseLerp(1.5f, 5f, distance));
        }

        private void SetPresent(bool present)
        {
            foreach (Renderer part in renderers)
                if (part != null) part.enabled = present;
            foreach (Collider part in colliders)
                if (part != null) part.enabled = present;
            if (body != null && body.Body != null)
            {
                if (!present)
                {
                    if (!body.Body.isKinematic)
                    {
                        body.Body.linearVelocity = Vector3.zero;
                        body.Body.angularVelocity = Vector3.zero;
                    }
                    body.Body.isKinematic = true;
                }
                else body.Body.isKinematic = body.authoredKinematic;
            }
        }

        private void Push(Vector3 centre)
        {
            if (impulse <= 0f) return;
            int count = Physics.OverlapSphereNonAlloc(centre, radius, nearby, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody target = nearby[i].attachedRigidbody;
                if (target == null || target.isKinematic || AbsurdPhysics.IsPlayer(nearby[i])) continue;
                if (target.transform.IsChildOf(transform)) continue;
                float mass = Mathf.Clamp(target.mass, .5f, 40f);
                target.AddExplosionForce(impulse * mass, centre, radius, .5f, ForceMode.Impulse);
            }
        }
    }
}
