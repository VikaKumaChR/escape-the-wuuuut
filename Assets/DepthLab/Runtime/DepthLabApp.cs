using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.UI;
using DistortedSpace.Localization;

namespace DepthLab
{
    [DefaultExecutionOrder(-100)]
    public sealed class DepthLabApp : MonoBehaviour
    {
        public static DepthLabApp Instance { get; private set; }
        public Camera headCamera;
        public Transform playerRoot;
        public GameObject menuSpace;
        public Transform menuCanvas;
        public GameObject homePage, chapterPage, detailPage, settingsPage, creditsPage;
        public GameObject pausePage, resultPage, finalPage, modalPage, tutorialPage;
        public GameObject hud, tutorialProps;
        public DepthLabChapter[] chapters;
        public DepthLabSettings settings;
        public DepthLabSettingsView settingsView;
        public DepthLabInput input;
        public DepthLabTutorial tutorial;
        public XRUIInputModule uiModule;
        public TMP_Text tooltipText, detailTitle, detailBody, detailStatus, hudText, hintText;
        public TMP_Text resultTitle, resultBody, modalText, tutorialText, finalTotals;
        public TMP_Text[] chapterStatuses, homeStatuses, finalCards;
        public UnityEngine.UI.Button playSelectedButton, tutorialNextButton, nextChapterButton;
        public AudioSource effectsAudio, musicAudio;
        public AudioClip hoverSound, confirmSound;
        [Tooltip("Played once when a lab or the annex is cleared.")]
        public AudioClip successSound;
        public Transform[] previews;
        public bool showChapterPreviews = true;
        public DepthLabHolographicGraphic detailIllustration;

        public Transform Head => headCamera.transform;
        public Transform PlayerRoot => playerRoot;
        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsTutorial { get; private set; }
        public int ActiveChapter { get; private set; } = -1;
        public IDepthLabActivity ActiveActivity { get; private set; }
        public bool IsFreeRoam => ActiveActivity != null && (!(ActiveActivity is Object unityObject) || unityObject != null);
        public float ElapsedSeconds { get; private set; }
        public int Mistakes { get; private set; }
        public int Hints { get; private set; }
        public int Retries { get; private set; }
        public int PredictedStars => ActiveChapter < 0 ? 3 : DepthLabProgress.CalculateStars(ElapsedSeconds, Mistakes, Hints, Retries,
            chapters[ActiveChapter].threeStarSeconds, chapters[ActiveChapter].twoStarSeconds,
            chapters[ActiveChapter].threeStarMistakes, chapters[ActiveChapter].twoStarMistakes);

        private int selectedChapter;
        private bool settingsFromPause;
        private int displayedSecond = -1, displayedProgress = -1;
        private LabAction modalAction;
        private GameObject modalReturn;
        private GameObject visiblePage;
        private bool lastXR;
        private ChapterRecord lastRun;

        private void Awake()
        {
            Instance = this;
            foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
                canvas.worldCamera = headCamera;
            settings.Load();
            ApplyAudio();
            tutorial.Changed += RefreshTutorial;
            tutorial.Finished += TutorialFinished;
            Loc.LanguageChanged += RelocalizeDynamicText;
        }
        private void Start() { ShowMenu(); }
        private void OnDestroy()
        {
            tutorial.Changed -= RefreshTutorial;
            tutorial.Finished -= TutorialFinished;
            Loc.LanguageChanged -= RelocalizeDynamicText;
            if (Instance == this) Instance = null;
        }

        // Text built from numbers is not a fixed string-table entry, so rebuild it when the language changes.
        private void RelocalizeDynamicText()
        {
            if (chapterStatuses != null && homeStatuses != null) RefreshProgress();
            if (IsTutorial && tutorial != null && tutorialText != null && tutorialNextButton != null) RefreshTutorial();
            if (IsPlaying && hudText != null && ActiveChapter >= 0 && ActiveChapter < chapters.Length) RefreshHud();
            if (visiblePage == null) return;
            if (visiblePage == detailPage) WriteDetailTexts(selectedChapter);
            else if (visiblePage == resultPage) WriteResultTexts();
            else if (visiblePage == finalPage) WriteFinalTexts();
        }
        private void Update()
        {
            bool xr = DepthLabInput.IsXRActive;
            if (uiModule != null && (xr != lastXR || uiModule.enableMouseInput != !xr))
            {
                uiModule.enableXRInput = true;
                uiModule.enableMouseInput = !xr;
                lastXR = xr;
            }
            input.MovementEnabled = (IsPlaying || IsTutorial || IsFreeRoam) && !IsPaused;
            if (!IsPlaying || IsPaused) return;
            ElapsedSeconds += Time.unscaledDeltaTime;
            int progress = chapters[ActiveChapter].Progress;
            if (displayedSecond != (int)ElapsedSeconds || displayedProgress != progress)
            {
                displayedSecond = (int)ElapsedSeconds;
                displayedProgress = progress;
                RefreshHud();
            }
        }

        public void Execute(LabAction action, int argument = 0)
        {
            switch (action)
            {
                case LabAction.Start:
                    StartChapter(0);
                    break;
                case LabAction.Continue:
                    int next = 0;
                    while (next < 3 && DepthLabProgress.Read(next).completed) next++;
                    StartChapter(next);
                    break;
                case LabAction.Chapters: ShowChapterSelect(); break;
                case LabAction.Detail: ShowDetail(argument); break;
                case LabAction.PlaySelected: StartChapter(selectedChapter); break;
                case LabAction.Menu: ShowMenu(); break;
                case LabAction.Tutorial: StartTutorial(); break;
                case LabAction.TutorialNext: if (IsTutorial) tutorial.Next(); break;
                case LabAction.TutorialSkip: tutorial.Skip(); break;
                case LabAction.Settings: ShowSettings(); break;
                case LabAction.SettingsBack:
                    if (settingsFromPause) ShowPage(pausePage); else ShowMenu();
                    break;
                case LabAction.Credits: ShowPage(creditsPage); break;
                case LabAction.Exit: ShowModal(LabAction.ConfirmExit, Loc.T("离开实验室？\n已完成的章节成绩已保存。")); break;
                case LabAction.ConfirmExit:
                    if (modalAction != LabAction.ConfirmExit || visiblePage != modalPage) break;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    break;
                case LabAction.CancelModal: ShowPage(modalReturn); break;
                case LabAction.Pause: TogglePause(); break;
                case LabAction.Resume: Resume(); break;
                case LabAction.Hint: ShowHint(); break;
                case LabAction.Replay:
                    if (IsTutorial) StartTutorial();
                    else if (ActiveChapter >= 0) StartChapter(ActiveChapter, true);
                    else if (IsFreeRoam) RestartActivity();
                    break;
                case LabAction.PlayAgain: StartChapter(0); break;
                case LabAction.NextChapter:
                    if (ActiveChapter == 3) ShowFinal(); else StartChapter(ActiveChapter + 1);
                    break;
                case LabAction.ResetProgress:
                    ShowModal(LabAction.ConfirmReset, Loc.T("重置所有章节进度？\n仅清除深度实验室的成绩与解锁记录。\n音频与舒适度设置将保留。")); break;
                case LabAction.ConfirmReset:
                    if (modalAction != LabAction.ConfirmReset || visiblePage != modalPage) break;
                    DepthLabProgress.Reset(); ShowPage(settingsPage); RefreshProgress(); break;
                case LabAction.Defaults: settingsView.Defaults(); break;
                case LabAction.Final: ShowFinal(); break;
                // The headset has no L key: the menu button cycles English → 한국어 → 中文 like L does on desktop.
                case LabAction.Language: Loc.Cycle(); break;
            }
        }

        public void ShowMenu()
        {
            bool enteringHub = visiblePage == null || IsPlaying || IsTutorial || ActiveChapter >= 0 ||
                !menuSpace.activeSelf;
            LeaveGameplay();
            ActiveChapter = -1;
            menuSpace.SetActive(true);
            if (enteringHub)
            {
                TeleportTo(Vector3.zero);
                menuCanvas.SetPositionAndRotation(new Vector3(0, 1.65f, 2.8f), Quaternion.identity);
            }
            RefreshProgress();
            ShowPage(homePage);
        }
        /// <summary>Hands the player to a free-roam activity outside the scored chapters. Pause, retry and menu keep working.</summary>
        public bool BeginActivity(IDepthLabActivity activity, Vector3 spawn)
        {
            if (activity == null || (activity is Object unityObject && unityObject == null) || IsPaused) return false;
            LeaveGameplay();
            ActiveChapter = -1;
            menuSpace.SetActive(false);
            ShowPage(null);
            ActiveActivity = activity;
            TeleportTo(spawn);
            return true;
        }
        private void RestartActivity()
        {
            IDepthLabActivity activity = ActiveActivity;
            IsPaused = false;
            ShowPage(null);
            activity.SetActivityPaused(false);
            activity.RestartActivity();
        }
        private void LeaveGameplay()
        {
            IDepthLabActivity activity = ActiveActivity;
            ActiveActivity = null;
            if (activity != null && (!(activity is Object unityObject) || unityObject != null)) activity.EndActivity();
            input.MovementEnabled = false;
            input.ResetPose();
            foreach (DepthLabChapter chapter in chapters)
            {
                chapter.SetPaused(true);
                chapter.gameObject.SetActive(false);
            }
            IsPlaying = false;
            IsPaused = false;
            IsTutorial = false;
            hud.SetActive(false);
            tutorialProps.SetActive(false);
        }
        public void ShowChapterSelect()
        {
            ShowMenu();
            ShowPage(chapterPage);
        }
        public void ShowDetail(int index)
        {
            if (index < 0 || index >= chapters.Length) return;
            selectedChapter = index;
            WriteDetailTexts(index);
            if (detailIllustration != null)
            {
                detailIllustration.illustration = (DepthLabHolographicGraphic.Illustration)(index + 1);
                detailIllustration.SetVerticesDirty();
            }
            playSelectedButton.interactable = DepthLabProgress.Unlocked(index);
            ShowPage(detailPage);
        }
        private void WriteDetailTexts(int index)
        {
            if (index < 0 || index >= chapters.Length || detailTitle == null || detailBody == null || detailStatus == null) return;
            detailTitle.text = $"{index + 1:00}  /  {Loc.T(DepthLabProgress.Titles[index])}";
            detailBody.text = Loc.F("{0}\n\n{1}\n\n预计用时    {2}\n\n{3}", Loc.T(DepthLabProgress.Concepts[index]), Loc.T(DepthLabProgress.Descriptions[index]), Loc.T(DepthLabProgress.Times[index]), chapters[index].Hint);
            detailStatus.text = DepthLabProgress.Summary(index);
        }
        public void StartChapter(int index, bool replay = false)
        {
            if (index < 0 || index >= chapters.Length || !DepthLabProgress.Unlocked(index)) return;
            int retries = replay && ActiveChapter == index ? Retries + 1 : 0;
            LeaveGameplay();
            ActiveChapter = index;
            Retries = retries;
            Mistakes = Hints = 0;
            ElapsedSeconds = 0;
            displayedSecond = displayedProgress = -1;
            menuSpace.SetActive(false);
            ShowPage(null);
            DepthLabChapter chapter = chapters[index];
            chapter.gameObject.SetActive(true);
            TeleportTo(chapter.spawnPoint.position);
            IsPlaying = true;
            chapter.Begin();
            chapter.SetPaused(false);
            DepthLabProgress.BeginAttempt(index);
            PlaceHud(chapter.spawnPoint.position);
            hud.SetActive(true);
            hintText.text = Loc.T("每次提示增加一次评分惩罚  /  可随时暂停");
            RefreshHud();
        }
        public void TeleportTo(Vector3 position)
        {
            if (ActiveChapter >= 0 && ActiveChapter < chapters.Length &&
                chapters[ActiveChapter] is LabChapter lab && lab.exitDoor != null)
                lab.exitDoor.ResetCrossing();
            if (!DepthLabInput.IsXRActive)
            {
                playerRoot.rotation = Quaternion.identity;
                Head.localRotation = Quaternion.identity;
            }
            Vector3 offset = Head.position - playerRoot.position;
            offset.y = 0;
            CharacterController motor = input.motor;
            bool restoreMotor = motor != null && motor.enabled;
            if (restoreMotor) motor.enabled = false;
            playerRoot.position = position - offset;
            if (restoreMotor) motor.enabled = true;
            Physics.SyncTransforms();
            input.ResetPose();
            if (IsPlaying) PlaceHud(position);
        }
        private void PlaceHud(Vector3 feet)
        {
            hud.transform.SetPositionAndRotation(feet + new Vector3(0, 2.85f, 2.8f), Quaternion.identity);
        }
        public void AddMistake()
        {
            if (!IsPlaying || IsPaused) return;
            Mistakes++;
            RefreshHud();
        }
        public void CompleteChapter()
        {
            if (!TrySaveChapter(out ChapterRecord run)) return;
            lastRun = run;
            WriteResultTexts();
            PlaceModal();
            ShowPage(resultPage);
        }
        private void WriteResultTexts()
        {
            if (lastRun == null || ActiveChapter < 0 || ActiveChapter >= chapters.Length || resultTitle == null || resultBody == null) return;
            resultTitle.text = new string('★', lastRun.stars) + "\n" + Loc.F("第 {0:00} 章已完成", ActiveChapter + 1);
            resultBody.text = Loc.F("{0}\n\n用时  {1}       错误  {2}\n提示  {3}       重试  {4}\n\n{5}\n\n最佳成绩已自动保存。", Loc.T(DepthLabProgress.Titles[ActiveChapter]), DepthLabProgress.TimeLabel(ElapsedSeconds), Mistakes, Hints, Retries, Loc.T(ActiveChapter == 3 ? "已探索全部四个感知实验室" : "下一章已解锁"));
            if (nextChapterButton != null)
                nextChapterButton.GetComponentInChildren<TMP_Text>().text = Loc.T(ActiveChapter == 3 ? "最终总结" : "下一章");
        }

        public void CompleteChapterFromExit(LabChapter source)
        {
            if (source == null || !source.InteractionAllowed || !source.ExitReady ||
                ActiveChapter < 0 || ActiveChapter >= chapters.Length || chapters[ActiveChapter] != source)
                return;
            int next = ActiveChapter + 1;
            if (!TrySaveChapter(out _)) return;
            if (next < chapters.Length) StartChapter(next);
            else ShowFinal();
        }

        private bool TrySaveChapter(out ChapterRecord run)
        {
            run = null;
            if (!IsPlaying || IsPaused || ActiveChapter < 0 || ActiveChapter >= chapters.Length ||
                chapters[ActiveChapter].Progress < chapters[ActiveChapter].Goal) return false;
            run = new ChapterRecord { seconds = ElapsedSeconds, stars = PredictedStars,
                mistakes = Mistakes, hints = Hints, retries = Retries };
            IsPlaying = false;
            DepthLabProgress.Complete(ActiveChapter, run);
            PlaySuccess();
            input.MovementEnabled = false;
            chapters[ActiveChapter].SetPaused(true);
            hud.SetActive(false);
            return true;
        }
        public void TogglePause()
        {
            if (IsPaused) Resume();
            else if (IsPlaying || IsTutorial || IsFreeRoam)
            {
                IsPaused = true;
                input.MovementEnabled = false;
                if (ActiveChapter >= 0) chapters[ActiveChapter].SetPaused(true);
                if (IsFreeRoam) ActiveActivity.SetActivityPaused(true);
                hud.SetActive(false);
                PlaceModal();
                ShowPage(pausePage);
            }
        }
        private void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            if (IsTutorial) ShowPage(tutorialPage);
            else if (IsFreeRoam)
            {
                ActiveActivity.SetActivityPaused(false);
                ShowPage(null);
            }
            else if (ActiveChapter >= 0)
            {
                chapters[ActiveChapter].SetPaused(false);
                ShowPage(null);
                hud.SetActive(true);
            }
            else ShowMenu();
        }
        private void ShowSettings()
        {
            settingsFromPause = IsPlaying || IsTutorial || IsFreeRoam;
            if (settingsFromPause && !IsPaused) TogglePause();
            settingsView.Refresh();
            ShowPage(settingsPage);
        }
        private void ShowHint()
        {
            if (IsTutorial) { ReportTutorialAction("hint"); return; }
            if (!IsPlaying || IsPaused) return;
            Hints++;
            hintText.text = chapters[ActiveChapter].Hint;
            RefreshHud();
        }
        private void RefreshHud()
        {
            DepthLabChapter c = chapters[ActiveChapter];
            hudText.text = Loc.F("实验室 {0:00}   {1}/{2}   |   {3}   |   错误 {4}   |   {5}", ActiveChapter + 1, c.Progress, c.Goal, DepthLabProgress.TimeLabel(ElapsedSeconds), Mistakes, new string('★', PredictedStars)) + "\n" + c.Objective;
        }
        public void ReportTutorialAction(string action) { if (IsTutorial && !IsPaused) tutorial.Observe(action); }
        private void StartTutorial()
        {
            ShowMenu();
            IsTutorial = true;
            tutorialProps.SetActive(true);
            ShowPage(tutorialPage);
            tutorial.Begin();
        }
        private void RefreshTutorial()
        {
            tutorialText.text = Loc.F("操作练习  {0:00} / 07", tutorial.Step + 1) + "\n\n" + tutorial.Instruction + "\n\n" + Loc.T(tutorial.Ready ? "已检测到操作  /  可点击下一步" : "请完成操作后继续");
            tutorialNextButton.interactable = tutorial.Ready;
        }
        private void TutorialFinished() { ShowMenu(); }
        private void RefreshProgress()
        {
            for (int i = 0; i < 4; i++)
            {
                chapterStatuses[i].text = DepthLabProgress.Summary(i);
                homeStatuses[i].text = DepthLabProgress.Read(i).completed
                    ? Loc.F("已完成   {0}", new string('★', DepthLabProgress.Read(i).stars))
                    : Loc.T(DepthLabProgress.Unlocked(i) ? "可以探索" : "未解锁");
            }
        }
        private void ShowFinal()
        {
            ShowMenu();
            WriteFinalTexts();
            ShowPage(finalPage);
        }
        private void WriteFinalTexts()
        {
            if (finalCards == null || finalTotals == null) return;
            int stars = 0, completed = 0;
            float seconds = 0;
            for (int i = 0; i < 4; i++)
            {
                ChapterRecord r = DepthLabProgress.Read(i);
                if (r.completed) { completed++; stars += r.stars; seconds += r.seconds; }
                finalCards[i].text = $"{i + 1:00}  {Loc.T(DepthLabProgress.Titles[i])}\n{DepthLabProgress.Summary(i)}";
            }
            finalTotals.text = Loc.T(completed == 4 ? "深度探索者" : "探索进行中") + "\n" + Loc.F("实验室 {0}/4    星级 {1}/12    最佳成绩总用时 {2}", completed, stars, DepthLabProgress.TimeLabel(seconds));
        }
        private void ShowModal(LabAction confirm, string text)
        {
            modalReturn = visiblePage;
            modalAction = confirm;
            modalText.text = text;
            foreach (DepthLabCommand command in modalPage.GetComponentsInChildren<DepthLabCommand>(true))
                if (command.action == LabAction.ConfirmReset || command.action == LabAction.ConfirmExit)
                    command.action = confirm;
            ShowPage(modalPage);
        }
        private void ShowPage(GameObject page)
        {
            foreach (GameObject p in new[] { homePage, chapterPage, detailPage, settingsPage, creditsPage,
                pausePage, resultPage, finalPage, modalPage, tutorialPage }) p.SetActive(p == page);
            visiblePage = page;
            menuCanvas.gameObject.SetActive(page != null);
            if (previews != null) for (int i = 0; i < previews.Length; i++)
            {
                Transform preview = previews[i];
                preview.gameObject.SetActive(showChapterPreviews &&
                    (page == homePage || page == chapterPage || (page == detailPage && i == selectedChapter)));
                float x = 1140, y = 291 + i * 166;
                if (page == chapterPage) { x = 685 + i % 2 * 770; y = 360 + i / 2 * 260; }
                if (page == detailPage) { x = 1400; y = 500; }
                preview.localPosition = new Vector3(x - 800, 520 - y, -80);
                preview.localScale = Vector3.one * (page == detailPage ? 2 : page == homePage ? .48f : 1);
            }
            SetTooltip("");
        }
        private void PlaceModal()
        {
            Vector3 forward = Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.forward;
            menuCanvas.SetPositionAndRotation(Head.position + forward * 2.8f, Quaternion.LookRotation(forward));
        }
        public void SetTooltip(string text) { tooltipText.text = Loc.T(text); }
        /// <summary>The clear jingle (labs and the annex). Plain 2D one-shot on the effects source.</summary>
        public void PlaySuccess()
        {
            if (effectsAudio != null && successSound != null) effectsAudio.PlayOneShot(successSound, settings.sfx);
        }
        public void PlaySound(bool confirm)
        {
            if (effectsAudio != null) effectsAudio.PlayOneShot(confirm ? confirmSound : hoverSound, settings.sfx);
        }
        public void ApplyAudio()
        {
            if (musicAudio != null) musicAudio.volume = settings.music;
        }
    }
}
