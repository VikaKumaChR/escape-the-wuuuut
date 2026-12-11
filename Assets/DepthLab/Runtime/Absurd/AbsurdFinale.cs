using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The last stage in the swapped-in room: a tank is jammed through the south wall where the duck room's door was.
    /// Fishing the fuse tank into the hand (or shooting it), or shooting the jammed tank itself a few times, blows the
    /// jammed tank and the wall plug away; the breach opens onto the corridor where the loop began, which shows that
    /// both rooms were one place all along.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdFinale : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdAnnex annex;
        public AbsurdExplosive fuseTank;
        [Tooltip("Wall piece that fills the old doorway until the blast.")]
        public GameObject breachPlug;
        [Tooltip("The tank stuck in the wall; it sinks away after the blast.")]
        public Transform jammedTank;
        public AbsurdDoorLamp lamp;
        public ParticleSystem dust;
        [Tooltip("Hits on the jammed tank that blow it out (during the finale).")]
        [Range(1, 10)] public int jamHits = 3;

        private int hits;

        private Vector3 jamPosition;
        private Quaternion jamRotation;
        private float sinkTime;
        private bool cached;

        public bool Blasted { get; private set; }

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached || jammedTank == null) return;
            cached = true;
            jamPosition = jammedTank.localPosition;
            jamRotation = jammedTank.localRotation;
        }

        /// <summary>Called by the annex when the fuse tank goes off.</summary>
        public void OnBlast()
        {
            if (Blasted) return;
            Cache();
            Blasted = true;
            sinkTime = 0f;
            if (breachPlug != null) breachPlug.SetActive(false);
            if (lamp != null) lamp.SetLit(true);
            if (dust != null) dust.Play(true);
            if (annex != null) annex.OnFinaleBlast();
        }

        /// <summary>A bullet hit the jammed tank (AbsurdFinaleJam).</summary>
        public void JamShot(Vector3 point, AbsurdPointer pointer)
        {
            if (Blasted || annex == null) return;
            if (annex.Stage != AbsurdStage.Finale)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Clank, point, .6f);
                return;
            }
            hits++;
            annex.Log(new AbsurdEvent("jam_hit", "jammed_tank") { inputMode = pointer != null ? pointer.InputMode : null,
                response = hits + "/" + jamHits });
            if (hits < jamHits)
            {
                if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Clank, point, .8f);
                return;
            }
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Explosion, point, 1f);
            OnBlast();
        }

        public void ResetState()
        {
            Cache();
            hits = 0;
            Blasted = false;
            sinkTime = 0f;
            if (breachPlug != null) breachPlug.SetActive(true);
            if (jammedTank != null)
            {
                jammedTank.gameObject.SetActive(true);
                jammedTank.localPosition = jamPosition;
                jammedTank.localRotation = jamRotation;
            }
            if (dust != null) dust.Clear(true);
        }

        private void Update()
        {
            if (!Blasted || jammedTank == null || !jammedTank.gameObject.activeSelf) return;
            if (annex != null && annex.App != null && annex.App.IsPaused) return;
            // The wall tank tips back and drops out of sight over about a second (away from the player, no camera motion).
            sinkTime += Time.deltaTime;
            float t = Mathf.Clamp01(sinkTime / 1.2f);
            jammedTank.localPosition = jamPosition + new Vector3(0f, -3.2f * t * t, -1.5f * t);
            jammedTank.localRotation = Quaternion.Euler(-25f * t, 0f, 0f) * jamRotation;
            if (t >= 1f) jammedTank.gameObject.SetActive(false);
        }
    }
}
