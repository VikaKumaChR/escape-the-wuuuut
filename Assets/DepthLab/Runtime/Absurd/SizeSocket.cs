using UnityEngine;

namespace DepthLab.Absurd
{
    public enum SocketResult { Ok, TooSmall, TooBig, WrongObject }

    /// <summary>
    /// Accepts only the key, and only at 60 cm ± 20 %. A hanging (caught) or resting key is judged after a short
    /// dwell; the right size locks it in place and opens the west corridor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SizeSocket : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdAnnex annex;
        public string acceptId = AbsurdAnnex.KeyId;
        public float targetSize = .6f;
        [Range(0f, 1f)] public float tolerance = .2f;
        public Transform snapPoint;
        public Vector3 detectCenter = new Vector3(0f, .5f, 0f);
        public Vector3 detectHalfExtents = new Vector3(.5f, .5f, .5f);
        public float dwellSeconds = .25f;

        private readonly Collider[] overlaps = new Collider[16];
        private AbsurdBody candidate, judged;
        private float candidateSince, judgedSize;

        public bool Solved { get; private set; }

        public static SocketResult Judge(string id, string acceptId, float size, float target, float tolerance)
        {
            if (id != acceptId) return SocketResult.WrongObject;
            if (size < target * (1f - tolerance)) return SocketResult.TooSmall;
            if (size > target * (1f + tolerance)) return SocketResult.TooBig;
            return SocketResult.Ok;
        }

        public static string ResultId(SocketResult result)
        {
            switch (result)
            {
                case SocketResult.Ok: return "ok";
                case SocketResult.TooSmall: return "too_small";
                case SocketResult.TooBig: return "too_big";
                default: return "wrong_object";
            }
        }

        public void ResetState()
        {
            Solved = false;
            candidate = judged = null;
            judgedSize = 0f;
        }

        private void Update()
        {
            if (Solved || annex == null || !annex.Active || annex.App.IsPaused) return;
            AbsurdBody body = FindCandidate();
            if (body != candidate)
            {
                candidate = body;
                candidateSince = Time.time;
            }
            if (body == null)
            {
                judged = null;
                return;
            }
            if (Time.time - candidateSince < dwellSeconds) return;
            float size = body.Size;
            // Judge each entry once; a resize of more than 5 % counts as a new attempt.
            if (body == judged && Mathf.Abs(size - judgedSize) <= judgedSize * .05f) return;
            judged = body;
            judgedSize = size;
            SocketResult result = Judge(body.id, acceptId, size, targetSize, tolerance);
            annex.Log(new AbsurdEvent("socket", body.id)
            {
                response = ResultId(result), scaleRatio = body.Ratio, mass = body.Body.mass
            });
            if (result == SocketResult.Ok) Accept(body);
            else if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Buzz, transform.position + Vector3.up * .8f, .6f);
            annex.OnSocket(result);
        }

        private AbsurdBody FindCandidate()
        {
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            Vector3 scale = transform.lossyScale;
            Vector3 half = Vector3.Scale(detectHalfExtents,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            int count = physics.OverlapBox(transform.TransformPoint(detectCenter), half, overlaps, transform.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            AbsurdBody best = null;
            for (int i = 0; i < count; i++)
            {
                Rigidbody rigidbody = overlaps[i] != null ? overlaps[i].attachedRigidbody : null;
                AbsurdBody body = rigidbody != null ? rigidbody.GetComponent<AbsurdBody>() : null;
                if (body == null || body.Locked || body.Held && !body.Dangling) continue;
                if (body.id == acceptId) return body;
                if (best == null) best = body;
            }
            return best;
        }

        private void Accept(AbsurdBody body)
        {
            Solved = true;
            if (body.Owner is FishingRod rod) rod.Detach(body);
            body.SetLocked(true);
            if (snapPoint != null)
            {
                body.transform.rotation = snapPoint.rotation;
                body.transform.position = snapPoint.position - body.transform.TransformVector(body.Box.center);
            }
            Physics.SyncTransforms();
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Chime, transform.position + Vector3.up, .8f);
        }
    }
}
