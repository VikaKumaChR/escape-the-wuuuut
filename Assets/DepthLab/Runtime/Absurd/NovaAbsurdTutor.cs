using DistortedSpace.Localization;
using TMPro;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Drives the existing Nova model with annex cues in the absurd or neutral tone. Nova lazily follows beside the
    /// player instead of moving the camera, so guidance never adds visual-vestibular conflict.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NovaAbsurdTutor : MonoBehaviour
    {
        public const float MinDwellSeconds = 3f;
        public const float PageSeconds = 9f;

        public AbsurdAnnex annex;
        public DepthLabNova nova;
        public Canvas speechCanvas;
        public TMP_Text speechText;
        public UnityEngine.UI.Button hintButton, talkButton;
        public float followDistance = 1.6f;
        [Tooltip("Degrees to the right of the player's heading where Nova waits.")]
        public float followAngle = 35f;
        [Tooltip("Guide root height above the floor (the robot model hangs below it).")]
        public float hoverHeight = 1.3f;

        private readonly AbsurdCue[] queue = new AbsurdCue[4];
        private int queueCount;
        private bool interruptPending, hasLast, absurdTone = true, initialized, validated, valid, moving;
        private AbsurdCue last;
        private float lastPresented, pageSeconds;
        private string displayedSpeech;
        private uint displayedVersion;

        /// <summary>False when the Nova wiring is broken; the annex then skips speech but still arms its tasks.</summary>
        public bool Ready => Validate();

        public void Restart(bool absurd)
        {
            absurdTone = absurd;
            queueCount = 0;
            interruptPending = hasLast = initialized = moving = false;
            displayedSpeech = null;
            SnapToSpawn();
        }

        public void Say(AbsurdCue cue, bool interrupt = true)
        {
            if (interrupt)
            {
                // An interruption drops pending chatter but never a queued cue that arms a task.
                int kept = 0;
                for (int i = 0; i < queueCount; i++)
                    if (ArmsTask(queue[i]) && queue[i] != cue) queue[kept++] = queue[i];
                queueCount = Mathf.Min(kept, queue.Length - 1);
                for (int i = queueCount; i > 0; i--) queue[i] = queue[i - 1];
                queue[0] = cue;
                queueCount++;
                interruptPending = true;
                return;
            }
            if (queueCount == queue.Length)
            {
                int drop = 0;
                while (drop < queueCount - 1 && ArmsTask(queue[drop])) drop++;
                for (int i = drop + 1; i < queueCount; i++) queue[i - 1] = queue[i];
                queueCount--;
            }
            queue[queueCount++] = cue;
        }

        private static bool ArmsTask(AbsurdCue cue)
        {
            return cue == AbsurdCue.RoomA || cue == AbsurdCue.PointingPrompt || cue == AbsurdCue.ProbeQuestion;
        }

        /// <summary>Talk button: repeats the last line.</summary>
        public void Talk()
        {
            if (!CanAct) return;
            if (!hasLast)
            {
                annex.RequestHint();
                return;
            }
            annex.Log(new AbsurdEvent("repeat", AbsurdLines.Id(last)));
            Say(last);
        }

        /// <summary>Hint button: the stage's instruction line (logged as a hint).</summary>
        public void Hint()
        {
            if (CanAct) annex.RequestHint();
        }

        private bool CanAct => Ready && annex.Active && !annex.App.IsPaused;

        private void OnEnable()
        {
            Loc.LanguageChanged += Relocalize;
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= Relocalize;
            SetButtons(false);
            if (nova != null && nova.externallyDriven) nova.SetExternalPaused(true);
            if (speechCanvas != null) speechCanvas.enabled = false;
        }

        private void LateUpdate()
        {
            if (!Validate()) return;
            DepthLabApp app = annex.App;
            bool active = annex.Active && !app.IsPaused;
            speechCanvas.enabled = active;
            SetButtons(active);
            nova.SetExternalPaused(!active);
            if (!active) return;

            float delta = Time.unscaledDeltaTime;
            if (!initialized)
            {
                initialized = true;
                nova.ResetExternalPresentation();
                nova.SetExternalPaused(false);
            }
            Follow(app, delta);
            FacePlayer(app, delta);
            if (queueCount > 0 && (interruptPending || !hasLast || Time.unscaledTime - lastPresented >= MinDwellSeconds))
                Present(Dequeue());
            nova.TickExternal(delta);
            UpdateSpeechPages(delta);
        }

        private AbsurdCue Dequeue()
        {
            AbsurdCue cue = queue[0];
            for (int i = 1; i < queueCount; i++) queue[i - 1] = queue[i];
            queueCount--;
            interruptPending = false;
            return cue;
        }

        private void Present(AbsurdCue cue)
        {
            last = cue;
            hasLast = true;
            lastPresented = Time.unscaledTime;
            nova.PresentExternal(Loc.T(AbsurdLines.Key(cue, absurdTone)), AbsurdLines.Emotion(cue),
                cue == AbsurdCue.LobbyIntro);
            annex.OnCuePresented(cue);
        }

        private void Relocalize()
        {
            if (hasLast && speechText != null && nova != null && nova.ExternalPresentationActive)
                speechText.text = Loc.T(AbsurdLines.Key(last, absurdTone));
        }

        /// <summary>Lazy follow: Nova only relocates when she drifts out of a comfortable band beside the player.</summary>
        private void Follow(DepthLabApp app, float delta)
        {
            Transform head = app.Head;
            Vector3 eye = head.position;
            Vector3 forward = head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) return;
            forward.Normalize();
            bool besideOnly = annex.Stage == AbsurdStage.Ducks;
            float angle = besideOnly ? 80f : followAngle;
            Vector3 desired = annex.ClampToZone(eye + Quaternion.AngleAxis(angle, Vector3.up) * forward * followDistance, .45f);
            desired.y = annex.transform.position.y + hoverHeight;

            Vector3 offset = transform.position - eye;
            offset.y = 0f;
            float distance = offset.magnitude;
            float bearing = distance > 1e-3f ? Vector3.Angle(forward, offset) : 180f;
            if (!moving && (bearing > followAngle + 40f || distance < 1f || distance > 3f || besideOnly && bearing < 50f))
                moving = true;
            if (!moving) return;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-2.5f * delta));
            Vector3 remaining = transform.position - desired;
            remaining.y = 0f;
            if (remaining.sqrMagnitude < .0025f) moving = false;
        }

        private void FacePlayer(DepthLabApp app, float delta)
        {
            Vector3 direction = app.Head.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < .0001f) return;
            float yaw = Quaternion.LookRotation(-direction, Vector3.up).eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f,
                Mathf.LerpAngle(transform.eulerAngles.y, yaw, 1f - Mathf.Exp(-4f * delta)), 0f);
        }

        private void SnapToSpawn()
        {
            if (annex == null) return;
            Vector3 spawn = annex.transform.TransformPoint(AbsurdLayout.Spawn);
            transform.position = annex.transform.TransformPoint(AbsurdLayout.Spawn + new Vector3(1.1f, hoverHeight, 1.3f));
            Vector3 direction = spawn - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(-direction, Vector3.up);
        }

        private void UpdateSpeechPages(float delta)
        {
            if (displayedSpeech != speechText.text || displayedVersion != nova.ExternalPresentationVersion)
            {
                displayedSpeech = speechText.text;
                displayedVersion = nova.ExternalPresentationVersion;
                speechText.pageToDisplay = 1;
                speechText.ForceMeshUpdate();
                pageSeconds = 0f;
            }
            pageSeconds += delta;
            if (pageSeconds < PageSeconds || speechText.pageToDisplay >= speechText.textInfo.pageCount) return;
            speechText.pageToDisplay++;
            pageSeconds = 0f;
        }

        private void SetButtons(bool available)
        {
            if (hintButton != null) hintButton.interactable = available;
            if (talkButton != null) talkButton.interactable = available;
        }

        private bool Validate()
        {
            if (validated) return valid;
            validated = true;
            DepthLabApp app = annex != null ? annex.App : null;
            string error = null;
            if (annex == null || app == null || nova == null || speechCanvas == null || speechText == null)
                error = "Assign annex, nova, speechCanvas and speechText.";
            else if (app.headCamera == null)
                error = "DepthLabApp.headCamera is required.";
            else if (!nova.externallyDriven || !ReferenceEquals(nova.app, app))
                error = "Nova must be externallyDriven and reference the same DepthLabApp.";
            else if (nova.dialogueCanvas != speechCanvas || nova.subtitle != speechText)
                error = "Nova.dialogueCanvas/subtitle must be this tutor's speech UI.";
            else if (!nova.ValidateExternalConfiguration(out string novaError))
                error = novaError;
            valid = error == null;
            if (valid) speechCanvas.worldCamera = app.headCamera;
            else Debug.LogError("NovaAbsurdTutor configuration error: " + error, this);
            return valid;
        }
    }
}
