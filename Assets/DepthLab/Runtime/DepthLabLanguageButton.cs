using DistortedSpace.Localization;
using TMPro;
using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// Label of the main menu's LANGUAGE button (LabAction.Language). Always keeps the Latin word LANGUAGE, so the
    /// button stays findable whatever language is showing, and names the current language in that language.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DepthLabLanguageButton : MonoBehaviour
    {
        public TMP_Text label;

        private void OnEnable()
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>(true);
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => Loc.LanguageChanged -= Refresh;

        public static string Text(GameLanguage language)
        {
            switch (language)
            {
                case GameLanguage.Korean: return "LANGUAGE · 언어   /   한국어";
                case GameLanguage.Chinese: return "LANGUAGE · 语言   /   中文";
                default: return "LANGUAGE   /   ENGLISH";
            }
        }

        private void Refresh()
        {
            if (label != null) label.text = Text(Loc.Current);
        }
    }
}
