using DistortedSpace.Localization;
using TMPro;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A fixed wall terminal in one zone of the annex. It shows the latest instruction for that zone, blinks its lamp
    /// when a new one arrives and follows the language switch. It never follows the head: the player walks to it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdSignBoard : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdZone zone = AbsurdZone.Lobby;
        [Tooltip("For the Room zone: true for the swapped-in room (B), false for the duck room (A).")]
        public bool roomB;
        public TMP_Text message;
        public UnityEngine.UI.Image lamp;
        public Sprite lampIdle, lampActive, lampAlert;
        [Tooltip("Seconds the lamp blinks after a new line.")]
        public float blinkSeconds = 1.8f;

        private AbsurdCue cue;
        private bool hasCue, absurdTone = true;
        private float blinkUntil;

        public bool HasMessage => hasCue;
        public AbsurdCue Current => cue;

        public void Show(AbsurdCue line, bool absurd)
        {
            cue = line;
            hasCue = true;
            absurdTone = absurd;
            blinkUntil = Time.unscaledTime + blinkSeconds;
            Refresh();
        }

        public void ResetState()
        {
            hasCue = false;
            blinkUntil = 0f;
            Refresh();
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
            if (message != null) message.text = hasCue ? Loc.T(AbsurdLines.Key(cue, absurdTone)) : string.Empty;
            UpdateLamp();
        }

        private void Update()
        {
            UpdateLamp();
        }

        private void UpdateLamp()
        {
            if (lamp == null) return;
            Sprite wanted;
            if (!hasCue) wanted = lampIdle;
            else if (Time.unscaledTime < blinkUntil)
                wanted = Mathf.FloorToInt(Time.unscaledTime * 5f) % 2 == 0 ? lampAlert : lampActive;
            else wanted = lampActive;
            if (wanted != null && lamp.sprite != wanted) lamp.sprite = wanted;
        }
    }
}
