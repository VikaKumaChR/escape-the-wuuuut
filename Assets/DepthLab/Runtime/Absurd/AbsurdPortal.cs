using DepthLab.Pixel;
using DistortedSpace.Localization;
using TMPro;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Hub console for the annex: the enter button plus the between-session conditions (participant id, pixel
    /// textures, tutor tone, pilot unlock), so Quest sessions can be configured without a command line.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdPortal : MonoBehaviour
    {
        public const string TitleKey = "荒诞附馆";
        public const string LockedKey = "完成 Lab 04 后开放";
        public const string OpenKey = "已开放：通关后的额外关卡";
        public const string EnterKey = "进入荒诞附馆";
        public const string ParticipantKey = "受试者 {0}";
        public const string TextureOnKey = "像素纹理：开";
        public const string TextureOffKey = "像素纹理：关";
        public const string ToneAbsurdKey = "讲解语气：荒诞";
        public const string ToneNeutralKey = "讲解语气：中性";
        public const string UnlockOnKey = "试点解锁：开";
        public const string UnlockOffKey = "试点解锁：关";

        public AbsurdAnnex annex;
        public Canvas canvas;
        public TMP_Text title, status, enterLabel, participantLabel, textureLabel, toneLabel, unlockLabel;
        public UnityEngine.UI.Button enterButton;

        private int shownState = -1;
        private float nextPoll;

        public void Enter()
        {
            if (annex != null) annex.Enter();
            ForceRefresh();
        }

        public void ParticipantUp()
        {
            Step(1);
        }

        public void ParticipantDown()
        {
            Step(-1);
        }

        public void ToggleTexture()
        {
            AbsurdConditions.PixelTextures = !AbsurdConditions.PixelTextures;
            PixelTextureSwitch.ApplyAll(AbsurdConditions.PixelTextures);
            ForceRefresh();
        }

        public void ToggleTone()
        {
            AbsurdConditions.AbsurdTone = !AbsurdConditions.AbsurdTone;
            ForceRefresh();
        }

        public void ToggleUnlock()
        {
            AbsurdConditions.UnlockOverride = !AbsurdConditions.UnlockOverride;
            ForceRefresh();
        }

        private void OnEnable()
        {
            AbsurdConditions.ApplyLaunchOptions();
            Loc.LanguageChanged += ForceRefresh;
            ForceRefresh();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= ForceRefresh;
        }

        private void Start()
        {
            DepthLabApp app = DepthLabApp.Instance;
            if (canvas != null && app != null && app.headCamera != null) canvas.worldCamera = app.headCamera;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 1f;
            Refresh();
        }

        private void Step(int delta)
        {
            int next = AbsurdTelemetry.StoredParticipant + delta;
            AbsurdTelemetry.StoredParticipant = next < 1 ? 999 : next > 999 ? 1 : next;
            ForceRefresh();
        }

        private void ForceRefresh()
        {
            shownState = -1;
            Refresh();
        }

        private void Refresh()
        {
            bool unlocked = AbsurdConditions.IsUnlocked;
            int participant = AbsurdTelemetry.StoredParticipant;
            int state = participant << 4 | (unlocked ? 1 : 0) | (AbsurdConditions.PixelTextures ? 2 : 0) |
                (AbsurdConditions.AbsurdTone ? 4 : 0) | (AbsurdConditions.UnlockOverride ? 8 : 0);
            if (state == shownState) return;
            shownState = state;
            SetText(title, Loc.T(TitleKey));
            SetText(status, Loc.T(unlocked ? OpenKey : LockedKey));
            SetText(enterLabel, Loc.T(EnterKey));
            SetText(participantLabel, Loc.F(ParticipantKey, AbsurdTelemetry.FormatParticipant(participant)));
            SetText(textureLabel, Loc.T(AbsurdConditions.PixelTextures ? TextureOnKey : TextureOffKey));
            SetText(toneLabel, Loc.T(AbsurdConditions.AbsurdTone ? ToneAbsurdKey : ToneNeutralKey));
            SetText(unlockLabel, Loc.T(AbsurdConditions.UnlockOverride ? UnlockOnKey : UnlockOffKey));
            if (enterButton != null) enterButton.interactable = unlocked;
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null) text.text = value;
        }
    }
}
