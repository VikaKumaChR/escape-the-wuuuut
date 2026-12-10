using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The last stage in the swapped-in room: a tank is jammed through the south wall where the duck room's door was.
    /// Fishing (or shooting) the fuse tank in the floor pool blows the jammed tank and the wall plug away; the breach
    /// opens onto the corridor where the loop began, which shows that both rooms were one place all along.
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

        public void ResetState()
        {
            Cache();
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
