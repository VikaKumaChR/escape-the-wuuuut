using System.Collections.Generic;
using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// Code-driven posing for the converted soldier skeletons (33 bones, the same rig for every infantry model in the
    /// given files, which ship no animation for them). Rotations are given in the model's own space (faces +Z, +X is
    /// its right, +Y up) and stack on top of what the parent bone carries, as in AbsurdGuard and DepthLabBrawlerPose.
    /// </summary>
    public sealed class SoldierRig
    {
        private sealed class Bone
        {
            public Transform t;
            public Quaternion bindLocal;
            public Vector3 bindModelPosition;
        }

        private readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();

        public Transform Model { get; }
        public float UnitsPerMetre { get; }
        public bool Valid => bones.Count > 0;

        public SoldierRig(Transform model)
        {
            Model = model;
            if (model == null) return;
            UnitsPerMetre = 1f / Mathf.Max(1e-4f, model.lossyScale.y);
            foreach (Transform node in model.GetComponentsInChildren<Transform>(true))
                if (node != model && !bones.ContainsKey(node.name))
                    bones[node.name] = new Bone
                    {
                        t = node, bindLocal = node.localRotation, bindModelPosition = model.InverseTransformPoint(node.position)
                    };
        }

        /// <summary>Model-space rotation that turns the bind direction from one bone to the next toward a target.</summary>
        public Quaternion Reach(string from, string to, Vector3 target)
        {
            if (!bones.TryGetValue(from, out Bone a) || !bones.TryGetValue(to, out Bone b)) return Quaternion.identity;
            Vector3 direction = b.bindModelPosition - a.bindModelPosition;
            return direction.sqrMagnitude < 1e-8f || target.sqrMagnitude < 1e-8f
                ? Quaternion.identity : Quaternion.FromToRotation(direction, target.normalized);
        }

        /// <summary>Upper arm pointing along <paramref name="direction"/> (model space).</summary>
        public void Arm(bool left, Vector3 direction)
        {
            Set(left ? "LeftArm" : "RightArm", Reach(left ? "LeftArm" : "RightArm", left ? "LeftForeArm" : "RightForeArm",
                direction));
        }

        /// <summary>Elbow bend, degrees (the forearm swings forward).</summary>
        public void Elbow(bool left, float degrees)
        {
            Set(left ? "LeftForeArm" : "RightForeArm", Swing(degrees));
        }

        /// <summary>Hip offset from the bind pose, metres in model space.</summary>
        public void HipOffset(Vector3 metres)
        {
            if (!bones.TryGetValue("Hip", out Bone hip)) return;
            hip.t.position = Model.TransformPoint(hip.bindModelPosition + metres * UnitsPerMetre);
        }

        public void Set(string name, Quaternion delta)
        {
            if (!bones.TryGetValue(name, out Bone bone) || bone.t.parent == null) return;
            Quaternion parent = Quaternion.Inverse(Model.rotation) * bone.t.parent.rotation;
            bone.t.localRotation = Quaternion.Inverse(parent) * delta * parent * bone.bindLocal;
        }

        /// <summary>Forward swing (a limb pointing down moves toward +Z) about the model's lateral axis.</summary>
        public static Quaternion Swing(float degrees) => Quaternion.AngleAxis(-degrees, Vector3.right);

        /// <summary>Knee bend: the shank folds back.</summary>
        public static Quaternion Flex(float degrees) => Quaternion.AngleAxis(degrees, Vector3.right);

        // ---------------------------------------------------------------- whole poses

        /// <summary>Relaxed standing: arms down, slight breathing, head yaw in degrees.</summary>
        public void Stand(float breathe, float headYaw, float headPitch = 0f)
        {
            HipOffset(Vector3.zero);
            Set("Hip", Quaternion.identity);
            Set("back_mid", Quaternion.AngleAxis(2f + breathe * 1.2f, Vector3.right));
            Set("head", Quaternion.AngleAxis(headYaw, Vector3.up) * Quaternion.AngleAxis(headPitch, Vector3.right));
            Arm(true, new Vector3(-.2f, -1f, .05f));
            Arm(false, new Vector3(.2f, -1f, .05f));
            Elbow(true, 12f);
            Elbow(false, 12f);
            Legs(0f, 0f, 4f, 4f);
        }

        /// <summary>Walk cycle at phase <paramref name="cycle"/> (radians) and amount 0–1.</summary>
        public void Walk(float cycle, float amount, float headYaw)
        {
            float s = Mathf.Sin(cycle), c = Mathf.Cos(cycle);
            HipOffset(Vector3.up * ((Mathf.Abs(s) - .5f) * .03f * amount));
            Set("Hip", Quaternion.AngleAxis(3f * amount * s, Vector3.up));
            Set("back_mid", Quaternion.AngleAxis(3f * amount, Vector3.right) * Quaternion.AngleAxis(-4f * amount * s, Vector3.up));
            Set("head", Quaternion.AngleAxis(headYaw, Vector3.up));
            float swing = 20f * amount * s;
            Set("LeftArm", Swing(-swing) * Reach("LeftArm", "LeftForeArm", new Vector3(-.2f, -1f, .05f)));
            Set("RightArm", Swing(swing) * Reach("RightArm", "RightForeArm", new Vector3(.2f, -1f, .05f)));
            Elbow(true, 14f + 16f * amount);
            Elbow(false, 14f + 16f * amount);
            float thigh = 26f * amount;
            Legs(thigh * s, -thigh * s, 6f + 48f * amount * Mathf.Max(0f, c), 6f + 48f * amount * Mathf.Max(0f, -c));
        }

        public void Legs(float leftThigh, float rightThigh, float leftKnee, float rightKnee)
        {
            Set("LeftUpLeg", Swing(leftThigh));
            Set("RightUpLeg", Swing(rightThigh));
            Set("LeftLeg", Flex(leftKnee));
            Set("RightLeg", Flex(rightKnee));
        }

        /// <summary>
        /// One of five dances at beat position <paramref name="beat"/> (1 = one beat). Everything moves on the beat:
        /// a knee bounce, a hip sway and a head nod, plus a style-specific arm routine.
        /// </summary>
        public void Dance(int style, float beat)
        {
            float phase = beat * Mathf.PI;               // half a cycle per beat
            float bounce = Mathf.Abs(Mathf.Sin(phase));  // 0 on the beat, 1 between
            float sway = Mathf.Sin(phase * .5f);         // one side per beat
            HipOffset(new Vector3(.05f * sway, -.06f + .05f * bounce, 0f));
            Set("Hip", Quaternion.AngleAxis(10f * sway, Vector3.up) * Quaternion.AngleAxis(-5f * sway, Vector3.forward));
            Set("back_mid", Quaternion.AngleAxis(4f + 6f * bounce, Vector3.right) * Quaternion.AngleAxis(-8f * sway, Vector3.up) *
                Quaternion.AngleAxis(6f * sway, Vector3.forward));
            Set("head", Quaternion.AngleAxis(-12f * bounce + 6f, Vector3.right) * Quaternion.AngleAxis(10f * sway, Vector3.up));
            float knee = 14f + 26f * (1f - bounce);
            Legs(8f + 10f * Mathf.Max(0f, sway), 8f + 10f * Mathf.Max(0f, -sway), knee + 10f * Mathf.Max(0f, sway),
                knee + 10f * Mathf.Max(0f, -sway));

            switch (((style % 5) + 5) % 5)
            {
                case 0: // both arms up, waving overhead
                    Arm(true, new Vector3(-.35f + .3f * sway, 1f, .1f));
                    Arm(false, new Vector3(.35f + .3f * sway, 1f, .1f));
                    Elbow(true, 10f + 10f * bounce);
                    Elbow(false, 10f + 10f * bounce);
                    break;
                case 1: // disco point: right arm up-out / down-across, left hand on the hip
                    bool up = Mathf.Repeat(beat, 2f) < 1f;
                    Arm(false, up ? new Vector3(.6f, .9f, .25f) : new Vector3(-.35f, -.65f, .45f));
                    Elbow(false, 4f);
                    Arm(true, new Vector3(-.75f, -.55f, -.15f));
                    Elbow(true, 95f);
                    break;
                case 2: // robot: upper arms out, forearms flipping up and down in turn
                    Arm(true, new Vector3(-1f, -.05f, .15f));
                    Arm(false, new Vector3(1f, -.05f, .15f));
                    Elbow(true, sway > 0f ? 95f : 20f);
                    Elbow(false, sway > 0f ? 20f : 95f);
                    break;
                case 3: // fist pump with the right, the left one keeps time low
                    Arm(false, Vector3.Lerp(new Vector3(.3f, .25f, .7f), new Vector3(.25f, 1f, .2f), 1f - bounce));
                    Elbow(false, Mathf.Lerp(90f, 10f, 1f - bounce));
                    Arm(true, new Vector3(-.4f, -.8f, .35f));
                    Elbow(true, 60f + 20f * bounce);
                    break;
                default: // clap: hands meet in front on every beat
                    float open = bounce;
                    Arm(true, new Vector3(-.25f - .5f * open, -.25f, 1f));
                    Arm(false, new Vector3(.25f + .5f * open, -.25f, 1f));
                    Elbow(true, 35f);
                    Elbow(false, 35f);
                    break;
            }
        }

        /// <summary>Cheering a fight: fists up, pumping on <paramref name="pump"/> (0–1).</summary>
        public void Cheer(float pump, float breathe, float headYaw)
        {
            HipOffset(Vector3.up * (.02f * pump));
            Set("Hip", Quaternion.identity);
            Set("back_mid", Quaternion.AngleAxis(4f + breathe, Vector3.right));
            Set("head", Quaternion.AngleAxis(headYaw, Vector3.up) * Quaternion.AngleAxis(-6f * pump, Vector3.right));
            Arm(false, Vector3.Lerp(new Vector3(.35f, .15f, .7f), new Vector3(.3f, 1f, .25f), pump));
            Elbow(false, Mathf.Lerp(100f, 15f, pump));
            Arm(true, new Vector3(-.35f, .1f, .75f));
            Elbow(true, 105f);
            Legs(4f, -2f, 8f + 6f * pump, 6f);
        }

        /// <summary>Salute (right hand to the brow) blended in by <paramref name="amount"/>.</summary>
        public void Salute(float amount, float breathe, float headYaw)
        {
            Stand(breathe, headYaw);
            if (amount <= 0f) return;
            Set("RightArm", Quaternion.Slerp(Reach("RightArm", "RightForeArm", new Vector3(.2f, -1f, .05f)),
                Reach("RightArm", "RightForeArm", new Vector3(.85f, .35f, .4f)), amount));
            Elbow(false, Mathf.Lerp(12f, 140f, amount));
        }

        /// <summary>Hands on hips, weight on one leg (chatting).</summary>
        public void HandsOnHips(float breathe, float headYaw, float talk)
        {
            HipOffset(new Vector3(.03f, 0f, 0f));
            Set("Hip", Quaternion.AngleAxis(-4f, Vector3.forward));
            Set("back_mid", Quaternion.AngleAxis(2f + breathe, Vector3.right) * Quaternion.AngleAxis(4f * talk, Vector3.up));
            Set("head", Quaternion.AngleAxis(headYaw + 6f * talk, Vector3.up) * Quaternion.AngleAxis(4f * talk, Vector3.right));
            Arm(true, new Vector3(-.75f, -.6f, -.1f));
            Arm(false, new Vector3(.75f, -.6f, -.1f));
            Elbow(true, 100f);
            Elbow(false, 100f);
            Legs(2f, -4f, 3f, 12f);
        }
    }
}
