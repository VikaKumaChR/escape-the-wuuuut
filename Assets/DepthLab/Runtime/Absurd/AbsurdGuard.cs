using System.Collections.Generic;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The lobby guard (the project's militia model, skinned from its own skeleton). No animation clip exists for it,
    /// so the bones are posed in code: arms down out of the bind A-pose, a walk cycle driven by distance travelled,
    /// a flinch when shot, a fall and a slow get-up. He follows the player everywhere in the annex (lobby, hall, the
    /// corridors, the duck room and the quiz room; PROB17) on a trail of footprints, so he takes the doors the player
    /// took, keeps a polite distance and never pushes the player. Ponds are kept-out circles he walks around (PROB14).
    /// If the impossible room is swapped while he stands in it (the player cannot see him then), he steps back onto
    /// the player's trail out of sight, so he is never found inside "the other" room. The rifle makes him flash red;
    /// the last hit before he falls draws <see cref="lastHitClips"/> (Hurt01), the fall <see cref="downClips"/>
    /// (Hitdown); after <see cref="maxHealth"/> hits he stays down for <see cref="downSeconds"/>, then gets up and
    /// follows again. Telemetry: guard_hit, guard_down, guard_up, guard_catch_up, guard_room_swap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdGuard : MonoBehaviour, IAbsurdShootable, IAbsurdResettable, IAbsurdFreezable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public AbsurdAnnex annex;
        public string id = "guard";
        [Tooltip("The scaled skinned model under this root: faces +Z, feet at the model origin.")]
        public Transform model;
        public SkinnedMeshRenderer skin;
        public CapsuleCollider body;
        public AudioSource voice;
        public AudioClip[] grunts;
        [Tooltip("Voice when one hit is left before he goes down.")]
        public AudioClip[] lastHitClips;
        [Tooltip("Voice when he hits the floor.")]
        public AudioClip[] downClips;
        [Range(1, 20)] public int maxHealth = 5;
        [Range(.3f, 3f)] public float walkSpeed = 1.25f;
        [Range(.5f, 5f)] public float runSpeed = 2.4f;
        [Range(.8f, 4f)] public float stopDistance = 1.8f;
        [Range(2f, 20f)] public float wakeDistance = 9f;
        [Range(2f, 60f)] public float downSeconds = 12f;
        [Range(.5f, 3f)] public float strideLength = 1.35f;

        private enum State { Post, Follow, Falling, Down, Rising }

        private sealed class Bone
        {
            public Transform t;
            public Quaternion bindLocal;
            public Vector3 bindModelPosition;
        }

        private const float Radius = .3f;
        private const float StepHeight = .25f;
        private const float FallSeconds = .75f;
        private const float RiseSeconds = 1.4f;
        private readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        private readonly List<Vector3> crumbs = new List<Vector3>();
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private MaterialPropertyBlock block;
        private Vector3 authoredPosition;
        private Quaternion authoredRotation, modelRestRotation;
        private Quaternion armDownLeft, armDownRight, armUpLeft, armUpRight;
        private State state;
        private int health;
        private float speed, cycle, hitTime = -10f, flinch, fall, timer, stuck, lastProgress, unitsPerMetre = 1f;
        private float lastVoice = -10f, wakeTimer;
        private bool cached, frozen, ignoringPlayer, lastRoomB;

        public int Health => health;
        public bool IsDown => state == State.Falling || state == State.Down;
        public bool Following => state == State.Follow;

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            block = new MaterialPropertyBlock();
            authoredPosition = transform.localPosition;
            authoredRotation = transform.localRotation;
            if (model == null) return;
            modelRestRotation = model.localRotation;
            unitsPerMetre = 1f / Mathf.Max(1e-4f, model.lossyScale.y);
            foreach (string name in new[]
                     {
                         "Hip", "back_mid", "head", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm",
                         "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot"
                     })
            {
                Transform node = Find(model, name);
                if (node == null) continue;
                bones[name] = new Bone
                {
                    t = node, bindLocal = node.localRotation, bindModelPosition = model.InverseTransformPoint(node.position)
                };
            }
            armDownLeft = Reach("LeftArm", "LeftForeArm", new Vector3(-.2f, -1f, .05f));
            armDownRight = Reach("RightArm", "RightForeArm", new Vector3(.2f, -1f, .05f));
            armUpLeft = Reach("LeftArm", "LeftForeArm", new Vector3(-1f, .35f, -.1f));
            armUpRight = Reach("RightArm", "RightForeArm", new Vector3(1f, .35f, -.1f));
            health = maxHealth;
        }

        private Quaternion Reach(string from, string to, Vector3 target)
        {
            if (!bones.TryGetValue(from, out Bone a) || !bones.TryGetValue(to, out Bone b)) return Quaternion.identity;
            Vector3 direction = b.bindModelPosition - a.bindModelPosition;
            return direction.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.FromToRotation(direction, target.normalized);
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = Find(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        public void ResetState()
        {
            Cache();
            state = State.Post;
            health = maxHealth;
            speed = 0f;
            flinch = 0f;
            fall = 0f;
            timer = 0f;
            stuck = 0f;
            wakeTimer = 0f;
            crumbs.Clear();
            lastRoomB = false;
            transform.localPosition = authoredPosition;
            transform.localRotation = authoredRotation;
            if (body != null) body.enabled = true;
            if (model != null) model.localRotation = modelRestRotation;
            Tint(0f);
            Pose(0f);
        }

        public void SetFrozen(bool value)
        {
            frozen = value;
        }

        public void Shot(Vector3 point, Vector3 direction, AbsurdPointer pointer)
        {
            Cache();
            if (state == State.Falling || state == State.Down) return;
            health--;
            hitTime = Time.time;
            flinch = 1f;
            Tint(1f);
            if (annex != null)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Hit, point, .7f, Random.Range(.9f, 1.1f));
                annex.Log(new AbsurdEvent("guard_hit", id) { response = Mathf.Max(0, health).ToString() });
            }
            // Hurt01 on the hit that leaves one point; the fall itself gets Hitdown when he lands.
            if (health == 1) Say(lastHitClips, 1f, true);
            else if (health > 1) Say(grunts, .9f);
            if (state == State.Post) state = State.Follow;
            if (health > 0) return;
            state = State.Falling;
            timer = 0f;
            // Lying down he no longer stops bullets or casts aimed past him.
            if (body != null) body.enabled = false;
            if (annex != null) annex.Log(new AbsurdEvent("guard_down", id));
        }

        private void Update()
        {
            Cache();
            DepthLabApp app = annex != null ? annex.App : DepthLabApp.Instance;
            if (frozen || model == null || app == null || app.IsPaused || annex != null && !annex.Active) return;
            IgnorePlayer(app);
            float dt = Time.deltaTime;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 3.5f);
            Tint(Mathf.Clamp01(1f - (Time.time - hitTime) / .45f));
            Vector3 feet = app.Head.position;
            feet.y = app.playerRoot.position.y;
            RecordCrumb(feet);
            CheckRoomSwap(app, feet);
            KeepOutOfPonds();

            switch (state)
            {
                case State.Post:
                    speed = 0f;
                    wakeTimer += dt;
                    Face(feet, dt, 90f);
                    if (wakeTimer > 2.5f && Flat(feet - transform.position).magnitude < wakeDistance) state = State.Follow;
                    break;
                case State.Follow:
                    Follow(app, feet, dt);
                    break;
                case State.Falling:
                    speed = 0f;
                    timer += dt;
                    fall = Mathf.Clamp01(timer / FallSeconds);
                    fall *= fall;
                    if (timer >= FallSeconds)
                    {
                        state = State.Down;
                        timer = 0f;
                        fall = 1f;
                        if (annex != null && annex.Sfx != null) annex.Sfx.Play(SfxKind.Thud, transform.position, .7f, .7f);
                        Say(downClips, 1f, true);
                    }
                    break;
                case State.Down:
                    timer += dt;
                    if (timer >= downSeconds)
                    {
                        state = State.Rising;
                        timer = 0f;
                    }
                    break;
                case State.Rising:
                    timer += dt;
                    fall = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer / RiseSeconds));
                    if (timer >= RiseSeconds)
                    {
                        fall = 0f;
                        health = maxHealth;
                        state = State.Follow;
                        if (body != null) body.enabled = true;
                        crumbs.Clear();
                        if (annex != null) annex.Log(new AbsurdEvent("guard_up", id));
                    }
                    break;
            }
            model.localRotation = modelRestRotation * Quaternion.AngleAxis(-86f * fall, Vector3.right);
        }

        private void LateUpdate()
        {
            if (frozen || model == null || bones.Count == 0) return;
            Pose(Time.deltaTime);
        }

        // ---------------------------------------------------------------- following

        private void RecordCrumb(Vector3 feet)
        {
            if (crumbs.Count > 0 && (crumbs[crumbs.Count - 1] - feet).sqrMagnitude < .25f) return;
            crumbs.Add(feet);
            if (crumbs.Count > 96) crumbs.RemoveAt(0);
        }

        private bool Allowed(Vector3 world)
        {
            if (annex == null) return true;
            // PROB17: every walkable zone, corridors and rooms included.
            return AbsurdLayout.ZoneAt(annex.transform.InverseTransformPoint(world)) != AbsurdZone.Outside;
        }

        /// <summary>
        /// The impossible room was swapped while he stood in it: step back onto the player's trail, out of sight, so
        /// the other room never contains him (the swap only happens while neither door is in view).
        /// </summary>
        private void CheckRoomSwap(DepthLabApp app, Vector3 feet)
        {
            ImpossibleRoom room = annex != null ? annex.room : null;
            if (room == null) return;
            bool roomB = room.IsRoomB;
            if (roomB == lastRoomB) return;
            lastRoomB = roomB;
            if (AbsurdLayout.ZoneAt(annex.transform.InverseTransformPoint(transform.position)) != AbsurdZone.Room) return;
            for (int i = crumbs.Count - 1; i >= 0; i--)
            {
                Vector3 spot = crumbs[i];
                if (AbsurdLayout.ZoneAt(annex.transform.InverseTransformPoint(spot)) == AbsurdZone.Room) continue;
                if (Flat(feet - spot).magnitude < 2f) continue;
                transform.position = spot;
                crumbs.RemoveRange(0, i);
                break;
            }
            if (AbsurdLayout.ZoneAt(annex.transform.InverseTransformPoint(transform.position)) == AbsurdZone.Room)
            {
                // No usable crumb: the middle of the west corridor, where the swap happens.
                Vector3 local = new Vector3((AbsurdLayout.P2.xMin + AbsurdLayout.P2.xMax) * .5f, 0f, AbsurdLayout.P2.center.y);
                transform.position = annex.transform.TransformPoint(local);
                crumbs.Clear();
            }
            stuck = 0f;
            Physics.SyncTransforms();
            annex.Log(new AbsurdEvent("guard_room_swap", id));
        }

        /// <summary>Pushes him out if he ever stands in a pond (spawned or caught up there).</summary>
        private void KeepOutOfPonds()
        {
            Vector3 position = transform.position;
            if (AbsurdPondWater.KeepOut(ref position, Radius)) transform.position = position;
        }

        private void Follow(DepthLabApp app, Vector3 feet, float dt)
        {
            Vector3 target = feet;
            bool direct = Allowed(feet) && Clear(transform.position, feet);
            if (direct) TrimCrumbsBehind();
            else if (!Allowed(feet))
            {
                // The player is in the impossible-room corridors: wait in the hall until they come back.
                target = transform.position;
            }
            else
            {
                // Walk the player's trail (through the doors they used), skipping any stretch outside lobby/hall.
                while (crumbs.Count > 0 &&
                       (!Allowed(crumbs[0]) || Flat(crumbs[0] - transform.position).sqrMagnitude < .3f * .3f))
                    crumbs.RemoveAt(0);
                target = crumbs.Count > 0 ? crumbs[0] : feet;
            }

            // PROB14: a pond in the way is walked round, never through.
            if (AbsurdPondWater.Detour(transform.position, target, Radius, out Vector3 around)) target = around;
            float toPlayer = Flat(feet - transform.position).magnitude;
            bool close = direct && toPlayer <= stopDistance;
            float wanted = close || Flat(target - transform.position).sqrMagnitude < .01f ? 0f
                : toPlayer > 6f ? runSpeed : walkSpeed;
            speed = Mathf.MoveTowards(speed, wanted, dt * 4f);
            if (speed > .01f)
            {
                Vector3 before = transform.position;
                Vector3 heading = Flat(target - transform.position);
                if (heading.sqrMagnitude > 1e-4f)
                {
                    Face(target, dt, 220f);
                    Move(heading.normalized * (speed * dt));
                }
                float moved = Flat(transform.position - before).magnitude;
                cycle += moved / strideLength * Mathf.PI * 2f;
                lastProgress = moved / Mathf.Max(dt, 1e-4f);
                stuck = lastProgress < speed * .25f ? stuck + dt : 0f;
            }
            else
            {
                stuck = 0f;
                Face(feet, dt, 120f);
            }
            Ground();

            bool seen = Seen(app);
            if (!seen && (toPlayer > 16f || stuck > 3f) && Allowed(feet)) CatchUp(app, feet);
        }

        private void TrimCrumbsBehind()
        {
            // With a clear line to the player the old trail is history; keep only the newest few points.
            while (crumbs.Count > 4) crumbs.RemoveAt(0);
        }

        private bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 a = from + Vector3.up * 1.2f, b = to + Vector3.up * 1.2f;
            Vector3 delta = b - a;
            float length = delta.magnitude;
            if (length < .05f) return true;
            if (AbsurdPondWater.Crosses(from, to, Radius)) return false;
            int count = gameObject.scene.GetPhysicsScene().SphereCast(a, .2f, delta / length, hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Blocks(hits[i].collider)) return false;
            return true;
        }

        private void Move(Vector3 step)
        {
            float length = step.magnitude;
            if (length < 1e-5f) return;
            Vector3 direction = step / length;
            Vector3 bottom = transform.position + Vector3.up * (StepHeight + Radius);
            Vector3 top = transform.position + Vector3.up * 1.55f;
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            int count = physics.CapsuleCast(bottom, top, Radius * .95f, direction, hits, length + .05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float allowed = length;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                if (!Blocks(hits[i].collider) || hits[i].distance <= 0f) continue;
                float distance = Mathf.Max(0f, hits[i].distance - .05f);
                if (distance < allowed)
                {
                    allowed = distance;
                    normal = Flat(hits[i].normal).normalized;
                }
            }
            Vector3 target = transform.position + direction * allowed;
            if (AbsurdPondWater.KeepOut(ref target, Radius))
            {
                // Walking into a pond's keep-out circle: slide round its edge instead (PROB14).
                transform.position = target;
                return;
            }
            transform.position = target;
            if (allowed >= length || normal == Vector3.zero) return;
            // Slide along the wall with what is left of the step.
            Vector3 slide = Vector3.ProjectOnPlane(direction * (length - allowed), normal);
            if (slide.sqrMagnitude < 1e-8f) return;
            count = physics.CapsuleCast(bottom + direction * allowed, top + direction * allowed, Radius * .95f,
                slide.normalized, hits, slide.magnitude + .05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Blocks(hits[i].collider) && hits[i].distance > 0f) return;
            transform.position += slide;
        }

        private void Ground()
        {
            Vector3 origin = transform.position + Vector3.up * 1f;
            int count = gameObject.scene.GetPhysicsScene().Raycast(origin, Vector3.down, hits, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                if (!Blocks(hits[i].collider) || hits[i].normal.y < .6f) continue;
                float y = hits[i].point.y;
                if (y > transform.position.y + StepHeight + .05f) continue;
                if (y > best) best = y;
            }
            if (float.IsNegativeInfinity(best)) return;
            Vector3 position = transform.position;
            position.y = Mathf.MoveTowards(position.y, best, Time.deltaTime * 3f);
            transform.position = position;
        }

        /// <summary>Static scenery and kinematic structures block him; the player, props, himself and triggers do not.</summary>
        private bool Blocks(Collider collider)
        {
            if (collider == null || collider.isTrigger || collider.transform.IsChildOf(transform)) return false;
            if (AbsurdPhysics.IsPlayer(collider)) return false;
            Rigidbody attached = collider.attachedRigidbody;
            if (attached != null && !attached.isKinematic) return false;
            return collider.GetComponentInParent<AbsurdBody>() == null && collider.GetComponentInParent<AbsurdGuard>() == null;
        }

        private bool Seen(DepthLabApp app)
        {
            Transform head = app.Head;
            Vector3 chest = transform.position + Vector3.up * 1.3f;
            Vector3 toGuard = chest - head.position;
            if (Vector3.Angle(head.forward, toGuard) > 65f) return false;
            return Clear(head.position - Vector3.up * 1.2f, transform.position);
        }

        private void CatchUp(DepthLabApp app, Vector3 feet)
        {
            // Out of sight and left behind: reappear on the player's trail, a few metres back, also out of sight.
            for (int i = crumbs.Count - 1; i >= 0; i--)
            {
                Vector3 spot = crumbs[i];
                float back = Flat(feet - spot).magnitude;
                if (back < 2.5f) continue;
                if (back > 6f) break;
                if (!Allowed(spot)) continue;
                Vector3 toSpot = spot + Vector3.up * 1.3f - app.Head.position;
                if (Vector3.Angle(app.Head.forward, toSpot) < 70f) continue;
                transform.position = spot;
                crumbs.RemoveRange(0, i);
                stuck = 0f;
                Physics.SyncTransforms();
                if (annex != null) annex.Log(new AbsurdEvent("guard_catch_up", id));
                return;
            }
        }

        private void Face(Vector3 point, float dt, float degreesPerSecond)
        {
            Vector3 flat = Flat(point - transform.position);
            if (flat.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat),
                degreesPerSecond * dt);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private void IgnorePlayer(DepthLabApp app)
        {
            if (ignoringPlayer || body == null || app.input == null || app.input.motor == null) return;
            Physics.IgnoreCollision(body, app.input.motor, true);
            ignoringPlayer = true;
        }

        private void Say(AudioClip[] clips, float volume, bool always = false)
        {
            if (voice == null || clips == null || clips.Length == 0 || !always && Time.time - lastVoice < .35f) return;
            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            lastVoice = Time.time;
            voice.pitch = Random.Range(.92f, 1.08f);
            voice.PlayOneShot(clip, volume);
        }

        private void Tint(float amount)
        {
            if (skin == null) return;
            if (amount <= 0f)
            {
                if (skin.HasPropertyBlock()) skin.SetPropertyBlock(null);
                return;
            }
            skin.GetPropertyBlock(block);
            block.SetColor(BaseColorId, Color.Lerp(Color.white, new Color(1f, .12f, .08f), amount));
            skin.SetPropertyBlock(block);
        }

        // ---------------------------------------------------------------- pose (bones driven in model space)

        private void Pose(float dt)
        {
            if (bones.Count == 0) return;
            float amount = Mathf.Clamp(speed / Mathf.Max(.1f, walkSpeed), 0f, 1.35f);
            float s = Mathf.Sin(cycle), c = Mathf.Cos(cycle);
            float breathe = Mathf.Sin(Time.time * 1.7f);
            float down = fall;

            Set("Hip", Quaternion.AngleAxis(3f * amount * s, Vector3.up));
            if (bones.TryGetValue("Hip", out Bone hip))
            {
                float bob = (Mathf.Abs(s) - .5f) * .03f * amount;
                hip.t.position = model.TransformPoint(hip.bindModelPosition + Vector3.up * (bob * unitsPerMetre));
            }
            float lean = Mathf.Lerp(2f, 9f, Mathf.InverseLerp(1f, 1.35f, amount)) * Mathf.Min(1f, amount) + breathe * 1.2f -
                20f * flinch;
            Set("back_mid", Quaternion.AngleAxis(lean, Vector3.right) * Quaternion.AngleAxis(-4f * amount * s, Vector3.up));
            Set("head", HeadTurn() * Quaternion.AngleAxis(-8f * flinch, Vector3.right));

            float armSwing = 20f * Mathf.Min(1f, amount) * s;
            Quaternion leftArm = Quaternion.Slerp(armDownLeft, armUpLeft, down);
            Quaternion rightArm = Quaternion.Slerp(armDownRight, armUpRight, down);
            Set("LeftArm", Swing(-armSwing * (1f - down)) * leftArm);
            Set("RightArm", Swing(armSwing * (1f - down)) * rightArm);
            float elbow = 14f + 16f * Mathf.Min(1f, amount) + 25f * flinch;
            Set("LeftForeArm", Swing(elbow * (1f - down)));
            Set("RightForeArm", Swing(elbow * (1f - down)));

            float thigh = 26f * Mathf.Min(1.2f, amount);
            Set("LeftUpLeg", Swing(thigh * s));
            Set("RightUpLeg", Swing(-thigh * s));
            Set("LeftLeg", Flex(6f + 48f * Mathf.Min(1.2f, amount) * Mathf.Max(0f, c)));
            Set("RightLeg", Flex(6f + 48f * Mathf.Min(1.2f, amount) * Mathf.Max(0f, -c)));
        }

        /// <summary>Forward swing (a limb pointing down moves toward +Z) about the model's lateral axis.</summary>
        private static Quaternion Swing(float degrees)
        {
            return Quaternion.AngleAxis(-degrees, Vector3.right);
        }

        /// <summary>Knee bend: the shank folds back.</summary>
        private static Quaternion Flex(float degrees)
        {
            return Quaternion.AngleAxis(degrees, Vector3.right);
        }

        private Quaternion HeadTurn()
        {
            DepthLabApp app = annex != null ? annex.App : DepthLabApp.Instance;
            if (app == null || app.headCamera == null || state == State.Down || state == State.Falling)
                return Quaternion.identity;
            Vector3 local = model.InverseTransformDirection(app.Head.position - model.position);
            local.y = 0f;
            if (local.sqrMagnitude < 1e-4f) return Quaternion.identity;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(Vector3.forward, local, Vector3.up), -55f, 55f);
            return Quaternion.AngleAxis(yaw, Vector3.up);
        }

        /// <summary>Sets a bone so that, on top of what its parent carries, it turns by <paramref name="delta"/> in model space.</summary>
        private void Set(string name, Quaternion delta)
        {
            if (!bones.TryGetValue(name, out Bone bone) || bone.t.parent == null) return;
            Quaternion parent = Quaternion.Inverse(model.rotation) * bone.t.parent.rotation;
            bone.t.localRotation = Quaternion.Inverse(parent) * delta * parent * bone.bindLocal;
        }
    }
}
