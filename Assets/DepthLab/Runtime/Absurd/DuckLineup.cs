using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Size-constancy task: five ducks subtend the same visual angle from the doorway, so only distance cues
    /// (floor texture gradient, perspective, stereo, parallax) reveal that the farthest one is the largest.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DuckLineup : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdAnnex annex;
        public DuckTarget[] ducks;

        private float armedAt;

        public bool Armed { get; private set; }
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }

        internal bool CanAnswer => Armed && !Solved && annex != null && annex.Active && !annex.App.IsPaused;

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
                annex.Sfx.Play(SfxKind.Quack, duck.transform.position, .9f,
                    Mathf.Clamp(1.3f / Mathf.Sqrt(Mathf.Max(.25f, duck.sizeRatio)), .6f, 1.6f));
            duck.React(correct);
            if (correct) Solved = true;
            annex.OnDuck(correct);
        }
    }
}
