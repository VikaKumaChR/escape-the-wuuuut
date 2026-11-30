using DistortedSpace.Localization;
using TMPro;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>Change-blindness probe: did the participant notice that both rooms share one location?</summary>
    [DisallowMultipleComponent]
    public sealed class ProbeQuestion : MonoBehaviour, IAbsurdResettable
    {
        public const string QuestionKey = "你觉得这个房间和刚才的鸭子房间位于同一位置吗？";
        public const string YesKey = "是";
        public const string NoKey = "否";

        public AbsurdAnnex annex;
        public GameObject panel;
        public TMP_Text question, yesLabel, noLabel;

        private float shownAt;

        public bool Showing { get; private set; }
        public bool Answered { get; private set; }

        internal bool CanAnswer => Showing && !Answered && annex != null && annex.Active && !annex.App.IsPaused;

        public void Show()
        {
            if (Showing || Answered) return;
            Showing = true;
            shownAt = Time.time;
            if (panel != null) panel.SetActive(true);
            Refresh();
            if (annex != null && annex.Sfx != null) annex.Sfx.Play(SfxKind.Chime, transform.position, .4f, 1.5f);
        }

        public void ResetState()
        {
            Showing = Answered = false;
            if (panel != null) panel.SetActive(false);
        }

        internal void Answer(bool sameLocation, AbsurdPointer pointer)
        {
            if (!CanAnswer) return;
            Answered = true;
            Showing = false;
            if (panel != null) panel.SetActive(false);
            annex.Log(new AbsurdEvent("probe", "same_location")
            {
                response = sameLocation ? "yes" : "no",
                rtMs = (Time.time - shownAt) * 1000f,
                inputMode = pointer.InputMode
            });
            pointer.Haptic(.3f, .05f);
            annex.OnProbe(sameLocation);
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
        }

        private void Refresh()
        {
            if (question != null) question.text = Loc.T(QuestionKey);
            if (yesLabel != null) yesLabel.text = Loc.T(YesKey);
            if (noLabel != null) noLabel.text = Loc.T(NoKey);
        }
    }
}
