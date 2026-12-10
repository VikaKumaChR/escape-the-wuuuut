using System;

namespace DepthLab
{
    /// <summary>
    /// Session flag set when the player clears the Absurd Annex. While it is set the hub crowd (HubCrowd) leaves its
    /// idle posts and dances on the hub stage. Not saved: a new session (or participant) starts with a quiet hub.
    /// </summary>
    public static class HubParty
    {
        public static bool Cleared { get; private set; }

        // Also when the editor enters Play Mode without a domain reload.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Cleared = false;
        }

        /// <summary>Raised once when <see cref="Cleared"/> becomes true.</summary>
        public static event Action Started;

        public static void Celebrate()
        {
            if (Cleared) return;
            Cleared = true;
            Started?.Invoke();
        }

        /// <summary>Back to a quiet hub (tests and the review tool).</summary>
        public static void Reset()
        {
            Cleared = false;
        }
    }
}
