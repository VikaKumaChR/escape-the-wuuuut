using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Between-session experimental conditions. The hub console edits them on Quest; desktop builds may also use
    /// -participant 7, -texture on|off, -tone absurd|neutral and -absurd-unlock.
    /// </summary>
    public static class AbsurdConditions
    {
        public const string TextureKey = "DepthLab.Absurd.PixelTextures";
        public const string ToneKey = "DepthLab.Absurd.AbsurdTone";
        public const string UnlockKey = "DepthLab.Absurd.UnlockOverride";
        private static bool launchApplied;

        public static bool LaunchUnlock { get; private set; }

        public static bool PixelTextures
        {
            get => PlayerPrefs.GetInt(TextureKey, 1) != 0;
            set => Store(TextureKey, value);
        }

        public static bool AbsurdTone
        {
            get => PlayerPrefs.GetInt(ToneKey, 1) != 0;
            set => Store(ToneKey, value);
        }

        public static bool UnlockOverride
        {
            get => PlayerPrefs.GetInt(UnlockKey, 0) != 0;
            set => Store(UnlockKey, value);
        }

        /// <summary>The annex opens after Lab 04, or earlier for pilots via the console or -absurd-unlock.</summary>
        public static bool IsUnlocked => LaunchUnlock || UnlockOverride || DepthLabProgress.Read(3).completed;

        public static void ApplyLaunchOptions()
        {
            AbsurdTelemetry.ApplyLaunchParticipant();
            if (launchApplied) return;
            launchApplied = true;
            bool? texture = AbsurdLaunchOptions.Choice("-texture", "on", "off");
            if (texture.HasValue) PixelTextures = texture.Value;
            bool? tone = AbsurdLaunchOptions.Choice("-tone", "absurd", "neutral");
            if (tone.HasValue) AbsurdTone = tone.Value;
            LaunchUnlock = AbsurdLaunchOptions.TryGet("-absurd-unlock", out _);
        }

        private static void Store(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
