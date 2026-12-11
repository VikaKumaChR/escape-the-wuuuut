using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using DistortedSpace.Localization;

namespace DepthLab
{
    public class ParallaxForestChapter : LabChapter
    {
        public Transform[] safePlatforms;
        public GameObject[] hiddenPlatformVisuals;
        public Button[] safeButtons;
        public TMP_Text discoveryLabel;
        public float revealSpan = 0.22f;

        private int steps;
        private bool discovered;
        private bool paused;
        private bool hasCheckpoint;
        private Vector3 checkpoint;
        private bool hasHeadSample;
        private Transform sampledHead;
        private Transform sampledRoot;
        private float previousHeadX;
        private float inspectionX;
        private float minimumX;
        private float maximumX;
        private Vector3 previousRootPosition;
        private Quaternion previousRootRotation;
        private Vector3 previousRootScale;
        private Transform inspectionHead;
        private Transform inspectionRoot;
        private float inspectionRestX;
        private float inspectionTargetX;
        private bool desktopInspection;
        // VR: the LOOK buttons slide the rig sideways (an assisted lean); only this slide counts, never stick motion.
        private bool assistedLean;
        private Transform assistRoot;
        private Vector3 assistRight;
        private float assistOffset;
        private float assistTarget;

        public bool PathDiscovered => discovered;
        public override string Objective => PuzzleSolved ? Loc.T("走进亮起的出口，前往下一关。") :
            discovered ? Loc.F("点击亮起的 {0:00} 号平台，前往下一个落脚点。", steps + 1) :
            XRSettings.isDeviceActive ? Loc.T("保持原地，左右侧倾头部，或依次按「向左观察」「向右观察」，让隐藏平台显形。") :
                Loc.T("先点「向左观察」，再点「向右观察」，让隐藏平台显形。");
        public override string Hint => discovered
            ? Loc.T("2. 按顺序选择四个安全平台；选错会返回最近的检查点。\n3. 全部通过后，步行穿过已开启的出口。")
            : Loc.T("1. 桌面：点击“向左观察”并等视角停稳，再点“向右观察”并等视角停稳。\nVR（启用 XR 后）：保持原地，左右侧倾头部；或依次按两个观察按钮，视角会轻轻侧移。摇杆移动、转向、传送不计入观察距离。");
        public override int Progress => steps;
        public override int Goal => 4;
        protected override bool PuzzleSolved => steps == Goal;

        public override void Begin()
        {
            RestoreDesktopView();
            assistedLean = false;
            assistOffset = assistTarget = 0f;
            steps = 0;
            discovered = false;
            paused = false;
            hasHeadSample = false;
            sampledHead = null;
            sampledRoot = null;
            inspectionX = 0f;
            minimumX = 0f;
            maximumX = 0f;

            var app = DepthLabApp.Instance;
            Transform start = spawnPoint != null ? spawnPoint : app != null ? app.PlayerRoot : null;
            hasCheckpoint = start != null;
            checkpoint = hasCheckpoint ? start.position : Vector3.zero;
            SetPlatformVisibility(false);
            ResetExit();
            RefreshStatus();
            RefreshControls();
        }

        protected override void Update()
        {
            base.Update();
            if (!CanInteract || paused)
            {
                hasHeadSample = false;
                RefreshControls();
                return;
            }

            UpdateDesktopInspection();
            UpdateAssistedLean();
            if (!discovered)
                TrackInspection();
            RefreshControls();
        }

        public override void SetPaused(bool value)
        {
            paused = value;
            hasHeadSample = false;
            base.SetPaused(value);
            RefreshControls();
        }

        public void StepOne() => Step(0);
        public void StepTwo() => Step(1);
        public void StepThree() => Step(2);
        public void StepFour() => Step(3);
        public void LookLeft() => SetDesktopInspection(-.15f);
        public void LookRight() => SetDesktopInspection(.15f);

        private void SetDesktopInspection(float offset)
        {
            if (!CanInteract || paused || discovered) return;
            var app = DepthLabApp.Instance;
            if (app.Head == null || app.PlayerRoot == null) return;
            if (XRSettings.isDeviceActive)
            {
                // Quest: the buttons used to do nothing here (only real head leaning counted). They now slide the
                // rig 15 cm to the side of the view, slowly, which shows the same motion parallax.
                if (!assistedLean || assistRoot != app.PlayerRoot)
                {
                    assistRoot = app.PlayerRoot;
                    assistRight = Vector3.ProjectOnPlane(app.Head.right, Vector3.up).normalized;
                    if (assistRight.sqrMagnitude < .5f) assistRight = assistRoot.right;
                    assistOffset = 0f;
                    assistedLean = true;
                }
                assistTarget = offset;
                return;
            }
            if (!desktopInspection)
            {
                inspectionHead = app.Head;
                inspectionRoot = app.PlayerRoot;
                inspectionRestX = inspectionRoot.InverseTransformPoint(inspectionHead.position).x;
                desktopInspection = true;
            }
            inspectionTargetX = inspectionRestX + offset;
        }

        /// <summary>Moves the VR rig toward the assisted-lean target at 0.45 m/s (no rotation, no camera jumps).</summary>
        private void UpdateAssistedLean()
        {
            if (!assistedLean || assistRoot == null) return;
            if (!XRSettings.isDeviceActive)
            {
                assistedLean = false;
                return;
            }
            float next = Mathf.MoveTowards(assistOffset, assistTarget, .45f * Time.deltaTime);
            if (Mathf.Approximately(next, assistOffset)) return;
            var app = DepthLabApp.Instance;
            CharacterController motor = app != null && app.input != null ? app.input.motor : null;
            bool restore = motor != null && motor.enabled;
            if (restore) motor.enabled = false;
            assistRoot.position += assistRight * (next - assistOffset);
            if (restore) motor.enabled = true;
            assistOffset = next;
        }

        private void UpdateDesktopInspection()
        {
            if (!desktopInspection || inspectionHead == null || inspectionRoot == null) return;
            if (XRSettings.isDeviceActive)
            {
                desktopInspection = false;
                return;
            }
            Vector3 position = inspectionRoot.InverseTransformPoint(inspectionHead.position);
            position.x = Mathf.MoveTowards(position.x, inspectionTargetX, .45f * Time.deltaTime);
            inspectionHead.position = inspectionRoot.TransformPoint(position);
        }

        private void OnDisable() => RestoreDesktopView();

        private void RestoreDesktopView()
        {
            if (desktopInspection && !XRSettings.isDeviceActive && inspectionHead != null && inspectionRoot != null)
            {
                Vector3 position = inspectionRoot.InverseTransformPoint(inspectionHead.position);
                position.x = inspectionRestX;
                inspectionHead.position = inspectionRoot.TransformPoint(position);
            }
            desktopInspection = false;
        }

        public void WrongPlatform()
        {
            if (!CanInteract || paused || PuzzleSolved)
                return;

            Mistake();
            if (hasCheckpoint)
                DepthLabApp.Instance.TeleportTo(checkpoint);
            hasHeadSample = false;
            RefreshStatus();
            RefreshControls();
        }

        private void Step(int index)
        {
            if (!CanInteract || paused || !discovered || PuzzleSolved)
                return;
            if (index != steps)
            {
                WrongPlatform();
                return;
            }
            if (safePlatforms == null || index >= safePlatforms.Length || safePlatforms[index] == null)
                return;

            checkpoint = safePlatforms[index].position;
            hasCheckpoint = true;
            DepthLabApp.Instance.TeleportTo(checkpoint);
            hasHeadSample = false;
            steps++;
            RefreshStatus();
            RefreshControls();
        }

        private void TrackInspection()
        {
            var app = DepthLabApp.Instance;
            Transform head = app.Head;
            Transform root = app.PlayerRoot;
            if (head == null || root == null)
            {
                hasHeadSample = false;
                return;
            }

            float headX = root.InverseTransformPoint(head.position).x;
            bool rigMoved = !hasHeadSample || sampledHead != head || sampledRoot != root ||
                (root.position - previousRootPosition).sqrMagnitude > 0.00000001f ||
                Quaternion.Angle(root.rotation, previousRootRotation) > 0.001f ||
                (root.lossyScale - previousRootScale).sqrMagnitude > 0.00000001f;

            // Stitch only stationary-rig samples; rig motion must never create inspection distance (the one exception
            // is the VR assisted lean, which counts its own slide, not wherever the rig went).
            if (!rigMoved) inspectionX += headX - previousHeadX;
            float effective = inspectionX + (assistedLean ? assistOffset : 0f);
            minimumX = Mathf.Min(minimumX, effective);
            maximumX = Mathf.Max(maximumX, effective);

            previousHeadX = headX;
            previousRootPosition = root.position;
            previousRootRotation = root.rotation;
            previousRootScale = root.lossyScale;
            sampledHead = head;
            sampledRoot = root;
            hasHeadSample = true;

            if (maximumX - minimumX < Mathf.Max(0.01f, revealSpan))
                return;

            discovered = true;
            SetPlatformVisibility(true);
            app.ReportTutorialAction("parallax");
            RefreshStatus();
        }

        private void SetPlatformVisibility(bool visible)
        {
            if (hiddenPlatformVisuals == null)
                return;
            foreach (GameObject visual in hiddenPlatformVisuals)
                if (visual != null)
                    visual.SetActive(visible);
        }

        private void RefreshControls()
        {
            if (safeButtons != null)
            {
                for (int i = 0; i < safeButtons.Length; i++)
                {
                    Button button = safeButtons[i];
                    if (button == null)
                        continue;
                    button.gameObject.SetActive(discovered && i == steps && i < Goal);
                    button.interactable = CanInteract && !paused && discovered && i == steps &&
                        i < Goal && safePlatforms != null && i < safePlatforms.Length && safePlatforms[i] != null;
                }
            }

            if (discoveryLabel != null)
                discoveryLabel.text = discovered
                    ? PuzzleSolved ? Loc.T("3. 路径已通过，请步行穿过已开启的出口。") : Loc.T("2. 路径已发现，请依次选择四个安全平台。")
                    : maximumX - minimumX < revealSpan * .45f
                        ? Loc.T("先点向左观察，等视角停稳")
                        : Loc.T("再点向右观察，平台就会显形");
        }
    }
}
