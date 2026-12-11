using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DepthLab.Editor
{
    /// <summary>
    /// Round 4 of the final-round pass (user notes of 2026-12-11), hub and labs side, with the models the user added
    /// to the Models folder:
    /// <list type="bullet">
    /// <item>the Tu-22 circling the open sky over the hub, with a wingman: one of the soldiers (picked at random each
    /// time the hub shows) flying beside it face down in a T-pose (HubSkyFlight);</item>
    /// <item>the two new Turkmen soldiers chatting at the back of the hub;</item>
    /// <item>Lab 02: a pool of soldiers that fly like birds over the forest, a random few at a time (HumanFlock).</item>
    /// </list>
    /// </summary>
    public static partial class DepthLabFinalRound
    {
        /// <summary>Every converted human with its own skeleton (Tools/pdx_to_unity.py --skinned).</summary>
        private static readonly string[] Humans =
        {
            "Turkmen_infantry", "Turkmen_cavalry", "ENG_infantry", "ENG_light_infantry", "ENG_marine", "ENG_air_assault",
            "AGL_militia_infantry", "TAI_militia_infantry"
        };

        private static void Round4(DepthLabApp app)
        {
            float floor = HubFloorY(app);
            int flyers = BuildSkyFlight(app, floor);
            int chatting = BuildTurkmenPair(app, floor);
            int birds = BuildLabBirds(app);
            Debug.Log("FINAL_ROUND_4_HUB: sky flight with " + flyers + " possible wingmen, " + chatting +
                " Turkmen soldiers in the hub, " + birds + " human birds over Lab 02.");
        }

        /// <summary>A soldier model scaled to <paramref name="metres"/> tall, feet at the root, facing +Z.</summary>
        private static Transform Human(Transform parent, string name, string model, float metres, out Transform skinned)
        {
            skinned = null;
            if (!ReferenceModelTools.HasSkin(model) || !ReferenceModelTools.Exists(model))
            {
                Debug.LogWarning("Final round 4: no skeleton for " + model + "; run Tools/pdx_to_unity.py --skinned. Skipped.");
                return null;
            }
            Transform root = Node(parent, name);
            GameObject node = ReferenceModelTools.CreateSkinned(model, name + " Model", root);
            Bounds bounds = node.GetComponent<SkinnedMeshRenderer>().sharedMesh.bounds;
            float scale = metres / Mathf.Max(1e-4f, bounds.size.y);
            node.transform.localScale = Vector3.one * scale;
            node.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
            // Animated by code every frame, sometimes far from where it was built: keep it drawn.
            node.GetComponent<SkinnedMeshRenderer>().updateWhenOffscreen = true;
            skinned = node.transform;
            return root;
        }

        // ---------------------------------------------------------------- the plane and its wingman

        private static int BuildSkyFlight(DepthLabApp app, float floor)
        {
            Transform group = Recreate(app.menuSpace.transform, "Hub Sky Flight", Vector3.zero);
            Transform pivot = Node(group, "Plane Pivot", new Vector3(0f, floor + 13f, 12f));
            if (PlaceModel(pivot, "Tu-22", "TU22", 2, 11f, Vector3.zero, Quaternion.identity, true) == null)
            {
                Object.DestroyImmediate(group.gameObject);
                return 0;
            }
            // The wingman rides on the inner side of the turn, a little behind the wing, face down, head first.
            Transform slot = Node(pivot, "Wingman Slot", new Vector3(-7.5f, .4f, -2f));
            var roots = new List<Transform>();
            var models = new List<Transform>();
            foreach (string model in Humans)
            {
                Transform root = Human(slot, "Wingman " + model, model, 3f, out Transform skinned);
                if (root == null) continue;
                // Lying face down with the head along the flight (+Z): feet at the slot, body forward.
                root.localRotation = Quaternion.Euler(90f, 0f, 0f);
                root.localPosition = new Vector3(0f, 0f, -1.5f);
                root.gameObject.SetActive(false);
                roots.Add(root);
                models.Add(skinned);
            }
            HubSkyFlight flight = group.gameObject.AddComponent<HubSkyFlight>();
            flight.plane = pivot;
            flight.flyers = roots.ToArray();
            flight.flyerModels = models.ToArray();
            flight.centre = new Vector3(0f, floor + 13f, 1.5f);
            flight.radius = 10.5f;
            flight.speed = 7f;
            flight.bank = 20f;
            return roots.Count;
        }

        // ---------------------------------------------------------------- the new soldiers in the hub

        /// <summary>
        /// The two Turkmen soldiers stand on the open left side of the hub, beside the marine's patrol line, chatting
        /// (hands on hips). They are not part of the stage party: they keep chatting while everybody else dances.
        /// </summary>
        private static int BuildTurkmenPair(DepthLabApp app, float floor)
        {
            Transform group = Recreate(app.menuSpace.transform, "Hub Turkmen", Vector3.zero);
            var a = new Vector3(-4.45f, floor, -.85f);
            var b = new Vector3(-3.55f, floor, -1.75f);
            HubDancer Chat(string name, string model, Vector3 at, Vector3 other)
            {
                Transform root = Human(group, name, model, 1.8f, out Transform skinned);
                if (root == null) return null;
                root.localPosition = at;
                root.localRotation = Quaternion.Euler(0f, Mathf.Atan2(other.x - at.x, other.z - at.z) * Mathf.Rad2Deg, 0f);
                HubDancer dancer = root.gameObject.AddComponent<HubDancer>();
                dancer.model = skinned;
                dancer.idle = HubIdle.Chat;
                return dancer;
            }
            HubDancer infantry = Chat("Chatting Turkmen Infantry", "Turkmen_infantry", a, b);
            HubDancer cavalry = Chat("Chatting Turkmen Cavalry", "Turkmen_cavalry", b, a);
            if (infantry != null && cavalry != null)
            {
                infantry.watch = cavalry.transform;
                cavalry.watch = infantry.transform;
            }
            return (infantry != null ? 1 : 0) + (cavalry != null ? 1 : 0);
        }

        // ---------------------------------------------------------------- Lab 02 birds

        /// <summary>
        /// One bird per soldier model on its own loop inside the forest room, above the trees (2.8 m) and under the
        /// wall tops (3.6 m) where the lab lights reach them; HumanFlock lets a random four fly. No colliders and
        /// above head height, so the hidden-path puzzle is untouched.
        /// </summary>
        private static int BuildLabBirds(DepthLabApp app)
        {
            ParallaxForestChapter lab = app.chapters != null ? app.chapters.OfType<ParallaxForestChapter>().FirstOrDefault() : null;
            if (lab == null) return 0;
            Transform group = Recreate(lab.transform, "Human Birds", Vector3.zero);
            // Centre, radius, speed, clockwise: loops 3.1 to 4.2 m up, inside the room (lab-local: x ±6, z ±7).
            (Vector3 centre, float radius, float speed, bool clockwise)[] paths =
            {
                (new Vector3(0f, 3.3f, 1.5f), 3.6f, 2.1f, false),
                (new Vector3(-2f, 3.8f, 3f), 2.5f, 1.8f, true),
                (new Vector3(2f, 3.1f, -1f), 3f, 2.3f, true),
                (new Vector3(0f, 4.2f, 3.5f), 3f, 2.4f, false),
                (new Vector3(-3f, 3.5f, -2f), 2.2f, 1.7f, true),
                (new Vector3(2.5f, 3.9f, 4.2f), 2.4f, 1.9f, false),
                (new Vector3(0f, 3.6f, -3f), 3.2f, 2.2f, true),
                (new Vector3(3f, 3.4f, 1f), 2.4f, 2f, false)
            };
            var birds = new List<HumanBird>();
            for (int i = 0; i < Humans.Length; i++)
            {
                Transform root = Human(group, "Bird " + Humans[i], Humans[i], 1.8f, out Transform skinned);
                if (root == null) continue;
                (Vector3 centre, float radius, float speed, bool clockwise) path = paths[i % paths.Length];
                HumanBird bird = root.gameObject.AddComponent<HumanBird>();
                bird.model = skinned;
                bird.centre = path.centre;
                bird.radius = path.radius;
                bird.speed = path.speed;
                bird.clockwise = path.clockwise;
                bird.phase = i * 1.37f % (Mathf.PI * 2f);
                bird.flapsPerSecond = 1.3f + .15f * (i % 4);
                birds.Add(bird);
            }
            HumanFlock flock = group.gameObject.AddComponent<HumanFlock>();
            flock.birds = birds.ToArray();
            flock.count = Mathf.Min(4, birds.Count);
            return birds.Count;
        }
    }
}
