using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A "deified" mobile-suit statue: it floats above a glowing pedestal, turns slowly on its own (≤ 15°/s, well
    /// under what pulls the eye in VR) and bobs, with a halo behind its head and glyphs rising around it. The rifle
    /// chips it (flash and a short shudder of the statue only, never the camera); at zero health it blows apart into
    /// chunks, and reforms after <see cref="respawnSeconds"/>. Telemetry: idol_hit, idol_destroyed, idol_reformed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdIdol : MonoBehaviour, IAbsurdShootable, IAbsurdResettable, IAbsurdFreezable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public AbsurdAnnex annex;
        public string id = "idol";
        [Tooltip("Bobs and spins; carries the model, halo and hit collider.")]
        public Transform levitator;
        public Transform model;
        public Transform halo;
        public Light glow;
        public ParticleSystem aura, sparks, blast, smoke;
        public Light flash;
        public Material debrisMaterial;
        [Range(0f, 3f)] public float hoverHeight = .55f;
        [Range(0f, .4f)] public float bobAmplitude = .12f;
        [Range(2f, 20f)] public float bobPeriod = 6.5f;
        [Range(-15f, 15f)] public float spinDegreesPerSecond = 12f;
        [Range(1, 30)] public int maxHealth = 8;
        [Range(3f, 60f)] public float respawnSeconds = 15f;
        [Range(.2f, 3f)] public float debrisSize = .45f;

        private const int DebrisCount = 8;
        private const float ReformSeconds = 1.6f;
        private Renderer[] renderers;
        private Collider[] colliders;
        private MaterialPropertyBlock block;
        private Rigidbody[] debris;
        private float spin, phase, flashTime = -10f, shudder, timer, flashLight, debrisAge;
        private int health;
        private bool cached, frozen;
        private Color glowColor;
        private float glowIntensity;
        private Vector3 modelScale;

        private enum State { Alive, Destroyed, Reforming }
        private State state;

        public int Health => health;
        public bool Destroyed => state == State.Destroyed;

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            if (levitator == null) levitator = transform;
            renderers = model != null ? model.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            colliders = levitator.GetComponentsInChildren<Collider>(true);
            block = new MaterialPropertyBlock();
            modelScale = model != null ? model.localScale : Vector3.one;
            phase = Mathf.Repeat(transform.position.x * 1.3f + transform.position.z * .7f, Mathf.PI * 2f);
            spin = phase * 40f;
            if (glow != null)
            {
                glowColor = glow.color;
                glowIntensity = glow.intensity;
            }
            health = maxHealth;
            BuildDebris();
        }

        public void ResetState()
        {
            Cache();
            state = State.Alive;
            health = maxHealth;
            timer = 0f;
            shudder = 0f;
            flashLight = 0f;
            SetVisible(true);
            if (model != null) model.localScale = modelScale;
            if (glow != null)
            {
                glow.color = glowColor;
                glow.intensity = glowIntensity;
            }
            if (flash != null) flash.enabled = false;
            HideDebris();
            Tint(0f, Color.white);
        }

        public void SetFrozen(bool value)
        {
            frozen = value;
            if (debris == null) return;
            foreach (Rigidbody piece in debris)
                if (piece != null && piece.gameObject.activeSelf) piece.isKinematic = value;
        }

        public void Shot(Vector3 point, Vector3 direction, AbsurdPointer pointer)
        {
            Cache();
            if (state != State.Alive) return;
            health--;
            flashTime = Time.time;
            shudder = 1f;
            if (sparks != null)
            {
                sparks.transform.position = point;
                sparks.Play(true);
            }
            if (annex != null)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Clank, point, .55f, Random.Range(.9f, 1.15f));
                annex.Log(new AbsurdEvent("idol_hit", id) { response = health.ToString() });
            }
            if (health <= 0) Shatter(direction);
        }

        private void Shatter(Vector3 direction)
        {
            state = State.Destroyed;
            timer = respawnSeconds;
            Vector3 centre = Centre();
            SetVisible(false);
            if (blast != null)
            {
                blast.transform.position = centre;
                blast.Play(true);
            }
            if (smoke != null)
            {
                smoke.transform.position = centre;
                smoke.Play(true);
            }
            flashLight = 1f;
            if (flash != null)
            {
                flash.transform.position = centre;
                flash.enabled = true;
            }
            if (glow != null)
            {
                glow.color = new Color(.9f, .25f, .15f);
                glow.intensity = glowIntensity * .35f;
            }
            LaunchDebris(centre, direction);
            if (annex == null) return;
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.StatueBlast, centre, 1f, Random.Range(.92f, 1.06f));
            annex.Log(new AbsurdEvent("idol_destroyed", id));
        }

        private void Update()
        {
            DepthLabApp app = annex != null ? annex.App : DepthLabApp.Instance;
            if (frozen || app != null && app.IsPaused) return;
            Cache();
            float dt = Time.deltaTime;
            spin += spinDegreesPerSecond * dt;
            float bob = Mathf.Sin(Time.time * Mathf.PI * 2f / bobPeriod + phase) * bobAmplitude;
            shudder = Mathf.MoveTowards(shudder, 0f, dt * 6f);
            Vector3 jitter = shudder > 0f
                ? new Vector3(Mathf.Sin(Time.time * 83f), 0f, Mathf.Cos(Time.time * 71f)) * (.04f * shudder)
                : Vector3.zero;
            levitator.localPosition = Vector3.up * (hoverHeight + bob) + jitter;
            levitator.localRotation = Quaternion.AngleAxis(spin, Vector3.up);
            if (halo != null) halo.localRotation = Quaternion.AngleAxis(-spin * 1.6f, Vector3.forward);

            float since = Time.time - flashTime;
            Tint(Mathf.Clamp01(1f - since / .18f), new Color(1f, .55f, .35f));

            if (flashLight > 0f)
            {
                flashLight = Mathf.MoveTowards(flashLight, 0f, dt * 2.2f);
                if (flash != null)
                {
                    flash.intensity = 5f * flashLight * flashLight;
                    if (flashLight <= 0f) flash.enabled = false;
                }
            }
            UpdateDebris(dt);

            switch (state)
            {
                case State.Destroyed:
                    timer -= dt;
                    if (timer <= 0f) BeginReform();
                    break;
                case State.Reforming:
                    timer += dt / ReformSeconds;
                    float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer));
                    if (model != null) model.localScale = modelScale * Mathf.Max(.02f, grow);
                    if (glow != null) glow.intensity = Mathf.Lerp(glowIntensity * .35f, glowIntensity * 1.8f, grow);
                    if (timer >= 1f)
                    {
                        state = State.Alive;
                        if (glow != null) glow.intensity = glowIntensity;
                    }
                    break;
            }
        }

        private void BeginReform()
        {
            state = State.Reforming;
            timer = 0f;
            health = maxHealth;
            SetVisible(true);
            if (model != null) model.localScale = modelScale * .02f;
            if (glow != null) glow.color = glowColor;
            if (aura != null) aura.Play(true);
            if (annex == null) return;
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Chime, Centre(), .7f, .7f);
            annex.Log(new AbsurdEvent("idol_reformed", id));
        }

        private Vector3 Centre()
        {
            if (renderers != null)
                foreach (Renderer part in renderers)
                    if (part != null) return part.bounds.center;
            return levitator.position + Vector3.up * 2f;
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer part in renderers)
                if (part != null) part.enabled = visible;
            foreach (Collider part in colliders)
                if (part != null) part.enabled = visible;
            if (halo != null) halo.gameObject.SetActive(visible);
            if (aura != null)
            {
                if (visible) aura.Play(true);
                else aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void Tint(float amount, Color color)
        {
            if (renderers == null) return;
            foreach (Renderer part in renderers)
            {
                if (part == null) continue;
                if (amount <= 0f)
                {
                    if (part.HasPropertyBlock()) part.SetPropertyBlock(null);
                    continue;
                }
                part.GetPropertyBlock(block);
                block.SetColor(BaseColorId, Color.Lerp(Color.white, color * 1.6f, amount));
                part.SetPropertyBlock(block);
            }
        }

        // ---------------------------------------------------------------- debris (pooled, built once)

        private void BuildDebris()
        {
            debris = new Rigidbody[DebrisCount];
            for (int i = 0; i < DebrisCount; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = name + " Debris " + i;
                piece.transform.SetParent(transform, false);
                if (debrisMaterial != null) piece.GetComponent<MeshRenderer>().sharedMaterial = debrisMaterial;
                Rigidbody body = piece.AddComponent<Rigidbody>();
                body.mass = 20f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                piece.SetActive(false);
                debris[i] = body;
            }
        }

        private void LaunchDebris(Vector3 centre, Vector3 direction)
        {
            debrisAge = 0f;
            Vector3 push = new Vector3(direction.x, 0f, direction.z).normalized;
            for (int i = 0; i < debris.Length; i++)
            {
                Rigidbody piece = debris[i];
                if (piece == null) continue;
                float size = debrisSize * Random.Range(.55f, 1.25f);
                piece.transform.localScale = new Vector3(size, size * Random.Range(.6f, 1.4f), size * Random.Range(.6f, 1.2f));
                piece.transform.SetPositionAndRotation(centre + Random.insideUnitSphere * 1.2f, Random.rotation);
                piece.gameObject.SetActive(true);
                piece.isKinematic = frozen;
                if (frozen) continue;
                Vector3 outward = (piece.position - centre).normalized;
                piece.linearVelocity = outward * Random.Range(3f, 6f) + push * 2f + Vector3.up * Random.Range(2f, 4.5f);
                piece.angularVelocity = Random.insideUnitSphere * 8f;
            }
        }

        private void UpdateDebris(float dt)
        {
            if (debris == null || state == State.Alive && debrisAge > 6f) return;
            debrisAge += dt;
            if (debrisAge < 5f) return;
            // Chunks shrink away after five seconds, so the hall never fills up with rubble.
            float scale = Mathf.Clamp01(1f - (debrisAge - 5f) / .8f);
            foreach (Rigidbody piece in debris)
            {
                if (piece == null || !piece.gameObject.activeSelf) continue;
                if (scale <= 0f) piece.gameObject.SetActive(false);
                else piece.transform.localScale *= Mathf.Lerp(1f, .9f, 1f - scale);
            }
        }

        private void HideDebris()
        {
            if (debris == null) return;
            foreach (Rigidbody piece in debris)
                if (piece != null) piece.gameObject.SetActive(false);
            debrisAge = 10f;
        }
    }
}
