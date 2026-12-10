using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Size-constancy task: five ducks subtend the same visual angle from the doorway, so only distance cues
    /// (floor texture gradient, perspective, stereo, parallax) reveal that the farthest one is the largest.
    /// Round 3: after the right answer the ducks waddle into a row just behind the rail, smallest to largest, so the
    /// point of the task is seen (from the door they looked equal; side by side the last is almost three times the
    /// first). From then on they are toys: click one and it quacks and hops, for as long as room A is there.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DuckLineup : MonoBehaviour, IAbsurdResettable
    {
        public const float RevealSeconds = 2.4f;

        public AbsurdAnnex annex;
        public DuckTarget[] ducks;
        [Tooltip("Annex-local centre of the reveal row (behind the viewing rail, facing the door).")]
        public Vector3 revealCentre = new Vector3(-11f, 0f, 20.1f);
        [Range(0f, 1f)] public float revealGap = .28f;

        private float armedAt, revealStart = -1f;

        public bool Armed { get; private set; }
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }
        /// <summary>True once the ducks stand side by side (and can be played with).</summary>
        public bool Revealed => Solved && revealStart >= 0f && Time.time - revealStart >= RevealSeconds;

        internal bool CanAnswer => Armed && !Solved && annex != null && annex.Active && !annex.App.IsPaused;
        internal bool CanPlay => Solved && annex != null && annex.Active && !annex.App.IsPaused;

        public void Arm()
        {
            if (Armed || Solved) return;
            Armed = true;
            armedAt = Time.time;
        }

        public void ResetState()
        {
            Armed = Solved = false;
            Attempts = 0;
            revealStart = -1f;
            if (ducks == null) return;
            foreach (DuckTarget duck in ducks)
                if (duck != null) duck.ResetState();
        }

        internal void Answer(DuckTarget duck, AbsurdPointer pointer)
        {
            if (!CanAnswer) return;
            Attempts++;
            bool correct = duck.correct;
            annex.Log(new AbsurdEvent("duck", duck.id)
            {
                response = correct ? "correct" : "wrong",
                distance = duck.distanceFromEye,
                scaleRatio = duck.sizeRatio,
                visualAngle = duck.visualAngle,
                rtMs = (Time.time - armedAt) * 1000f,
                inputMode = pointer.InputMode
            });
            pointer.Haptic(correct ? .5f : .25f, correct ? .12f : .05f);
            if (annex.Sfx != null)
            {
                annex.Sfx.Play(SfxKind.Quack, duck.transform.position, .9f, Pitch(duck));
                if (!correct) annex.Sfx.Play(SfxKind.Fail, duck.transform.position + Vector3.up * .5f, .7f);
            }
            duck.React(correct);
            if (correct)
            {
                Solved = true;
                Reveal();
            }
            annex.OnDuck(correct);
        }

        /// <summary>Post-task play: a quack and a hop.</summary>
        internal void Play(DuckTarget duck, AbsurdPointer pointer)
        {
            if (!CanPlay) return;
            pointer.Haptic(.3f, .05f);
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Quack, duck.transform.position, .9f, Pitch(duck));
            duck.Hop();
            annex.Log(new AbsurdEvent("duck_play", duck.id) { inputMode = pointer.InputMode });
        }

        internal static float Pitch(DuckTarget duck)
        {
            return Mathf.Clamp(1.3f / Mathf.Sqrt(Mathf.Max(.25f, duck.sizeRatio)), .6f, 1.6f);
        }

        private void Reveal()
        {
            if (ducks == null || ducks.Length == 0) return;
            revealStart = Time.time;
            // Smallest to largest, left to right for the viewer in door A (who faces +Z, so +X is on the right).
            var order = (DuckTarget[])ducks.Clone();
            System.Array.Sort(order, (a, b) => a.sizeRatio.CompareTo(b.sizeRatio));
            float total = 0f;
            foreach (DuckTarget duck in order) total += duck.Width;
            total += revealGap * (order.Length - 1);
            float x = revealCentre.x - total * .5f;
            Transform frame = annex != null ? annex.transform : transform.parent;
            for (int i = 0; i < order.Length; i++)
            {
                DuckTarget duck = order[i];
                x += duck.Width * .5f;
                Vector3 slot = new Vector3(x, revealCentre.y, revealCentre.z);
                Vector3 world = frame != null ? frame.TransformPoint(slot) : slot;
                Quaternion facing = Quaternion.LookRotation(frame != null ? -frame.forward : Vector3.back);
                duck.WalkTo(world, facing, RevealSeconds, i * .12f);
                x += duck.Width * .5f + revealGap;
            }
        }
    }
}
