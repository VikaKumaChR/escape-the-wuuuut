using System.Collections.Generic;
using DistortedSpace.Localization;
using TMPro;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>Latches once at least 60 kg of free props rests on it for half a second (prop mass follows m0·r³).</summary>
    [DisallowMultipleComponent]
    public sealed class PressurePlate : MonoBehaviour, IAbsurdResettable
    {
        public const string ReadoutKey = "需要 {0} kg / 当前 {1} kg";
        public const string LatchedKey = "压力板已激活";

        public AbsurdAnnex annex;
        public Transform top;
        public TMP_Text readout;
        public Vector3 detectCenter = new Vector3(0f, .6f, 0f);
        public Vector3 detectHalfExtents = new Vector3(.8f, .55f, .8f);
        public float requiredMass = 60f;
        public float holdSeconds = .5f;
        public float checkInterval = .1f;
        public float cueInterval = 20f;
        public float sinkDepth = .04f;

        private readonly Collider[] overlaps = new Collider[16];
        private readonly List<AbsurdBody> counted = new List<AbsurdBody>(8);
        private Vector3 topRest;
        private bool topCached;
        private float mass, held, nextCheck, lastCue = float.NegativeInfinity;
        private int shownMass = -1;

        public bool Latched { get; private set; }
        public float CurrentMass => mass;

        private void Awake()
        {
            CacheTop();
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += ForceRefresh;
            ForceRefresh();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= ForceRefresh;
        }

        private void Update()
        {
            if (Latched || annex == null || !annex.Active || annex.App.IsPaused) return;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + checkInterval;
                mass = Measure();
                Refresh();
                Sink(Mathf.Clamp01(mass / requiredMass));
            }
            if (mass >= requiredMass)
            {
                held += Time.deltaTime;
                if (held >= holdSeconds) Latch();
                return;
            }
            held = 0f;
            if (mass < .5f || Time.time - lastCue < cueInterval) return;
            lastCue = Time.time;
            annex.Log(new AbsurdEvent("plate", "plate") { mass = mass, response = "insufficient" });
            annex.OnPlateProgress();
        }

        public void ResetState()
        {
            Latched = false;
            mass = held = nextCheck = 0f;
            lastCue = float.NegativeInfinity;
            Sink(0f);
            ForceRefresh();
        }

        private float Measure()
        {
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            Vector3 scale = transform.lossyScale;
            Vector3 half = Vector3.Scale(detectHalfExtents,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            int count = physics.OverlapBox(transform.TransformPoint(detectCenter), half, overlaps, transform.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            counted.Clear();
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = overlaps[i] != null ? overlaps[i].attachedRigidbody : null;
                AbsurdBody prop = body != null ? body.GetComponent<AbsurdBody>() : null;
                if (prop == null || prop.Held || counted.Contains(prop)) continue;
                counted.Add(prop);
                total += body.mass;
            }
            return total;
        }

        private void Latch()
        {
            Latched = true;
            Sink(1f);
            Refresh();
            annex.Log(new AbsurdEvent("plate", "plate") { mass = mass, response = "latched" });
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Chime, transform.position + Vector3.up * .5f);
            annex.OnPlateLatched();
        }

        private void CacheTop()
        {
            if (topCached || top == null) return;
            topCached = true;
            topRest = top.localPosition;
        }

        private void Sink(float amount)
        {
            CacheTop();
            if (top != null) top.localPosition = topRest + Vector3.down * (sinkDepth * amount);
        }

        private void ForceRefresh()
        {
            shownMass = -1;
            Refresh();
        }

        private void Refresh()
        {
            if (readout == null) return;
            if (Latched)
            {
                readout.text = Loc.T(LatchedKey);
                shownMass = -2;
                return;
            }
            int rounded = Mathf.RoundToInt(mass);
            if (rounded == shownMass) return;
            shownMass = rounded;
            readout.text = Loc.F(ReadoutKey, Mathf.RoundToInt(requiredMass), rounded);
        }
    }
}
