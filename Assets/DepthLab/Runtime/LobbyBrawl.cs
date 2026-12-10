using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// The lobby side show: the tutorial robot and the militia soldier trade blows forever. The given files have no
    /// animation for them, so the fight is a transform choreography (dash, hit, knock-back, recover, swap roles) with
    /// 3D impact sounds from the given files; the soldier's arms and legs follow it through
    /// <see cref="DepthLabBrawlerPose"/> (<see cref="HumanPunch"/>, <see cref="HumanReel"/>). It runs only while the
    /// lobby is shown, stays inside its own 2 m strip and never moves the player.
    /// Round 3: the soldier has <see cref="humanHealth"/> points. The robot's hit that leaves him one point draws
    /// <see cref="hurtClips"/> (Hurt01); the next one knocks him flat (<see cref="downClips"/>, Hitdown, when he lands),
    /// he lies there a moment, gets up, and the round starts again.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyBrawl : MonoBehaviour
    {
        public Transform robot;
        public Transform human;
        public AudioSource voice;
        public AudioClip[] punches = new AudioClip[0];
        public AudioClip[] grunts = new AudioClip[0];
        public AudioClip[] clanks = new AudioClip[0];
        public AudioClip[] hurtClips = new AudioClip[0];
        public AudioClip[] downClips = new AudioClip[0];
        [Range(2, 6)] public int humanHealth = 3;
        [Range(3f, 10f)] public float cycleSeconds = 5.2f;
        [Range(0f, 1f)] public float dashMetres = .5f;

        private Vector3 robotRest, humanRest, axis;
        private Quaternion robotRotation, humanRotation;
        private float lastPhase = -1f, clock, downStart = -1f;
        private int health;
        private bool cached, landed;

        private const float FallSeconds = .6f, LieSeconds = 2.6f, RiseSeconds = 1.1f;

        /// <summary>0–1: how far the soldier's jab is thrown (his lunge, then the arm coming back).</summary>
        public float HumanPunch { get; private set; }
        /// <summary>0–1: how hard the soldier is reeling from the robot's hit.</summary>
        public float HumanReel { get; private set; }
        /// <summary>0–1: knocked down (1 = flat on his back).</summary>
        public float HumanDown { get; private set; }
        public int Health => health;
        public bool KnockedDown => downStart >= 0f;

        private void OnEnable()
        {
            Cache();
            lastPhase = -1f;
            health = humanHealth;
            downStart = -1f;
            HumanDown = 0f;
        }

        private void Cache()
        {
            if (cached || robot == null || human == null) return;
            cached = true;
            robotRest = robot.localPosition;
            humanRest = human.localPosition;
            robotRotation = robot.localRotation;
            humanRotation = human.localRotation;
            axis = humanRest - robotRest;
            axis.y = 0f;
            axis = axis.sqrMagnitude > 1e-4f ? axis.normalized : Vector3.forward;
        }

        private void Update()
        {
            if (!cached) return;
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            if (downStart >= 0f)
            {
                KnockedDownUpdate();
                return;
            }
            clock += Time.deltaTime;
            float t = Mathf.Repeat(clock, cycleSeconds);
            float idle = Mathf.Sin(Time.time * 3.1f) * .02f;
            float robotShift = 0f, humanShift = 0f, robotTilt = 0f, humanTilt = 0f, robotSpin = 0f, humanLunge = 0f;

            // 0.0–0.9 squaring up · 0.9–1.25 robot dash · hit · 1.25–2.2 soldier reels back and recovers
            // 2.6–2.95 soldier lunge · hit · 2.95–3.9 robot spins back and recovers · rest
            if (t >= .9f && t < 1.25f) robotShift = Ease((t - .9f) / .35f) * dashMetres;
            else if (t >= 1.25f && t < 2.2f)
            {
                float k = (t - 1.25f) / .95f;
                robotShift = (1f - Ease(k)) * dashMetres;
                humanShift = Mathf.Sin(k * Mathf.PI) * .45f;
                humanTilt = Mathf.Sin(k * Mathf.PI) * 20f;
            }
            else if (t >= 2.6f && t < 2.95f)
            {
                humanLunge = Ease((t - 2.6f) / .35f);
                humanShift = -humanLunge * dashMetres;
            }
            else if (t >= 2.95f && t < 3.9f)
            {
                float k = (t - 2.95f) / .95f;
                humanShift = -(1f - Ease(k)) * dashMetres;
                robotShift = -Mathf.Sin(k * Mathf.PI) * .4f;
                robotSpin = Mathf.Sin(k * Mathf.PI) * 28f;
                robotTilt = Mathf.Sin(k * Mathf.PI) * 12f;
            }

            HumanPunch = t >= 2.6f && t < 2.95f ? humanLunge
                : t >= 2.95f && t < 3.35f ? 1f - Ease((t - 2.95f) / .4f) : 0f;
            HumanReel = Mathf.Clamp01(humanTilt / 20f);
            robot.localPosition = robotRest + axis * robotShift + Vector3.up * idle;
            robot.localRotation = Quaternion.AngleAxis(robotSpin, Vector3.up) * robotRotation *
                Quaternion.Euler(-robotTilt, 0f, 0f);
            human.localPosition = humanRest + axis * humanShift + Vector3.up * (-idle);
            human.localRotation = humanRotation * Quaternion.Euler(-humanTilt + humanLunge * 12f, 0f, 0f);

            if (Crossed(lastPhase, t, 1.25f)) RobotHits();
            if (Crossed(lastPhase, t, 2.95f)) Play(clanks, null, robot.position);
            lastPhase = t;
        }

        private void RobotHits()
        {
            health--;
            if (health <= 0)
            {
                // Knocked flat: the regular cycle waits until he is back up.
                Play(punches, null, human.position);
                downStart = Time.time;
                landed = false;
                HumanReel = 0f;
                HumanPunch = 0f;
                return;
            }
            Play(punches, health == 1 ? hurtClips : grunts, human.position);
        }

        private void KnockedDownUpdate()
        {
            float k = Time.time - downStart;
            float down;
            if (k < FallSeconds) down = Mathf.Pow(k / FallSeconds, 2f);
            else if (k < FallSeconds + LieSeconds) down = 1f;
            else down = 1f - Ease((k - FallSeconds - LieSeconds) / RiseSeconds);
            if (!landed && k >= FallSeconds)
            {
                landed = true;
                Play(downClips, null, human.position);
            }
            HumanDown = down;
            float idle = Mathf.Sin(Time.time * 3.1f) * .02f;
            // The robot backs off and does a little victory turn while he is down.
            float victory = Mathf.Sin(Mathf.Clamp01(k / (FallSeconds + LieSeconds)) * Mathf.PI);
            robot.localPosition = robotRest - axis * (.25f * victory) + Vector3.up * idle;
            robot.localRotation = Quaternion.AngleAxis(360f * Ease(k / (FallSeconds + LieSeconds)), Vector3.up) * robotRotation;
            human.localPosition = humanRest + axis * (.35f * down);
            human.localRotation = humanRotation * Quaternion.Euler(-82f * down, 0f, 0f);
            if (k < FallSeconds + LieSeconds + RiseSeconds) return;
            downStart = -1f;
            HumanDown = 0f;
            health = humanHealth;
            clock = 0f;
            lastPhase = -1f;
        }

        private static bool Crossed(float before, float now, float mark)
        {
            return before >= 0f && before < mark && now >= mark;
        }

        private void Play(AudioClip[] main, AudioClip[] extra, Vector3 at)
        {
            if (voice == null) return;
            DepthLabApp app = DepthLabApp.Instance;
            float sfx = app != null && app.settings != null ? app.settings.sfx : .7f;
            voice.transform.position = at + Vector3.up * 1.2f;
            AudioClip clip = Pick(main);
            if (clip != null) voice.PlayOneShot(clip, .8f * sfx);
            AudioClip second = Pick(extra);
            if (second != null) voice.PlayOneShot(second, .6f * sfx);
        }

        private static AudioClip Pick(AudioClip[] clips)
        {
            return clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
        }

        private static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
