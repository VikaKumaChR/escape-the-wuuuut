using System.Collections.Generic;
using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// Poses the hub brawl's militia soldier (skinned from his own skeleton) in code, so he is not frozen in the
    /// model's A-pose: a boxing guard with bent knees and a light bounce, the right arm thrown during
    /// <see cref="LobbyBrawl"/>'s lunge, a lean back while he reels from the robot's dash. No clip is used.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DepthLabBrawlerPose : MonoBehaviour
    {
        public LobbyBrawl brawl;
        [Tooltip("The scaled skinned model: faces +Z, feet at its origin.")]
        public Transform model;

        private sealed class Bone
        {
            public Transform t;
            public Quaternion bindLocal;
            public Vector3 bindModelPosition;
        }

        private readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        private Quaternion guardLeft, guardRight, jabRight, sprawlLeft, sprawlRight;
        private float unitsPerMetre = 1f;
        private bool cached;

        private void Cache()
        {
            if (cached || model == null) return;
            cached = true;
            unitsPerMetre = 1f / Mathf.Max(1e-4f, model.lossyScale.y);
            foreach (Transform node in model.GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(node.name))
                    bones[node.name] = new Bone
                    {
                        t = node, bindLocal = node.localRotation, bindModelPosition = model.InverseTransformPoint(node.position)
                    };
            guardLeft = Reach("LeftArm", "LeftForeArm", new Vector3(-.45f, -.62f, .65f));
            guardRight = Reach("RightArm", "RightForeArm", new Vector3(.45f, -.62f, .65f));
            jabRight = Reach("RightArm", "RightForeArm", new Vector3(.12f, .02f, 1f));
            // Knocked flat: arms flung out above the head.
            sprawlLeft = Reach("LeftArm", "LeftForeArm", new Vector3(-.8f, .6f, 0f));
            sprawlRight = Reach("RightArm", "RightForeArm", new Vector3(.8f, .6f, 0f));
        }

        private Quaternion Reach(string from, string to, Vector3 target)
        {
            if (!bones.TryGetValue(from, out Bone a) || !bones.TryGetValue(to, out Bone b)) return Quaternion.identity;
            Vector3 direction = b.bindModelPosition - a.bindModelPosition;
            return direction.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.FromToRotation(direction, target.normalized);
        }

        private void LateUpdate()
        {
            Cache();
            if (model == null || bones.Count == 0) return;
            float punch = brawl != null ? brawl.HumanPunch : 0f;
            float reel = brawl != null ? brawl.HumanReel : 0f;
            float down = brawl != null ? brawl.HumanDown : 0f;
            float bounce = Mathf.Sin(Time.time * 6.2f);

            if (bones.TryGetValue("Hip", out Bone hip))
                hip.t.position = model.TransformPoint(hip.bindModelPosition +
                    Vector3.up * ((-.04f + .012f * bounce) * unitsPerMetre));
            Set("back_mid", Quaternion.AngleAxis(-22f * punch, Vector3.up) * Quaternion.AngleAxis(8f - 24f * reel, Vector3.right));
            Set("head", Quaternion.AngleAxis(8f * punch, Vector3.up) * Quaternion.AngleAxis(6f - 14f * reel, Vector3.right));

            Set("LeftArm", Quaternion.Slerp(guardLeft, sprawlLeft, down));
            Set("LeftForeArm", Swing(Mathf.Lerp(118f, 15f, down)));
            Set("RightArm", Quaternion.Slerp(Quaternion.Slerp(guardRight, jabRight, punch), sprawlRight, down));
            Set("RightForeArm", Swing(Mathf.Lerp(Mathf.Lerp(118f, 8f, punch), 15f, down)));

            Set("LeftUpLeg", Swing(16f));
            Set("RightUpLeg", Swing(-6f));
            Set("LeftLeg", Flex(22f + 4f * bounce));
            Set("RightLeg", Flex(18f - 4f * bounce));
        }

        private static Quaternion Swing(float degrees) => Quaternion.AngleAxis(-degrees, Vector3.right);

        private static Quaternion Flex(float degrees) => Quaternion.AngleAxis(degrees, Vector3.right);

        private void Set(string name, Quaternion delta)
        {
            if (!bones.TryGetValue(name, out Bone bone) || bone.t.parent == null) return;
            Quaternion parent = Quaternion.Inverse(model.rotation) * bone.t.parent.rotation;
            bone.t.localRotation = Quaternion.Inverse(parent) * delta * parent * bone.bindLocal;
        }
    }
}
