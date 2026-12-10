using System;
using System.Collections.Generic;
using System.Linq;
using DistortedSpace.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DepthLab.Editor
{
    /// <summary>
    /// Scene changes for playing on the headset, applied to the playable scene and saved (idempotent):
    /// a LANGUAGE button under the chapter cards on the main menu (the headset has no L key), and menu labels and
    /// credits that no longer call the build desktop-only or claim OpenXR is missing.
    /// </summary>
    public static class DepthLabQuestControls
    {
        private const string ScenePath = "Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity";
        private const string OldCreditsTail = "当前为桌面研究预览版，尚未安装 OpenXR 或 XR Management。\nVR 需另行配置 XR 加载器并进行真实设备验证。";
        private const string NewCreditsTail = "电脑版可直接游玩；Meta Quest 3 版通过 OpenXR 构建为 APK。";

        // Chinese source text (the string-table keys) of the menu labels, old → new.
        private static readonly (string from, string to)[] MenuLabels =
        {
            ("研究预览版   /   01.0\nVR 尚需配置与硬件验证", "研究版   /   01.0\n电脑与 Meta Quest 3"),
            ("桌面预览：左键点击／按住抓取，滚轮调远近；右键拖动视角；WASD 移动；Q/E 转向；Esc 暂停。VR 需另配 XR 加载器。",
             "电脑：左键点击／按住抓取，滚轮调远近，右键看，WASD 移动，Q/E 转向，Esc 暂停，L 换语言。Quest：射线＋扳机点击，Grip 抓取，摇杆移动转向。"),
            ("桌面预览   •   01.0", "电脑 + QUEST 3   •   01.0"),
        };

        [MenuItem("DEPTHLAB/Quest/4. Add VR Menu Controls")]
        public static void Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string result = ApplyTo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("QUEST_CONTROLS " + result);
        }

        public static void ApplyBatch()
        {
            int code = 0;
            try { Apply(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        internal static string ApplyTo()
        {
            DepthLabApp app = Object.FindAnyObjectByType<DepthLabApp>(FindObjectsInactive.Include);
            if (app == null || app.homePage == null || app.creditsPage == null)
                throw new InvalidOperationException("DepthLabApp with home and credits pages not found.");

            Transform home = app.homePage.transform;
            string button = "kept";
            DepthLabLanguageButton language = home.GetComponentInChildren<DepthLabLanguageButton>(true);
            if (language == null)
            {
                DepthLabCommand exit = MenuButton(home, LabAction.Exit);
                GameObject clone = Object.Instantiate(exit.gameObject, home);
                clone.name = "LANGUAGE";
                clone.transform.SetSiblingIndex(exit.transform.GetSiblingIndex() + 1);
                clone.GetComponent<DepthLabCommand>().action = LabAction.Language;
                clone.GetComponent<DepthLabButton>().tooltip = "";
                TMP_Text label = clone.GetComponentInChildren<TMP_Text>(true);
                label.text = DepthLabLanguageButton.Text(GameLanguage.English);
                language = clone.AddComponent<DepthLabLanguageButton>();
                language.label = label;
                button = "added";
            }
            // Right column, under the fourth chapter card (the middle column is full down to CONTINUE, and the
            // footer hint runs along the bottom), same width as the cards.
            var card = (RectTransform)home.GetComponentsInChildren<DepthLabCommand>(true)
                .First(c => c.action == LabAction.Detail && c.argument == 3 && c.transform.parent == home).transform;
            const float height = 50f;
            float x = card.anchoredPosition.x, y = -card.anchoredPosition.y + card.sizeDelta.y + 16f;
            float width = card.sizeDelta.x;
            var languageRect = (RectTransform)language.transform;
            Place(languageRect, x, y, width, height);
            if (language.label != null)
            {
                Place(language.label.rectTransform, 26, 0, width - 52, height);
                language.label.alignment = TextAlignmentOptions.MidlineLeft;
                language.label.fontSize = 22;
            }
            foreach (Transform part in languageRect)
                if (part.name == "Interaction halo") Place((RectTransform)part, -4, -4, width + 8, height + 8);
                else if (part.name == "Button face") Place((RectTransform)part, 0, 0, width, height);

            Canvas canvas = language.GetComponentInParent<Canvas>(true);
            var canvasRect = (RectTransform)canvas.transform;
            bool inside = Contains(canvasRect, languageRect);
            Rect whole = WorldRect(canvasRect);
            // Everything visible on the menu canvas except full-panel backdrops and the button's own parts.
            List<string> overlaps = canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(false)
                .Where(g => g.enabled && !g.transform.IsChildOf(languageRect))
                .Where(g => { Rect r = WorldRect(g.rectTransform); return r.width * r.height < whole.width * whole.height * .5f; })
                .Where(g => Overlaps(g.rectTransform, languageRect)).Select(g => g.name).ToList();

            int labels = 0;
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
                foreach ((string from, string to) in MenuLabels)
                    if (text.text == from.Replace("\\n", "\n"))
                    {
                        text.text = to.Replace("\\n", "\n");
                        EditorUtility.SetDirty(text);
                        labels++;
                    }

            int creditsUpdated = 0;
            foreach (TMP_Text text in app.creditsPage.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!text.text.Contains(OldCreditsTail)) continue;
                text.text = text.text.Replace(OldCreditsTail, NewCreditsTail);
                EditorUtility.SetDirty(text);
                creditsUpdated++;
            }
            return $"language button {button} at ({x:0}, {y:0}, {width:0} x {height:0}) (inside canvas {inside}, " +
                   $"overlaps [{string.Join(", ", overlaps)}]); menu labels updated {labels}; credits texts updated {creditsUpdated}";
        }

        private static DepthLabCommand MenuButton(Transform home, LabAction action)
        {
            DepthLabCommand command = home.GetComponentsInChildren<DepthLabCommand>(true)
                .FirstOrDefault(c => c.action == action && c.transform.parent == home);
            if (command == null) throw new InvalidOperationException("Main menu button not found: " + action);
            return command;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            EditorUtility.SetDirty(rect);
        }

        private static Rect WorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static bool Overlaps(RectTransform a, RectTransform b)
        {
            Rect ra = WorldRect(a), rb = WorldRect(b);
            return ra.width > 0 && ra.height > 0 && ra.Overlaps(rb);
        }

        private static bool Contains(RectTransform outer, RectTransform inner)
        {
            Rect ro = WorldRect(outer), ri = WorldRect(inner);
            return ro.Contains(ri.min) && ro.Contains(ri.max);
        }
    }
}
