using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>A door leaf (kinematic body) that sinks into the floor when opened.</summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdDoor : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdAnnex annex;
        public string id = "door";
        public Transform leaf;
        public Vector3 openOffset = new Vector3(0f, -2.45f, 0f);
        public float speed = 1.5f;

        private Vector3 closedPosition;
        private bool cached;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            Cache();
        }

        public void Open()
        {
            if (IsOpen || leaf == null) return;
            Cache();
            IsOpen = true;
            if (annex == null) return;
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Whoosh, leaf.position, .9f, .7f);
            annex.Log(new AbsurdEvent("door_open", id));
        }

        public void ResetState()
        {
            Cache();
            IsOpen = false;
            if (leaf != null) leaf.localPosition = closedPosition;
        }

        private void Update()
        {
            if (leaf == null || !cached || annex != null && annex.App != null && annex.App.IsPaused) return;
            Vector3 target = IsOpen ? closedPosition + openOffset : closedPosition;
            Vector3 current = leaf.localPosition;
            if ((current - target).sqrMagnitude < 1e-8f) return;
            leaf.localPosition = Vector3.MoveTowards(current, target, speed * Time.deltaTime);
        }

        private void Cache()
        {
            if (cached || leaf == null) return;
            cached = true;
            closedPosition = leaf.localPosition;
        }
    }
}
