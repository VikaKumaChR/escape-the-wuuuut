using System.Collections.Generic;
using DepthLab.Pixel;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The post-lab absurd annex, run as a free-roam DepthLab activity. Owns the session CSV and the stage machine:
    /// plate (forced perspective) → fishing → size socket → duck size judgement → impossible-room walk →
    /// pointing (spatial updating) → finale (fish the fuse tank, blow the breach) → escape. Puzzles report back
    /// through the On* hooks. Instructions appear on fixed wall terminals (AbsurdSignage), never on the head.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    public sealed class AbsurdAnnex : MonoBehaviour, IDepthLabActivity
    {
        public const string KeyId = "key";
        public const string CrateId = "crate";
        public const float DoneDelay = 6f;
        public const float LookBackSeconds = 6f;
        public const float FinaleTankRespawn = 4f;

        public DepthLabApp app;
        [Tooltip("Flat ambient while the annex runs (the dark Minecraft pack needs fill light); restored on exit.")]
        public Color ambientLight = new Color(.42f, .44f, .48f);
        public AbsurdInteraction interaction;
        public NovaAbsurdTutor tutor;
        public AbsurdDoor hallDoor;
        public AbsurdDoor corridorDoor;
        public FishingRod rod;
        public DuckLineup ducks;
        public ImpossibleRoom room;
        public PointingTask pointing;
        public ProbeQuestion probe;
        [Tooltip("Wall terminals for the instructions; when set, the old following tutor is not used.")]
        public AbsurdSignage signage;
        public AbsurdFinale finale;
        public AbsurdRifle rifle;
        [Tooltip("Rod rack in the quiz room: the rod is put there when the finale starts (PROB19).")]
        public Transform finaleRodRack;

        private readonly List<IAbsurdResettable> resettables = new List<IAbsurdResettable>(32);
        private readonly List<IAbsurdFreezable> freezables = new List<IAbsurdFreezable>(16);
        private AbsurdSfx sfx;
        private Color savedAmbient;
        private bool ambientSaved;
        private bool hallEntered, roomAEntered, roomBEntered, crateCued, lookBackSent;
        private float p2Seconds, doneTimer;

        public DepthLabApp App => app != null ? app : DepthLabApp.Instance;
        public bool Active => isActiveAndEnabled && App != null && ReferenceEquals(App.ActiveActivity, this);
        public bool Paused { get; private set; }
        public AbsurdZone Zone { get; private set; } = AbsurdZone.Lobby;
        public AbsurdStage Stage { get; private set; }
        public AbsurdTelemetry Telemetry { get; } = new AbsurdTelemetry();

        public AbsurdSfx Sfx
        {
            get
            {
                if (sfx == null && App != null) sfx = new AbsurdSfx(transform, App);
                return sfx;
            }
        }

        /// <summary>Called by the hub portal. Returns false while locked, paused or already running.</summary>
        public bool Enter()
        {
            DepthLabApp owner = App;
            if (owner == null || Active || owner.IsPaused) return false;
            AbsurdConditions.ApplyLaunchOptions();
            if (!AbsurdConditions.IsUnlocked) return false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            PixelTextureSwitch.ApplyAll(AbsurdConditions.PixelTextures);
            gameObject.SetActive(true);
            if (!owner.BeginActivity(this, transform.TransformPoint(AbsurdLayout.Spawn)))
            {
                gameObject.SetActive(false);
                return false;
            }
            StartSession();
            return true;
        }

        public void SetActivityPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            if (paused && interaction != null) interaction.CancelAll();
            GetComponentsInChildren(true, freezables);
            foreach (IAbsurdFreezable freezable in freezables) freezable.SetFrozen(paused);
            freezables.Clear();
            if (paused && sfx != null) sfx.StopAll();
            Log(new AbsurdEvent(paused ? "pause" : "resume"));
        }

        public void RestartActivity()
        {
            Log(new AbsurdEvent("restart", AbsurdLines.StageId(Stage)));
            ResetAll();
            ResetStage();
            DepthLabApp owner = App;
            if (owner != null) owner.TeleportTo(transform.TransformPoint(AbsurdLayout.Spawn));
            if (tutor != null && signage == null) tutor.Restart(AbsurdConditions.AbsurdTone);
            Cue(AbsurdCue.LobbyIntro);
        }

        public void EndActivity()
        {
            Log(new AbsurdEvent("session_end", AbsurdLines.StageId(Stage))
            {
                response = Stage == AbsurdStage.Done ? "completed" : "left"
            });
            Telemetry.End();
            ResetAll();
            ResetStage();
            SetAmbient(false);
            gameObject.SetActive(false);
        }

        public void Log(in AbsurdEvent e)
        {
            Telemetry.Log(e);
        }

        /// <summary>
        /// Shows a line on the zone's wall terminal (or, in older builds, has Nova say it). Either way a cue that arms
        /// a task arms it.
        /// </summary>
        public void Cue(AbsurdCue cue, bool interrupt = true)
        {
            if (signage != null)
            {
                signage.Show(cue);
                OnCuePresented(cue);
            }
            else if (tutor != null && tutor.Ready) tutor.Say(cue, interrupt);
            else OnCuePresented(cue);
        }

        public void RequestHint()
        {
            if (!Active || App.IsPaused) return;
            Log(new AbsurdEvent("hint", AbsurdLines.StageId(Stage)));
            Cue(AbsurdLines.HintFor(Stage, rod != null && rod.Pointer != null, DepthLabInput.IsXRActive, roomAEntered));
        }

        /// <summary>Keeps a world point inside the walkable rectangle the player currently stands in.</summary>
        public Vector3 ClampToZone(Vector3 world, float margin)
        {
            if (!AbsurdLayout.TryGetRect(Zone, out Rect rect)) return world;
            Vector3 local = transform.InverseTransformPoint(world);
            local.x = Mathf.Clamp(local.x, rect.xMin + margin, Mathf.Max(rect.xMin + margin, rect.xMax - margin));
            local.z = Mathf.Clamp(local.z, rect.yMin + margin, Mathf.Max(rect.yMin + margin, rect.yMax - margin));
            return transform.TransformPoint(local);
        }

        internal void OnCuePresented(AbsurdCue cue)
        {
            Log(new AbsurdEvent("nova", AbsurdLines.Id(cue)));
            switch (cue)
            {
                case AbsurdCue.RoomA:
                    if (ducks != null && Stage == AbsurdStage.Ducks) ducks.Arm();
                    break;
                case AbsurdCue.PointingPrompt:
                    if (pointing != null && Stage == AbsurdStage.Point) pointing.Arm();
                    break;
                case AbsurdCue.ProbeQuestion:
                    if (probe != null && Stage == AbsurdStage.Probe) probe.Show();
                    break;
            }
        }

        internal void OnGrabbed(AbsurdBody body)
        {
            if (body.id == CrateId && !crateCued && Stage == AbsurdStage.Plate)
            {
                crateCued = true;
                Cue(AbsurdCue.CrateGrabbed);
            }
            if (body.id == KeyId && Stage == AbsurdStage.Fish) Stage = AbsurdStage.Socket;
        }

        internal void OnRodEquipped(AbsurdPointer pointer)
        {
            Cue(pointer.IsXR ? AbsurdCue.RodEquippedXR : AbsurdCue.RodEquippedDesktop);
        }

        internal void OnHooked(AbsurdBody body)
        {
            // A tank only goes off once it is reeled all the way into the hand (OnCaught).
            if (body.TryGetComponent(out AbsurdExplosive _)) return;
            Cue(body.decoy ? AbsurdCue.Boot : AbsurdCue.Hooked);
        }

        internal void OnExploded(AbsurdExplosive explosive)
        {
            if (explosive.finale && finale != null)
            {
                if (Stage == AbsurdStage.Finale) finale.OnBlast();
                // Shot (or fished) before the pointing answer started the finale: it would stay gone and the breach
                // could never open, so it grows back in the pool.
                else if (Stage < AbsurdStage.Finale) explosive.RespawnIn(FinaleTankRespawn);
                return;
            }
            Cue(AbsurdCue.TankBoom, false);
        }

        internal void OnFinaleBlast()
        {
            if (Stage == AbsurdStage.Finale) Stage = AbsurdStage.Escape;
            Cue(AbsurdCue.FinaleBlast);
        }

        internal void OnRifleEquipped(AbsurdPointer pointer)
        {
            Cue(pointer.IsXR ? AbsurdCue.RifleEquippedXR : AbsurdCue.RifleEquippedDesktop, false);
        }

        internal void OnRodDropped()
        {
            Cue(AbsurdCue.RodDropped, false);
        }

        internal void OnCaught(AbsurdBody body)
        {
            // The tank touches the hand and the fuse starts (it throbs, then blows up right there).
            if (body.TryGetComponent(out AbsurdExplosive explosive))
            {
                explosive.Arm();
                return;
            }
            if (body.decoy || body.id != KeyId) return;
            if (Stage == AbsurdStage.Fish) Stage = AbsurdStage.Socket;
            Cue(AbsurdCue.Caught);
        }

        internal void OnPlateProgress()
        {
            Cue(AbsurdCue.PlateProgress, false);
        }

        internal void OnPlateLatched()
        {
            if (Stage == AbsurdStage.Plate) Stage = AbsurdStage.Fish;
            if (hallDoor != null) hallDoor.Open();
            Cue(AbsurdCue.PlateLatched);
        }

        internal void OnSocket(SocketResult result)
        {
            switch (result)
            {
                case SocketResult.Ok:
                    if (Stage < AbsurdStage.Ducks) Stage = AbsurdStage.Ducks;
                    if (corridorDoor != null) corridorDoor.Open();
                    Cue(AbsurdCue.SocketOk);
                    break;
                case SocketResult.TooSmall:
                    Cue(AbsurdCue.SocketTooSmall);
                    break;
                case SocketResult.TooBig:
                    Cue(AbsurdCue.SocketTooBig);
                    break;
                default:
                    Cue(AbsurdCue.SocketWrong);
                    break;
            }
        }

        internal void OnDuck(bool correct)
        {
            if (!correct)
            {
                Cue(AbsurdCue.DuckWrong);
                return;
            }
            if (Stage == AbsurdStage.Ducks) Stage = AbsurdStage.Walk;
            if (room != null) room.Arm();
            Cue(AbsurdCue.DuckOk);
        }

        internal void OnPoint(float errorDeg)
        {
            if (finale == null)
            {
                if (Stage == AbsurdStage.Point) Stage = AbsurdStage.Probe;
                Cue(AbsurdCue.ProbeQuestion);
                return;
            }
            if (Stage == AbsurdStage.Point) Stage = AbsurdStage.Finale;
            // PROB19: the rod waits on the quiz room's own rack (it was left in the hall).
            if (rod != null && finaleRodRack != null) rod.UseRack(finaleRodRack);
            Log(new AbsurdEvent("finale_start"));
            Cue(AbsurdCue.FinaleIntro);
        }

        internal void OnProbe(bool sameLocation)
        {
            Stage = AbsurdStage.Done;
            doneTimer = DoneDelay;
            Cleared();
            Cue(AbsurdCue.ProbeDone);
        }

        /// <summary>The annex is cleared: the clear jingle, and the hub crowd will be dancing on the stage.</summary>
        private void Cleared()
        {
            HubParty.Celebrate();
            if (App != null) App.PlaySuccess();
        }

        private void StartSession()
        {
            ResetAll();
            ResetStage();
            SetAmbient(true);
            Telemetry.PixelTextures = AbsurdConditions.PixelTextures;
            Telemetry.AbsurdTone = AbsurdConditions.AbsurdTone;
            Telemetry.IsXR = DepthLabInput.IsXRActive;
            Telemetry.Room = "lobby";
            Telemetry.Begin(AbsurdTelemetry.FormatParticipant(AbsurdTelemetry.StoredParticipant));
            Log(new AbsurdEvent("session_start", Application.platform.ToString()) { response = Application.version });
            if (tutor != null && signage == null) tutor.Restart(AbsurdConditions.AbsurdTone);
            Cue(AbsurdCue.LobbyIntro);
        }

        private void ResetStage()
        {
            Stage = AbsurdStage.Plate;
            Zone = AbsurdZone.Lobby;
            Paused = false;
            hallEntered = roomAEntered = roomBEntered = crateCued = lookBackSent = false;
            p2Seconds = doneTimer = 0f;
        }

        private void ResetAll()
        {
            if (interaction != null)
            {
                interaction.CancelAll();
                interaction.Capture = null;
                // PROB20: whatever is in a hand (rod, AK-12, the fished AK-47) rides on the camera or a controller,
                // outside this hierarchy; put it all back before the player is sent to the hub.
                interaction.StowAll();
            }
            foreach (AbsurdRifle gun in FindObjectsByType<AbsurdRifle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (gun != null && gun.annex == this) gun.ResetState();
            // The rod may hang from a controller outside this hierarchy.
            if (rod != null)
            {
                rod.UseRack(null);
                rod.ResetState();
            }
            GetComponentsInChildren(true, resettables);
            foreach (IAbsurdResettable resettable in resettables) resettable.ResetState();
            resettables.Clear();
            if (sfx != null) sfx.StopAll();
            Physics.SyncTransforms();
        }

        private void LateUpdate()
        {
            DepthLabApp owner = App;
            if (owner == null || owner.headCamera == null || !Active) return;
            Transform head = owner.Head;
            Vector3 localHead = transform.InverseTransformPoint(head.position);
            Quaternion localRotation = Quaternion.Inverse(transform.rotation) * head.rotation;
            bool paused = owner.IsPaused;
            if (!paused)
            {
                Zone = AbsurdLayout.ZoneAt(localHead);
                if (room != null) room.Tick(this);
                UpdateStage(Time.deltaTime);
                if (!Active) return;
            }
            Telemetry.Room = AbsurdLayout.RoomName(Zone, room != null && room.IsRoomB);
            Telemetry.Tick(localHead, localRotation, paused);
        }

        private void UpdateStage(float deltaTime)
        {
            bool roomB = room != null && room.IsRoomB;
            if (Zone == AbsurdZone.Hall && !hallEntered)
            {
                hallEntered = true;
                Log(new AbsurdEvent("enter", "hall"));
                Cue(AbsurdCue.HallIntro);
            }
            else if (Zone == AbsurdZone.Room && !roomB && !roomAEntered && Stage == AbsurdStage.Ducks)
            {
                roomAEntered = true;
                Log(new AbsurdEvent("enter", "room_a"));
                Cue(AbsurdCue.RoomA);
            }
            else if (Zone == AbsurdZone.Room && roomB && !roomBEntered)
            {
                roomBEntered = true;
                if (Stage < AbsurdStage.Point) Stage = AbsurdStage.Point;
                Log(new AbsurdEvent("enter", "room_b"));
                Cue(AbsurdCue.RoomB);
                Cue(AbsurdCue.PointingPrompt, false);
            }

            if (Stage == AbsurdStage.Walk && !roomB && Zone == AbsurdZone.P2)
            {
                p2Seconds += deltaTime;
                if (!lookBackSent && p2Seconds >= LookBackSeconds)
                {
                    lookBackSent = true;
                    Cue(AbsurdCue.LookBack);
                }
            }

            // Out through the breach and back in the corridor where the loop began: the annex is done.
            if (Stage == AbsurdStage.Escape && Zone == AbsurdZone.P1)
            {
                Stage = AbsurdStage.Done;
                doneTimer = DoneDelay;
                Log(new AbsurdEvent("finale_exit"));
                Cleared();
                Cue(AbsurdCue.FinaleDone);
            }

            if (Stage != AbsurdStage.Done || doneTimer <= 0f) return;
            doneTimer -= deltaTime;
            if (doneTimer <= 0f) App.ShowMenu();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) Telemetry.Flush();
        }

        private void OnApplicationQuit()
        {
            if (!Telemetry.Recording) return;
            Log(new AbsurdEvent("session_end", AbsurdLines.StageId(Stage)) { response = "quit" });
            Telemetry.End();
        }

        private void OnDisable()
        {
            Telemetry.End();
            SetAmbient(false);
        }

        private void SetAmbient(bool annex)
        {
            if (annex)
            {
                if (!ambientSaved) savedAmbient = RenderSettings.ambientLight;
                ambientSaved = true;
                RenderSettings.ambientLight = ambientLight;
            }
            else if (ambientSaved)
            {
                RenderSettings.ambientLight = savedAmbient;
                ambientSaved = false;
            }
        }
    }
}
