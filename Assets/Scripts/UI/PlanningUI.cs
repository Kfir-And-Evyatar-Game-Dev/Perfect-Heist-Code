using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What the next tap on the map means.</summary>
public enum PlanMode { None, ChooseCell, ChooseCamera, ChooseDoor, ChooseLaser, ChooseGuard, ChoosePanel }

/// <summary>
/// The planning screen. At first only the map is shown. Tapping a character on the
/// map opens their timeline window at the bottom, with buttons for the actions that
/// character can do. "Walk" and "Camera off" then wait for a tap on a map cell or a
/// camera. Built in code; works with mouse and touch.
/// </summary>
public class PlanningUI : MonoBehaviour
{
    [SerializeField] LevelSpawner spawner;
    [SerializeField] RunClock clock;
    [SerializeField] MapBuilder map;
    [SerializeField] CameraFit cameraFit;

    // Layout, in pixels at the 1920x1080 reference resolution.
    const float topBarHeight = 100f;
    const float panelHeight = 330f;
    const float timelineTopInset = 118f;   // room for the character name and the action buttons
    const float timelineBottomInset = 40f; // room for the second marks

    // Top bar.
    const float Margin = 24f;                  // gap from the screen edge
    static readonly Vector2 SmallButtonSize = new Vector2(200f, 80f);
    static readonly Vector2 RunButtonSize = new Vector2(280f, 90f);
    const float FitButtonX = -324f;            // left of the RUN button
    const float StatusLeft = 250f, StatusRight = 550f;
    const int StatusFontSize = 34, RunFontSize = 40;

    // Timeline window.
    const float PanelTop = 12f;                // gap from the window's top edge
    static readonly Vector2 PortraitPos = new Vector2(20f, -PanelTop), PortraitSize = new Vector2(110f, 110f);
    static readonly Vector2 PanelNamePos = new Vector2(140f, -PanelTop), PanelNameSize = new Vector2(200f, 50f);
    const int PanelNameFontSize = 30;
    const float ActionBarLeft = 350f, ActionBarBottom = 102f, ActionBarRight = 290f;
    const float ActionSpacing = 12f;
    const int ActionFontSize = 30, DoneFontSize = 34;
    static readonly Vector2 DoneButtonSize = new Vector2(240f, 90f);
    const float TimelineLeft = 200f;           // room for the character names
    const float PlayheadWidth = 4f;
    const float ScrollbarHeight = 8f, ScrollbarGap = 3f;
    const float MarkStrip = 28f;               // the second marks under the timeline rows
    const float TimelinePad = 16f;             // room left and right of the timeline's ends
    const float ScrollLead = 4f;               // pads of room kept ahead of the playhead when the timeline scrolls
    const float TimelineExtraSeconds = 10f;    // empty time shown after the longest plan
    const float ScrollWheelSpeed = 40f;
    static readonly Color ScrollbarBack = new Color(1, 1, 1, 0.06f), ScrollbarHandle = new Color(1, 1, 1, 0.35f);
    const float WalkButtonWidth = 130f, WaitButtonWidth = 150f, PickupButtonWidth = 150f, UndoButtonWidth = 120f;
    const float UseButtonWidth = 170f, SkillButtonWidth = 190f;
    const float ShortWait = 1f, LongWait = 5f;
    static readonly Color CameraButtonColor = new Color(0.65f, 0.2f, 0.2f);
    static readonly Color UseButtonColor = new Color(0.45f, 0.32f, 0.15f), SkillButtonColor = new Color(0.5f, 0.25f, 0.55f);
    const float GuardTapRadius = 1.1f;

    // Timeline rows and blocks.
    const int MaxNameFontSize = 26, MaxBlockFontSize = 22;
    const float NameFontPerRow = 0.6f, BlockFontPerRow = 0.75f;
    const float RowGap = 4f, BlockGap = 2f, BlockInset = 12f;
    const float SelectedRowAlpha = 0.10f, RowAlpha = 0.03f;
    const float NameRight = 12f, NameColumnWidth = 160f;
    const float MinBlockWidth = 64f;           // the tutorial's highlight around a short command
    const float MinDrawnWidth = 4f;            // an instant command (Cam off) is still a visible line
    const float MinLabelWidth = 18f;           // narrower blocks show no text (their name is in the hint)
    const int MinLabelSize = 8;                // the label shrinks to fit its block down to this size
    const float OtherRowDim = 0.6f;            // blocks of the other characters are darker
    const float CameraSpanPart = 0.4f;         // the "camera off" band is this part of a block's height
    const float CameraSpanAlpha = 0.85f;       // and lets the blocks under it show a little
    const int TimelineSeconds = 40, MarkEverySeconds = 5, MarkFontSize = 20;
    static readonly Vector2 MarkSize = new Vector2(60f, 26f);
    const float MarkTop = 2f;

    // Taps on the map (in cells).
    const float CameraTapRadius = 1.1f, CharacterTapRadius = 0.6f;
    const float ClosedPanelCover = 0.02f;      // part of the screen the closed panel still covers

    // Fail window.
    const float FailShade = 0.65f;
    static readonly Vector2 FailBoxSize = new Vector2(1100f, 520f);
    const int FailTitleFontSize = 70, FailReasonFontSize = 36, BackFontSize = 36;
    static readonly Vector2 FailTitlePos = new Vector2(0f, -40f), FailTitleSize = new Vector2(1000f, 90f);
    static readonly Vector2 FailReasonPos = new Vector2(0f, -150f), FailReasonSize = new Vector2(980f, 220f);
    static readonly Vector2 BackButtonPos = new Vector2(0f, 40f), BackButtonSize = new Vector2(460f, 100f);
    static readonly Color FailTitleColor = new Color(1f, 0.45f, 0.4f);

    // Character and command colors.
    static readonly Color HackerColor = new Color(0.2f, 0.75f, 1f), SneakColor = new Color(0.75f, 0.5f, 1f);
    static readonly Color BurglarColor = new Color(1f, 0.6f, 0.2f), ImpostorColor = new Color(0.35f, 0.85f, 0.4f);
    static readonly Color TechnicianColor = new Color(1f, 0.45f, 0.7f), OtherRoleColor = new Color(1f, 0.85f, 0.25f);
    static readonly Color MoveBlockColor = new Color(0.25f, 0.45f, 0.78f), WaitBlockColor = new Color(0.38f, 0.38f, 0.44f);
    static readonly Color CameraBlockColor = new Color(0.8f, 0.25f, 0.25f), OtherBlockColor = new Color(0.85f, 0.65f, 0.15f);
    static readonly Color DoorBlockColor = new Color(0.6f, 0.4f, 0.2f), SkillBlockColor = new Color(0.6f, 0.3f, 0.65f);
    static readonly Color ProblemBlockColor = new Color(0.9f, 0.1f, 0.1f);

    [SerializeField, Min(0f)] float winScreenDelay = 1.2f;

    [Header("Timeline")]
    [SerializeField] float pixelsPerSecond = 40f;
    [Tooltip("Height of one character's row. Rows get shorter when the team is too big to fit.")]
    [SerializeField] float rowHeight = 62f;

    /// <summary>The tutorial keeps RUN hidden until the plan is ready.</summary>
    public bool AllowRun { get; set; } = true;

    public LevelSpawner Spawner => spawner;
    public RunClock Clock => clock;
    public MapBuilder Map => map;

    public Character Selected { get; private set; }
    public PlanMode Mode { get; private set; }
    public bool Ready { get; private set; }
    public bool PanelOpen => panel != null && panel.activeSelf;

    /// <summary>True while the safe code window covers the screen.</summary>
    public bool CodeWindowOpen => safeWindow != null && safeWindow.IsOpen;

    // Things the tutorial points at.
    public RectTransform RunButtonRect => (RectTransform)runButton.transform;
    public RectTransform DoneButtonRect => (RectTransform)doneButton.transform;
    public RectTransform TimelineRect => timelineView;
    public RectTransform ActionBarRect => actionView;
    public RectTransform ActionButton(string id) =>
        actionButtons.TryGetValue(id, out Button b) ? (RectTransform)b.transform : null;

    PlanningMapPreview mapPreview;
    CameraPanZoom panZoom;
    Button fitButton;
    Text statusText, panelName, failReason;
    Image panelPortrait;
    GameObject panel, failWindow;
    SafeCodePanel safeWindow;      // the keypad for a coded safe
    RectTransform topBarRect;
    RectTransform actionBar, timelineArea, playhead;
    RectTransform actionView, nameColumn, timelineView, timelineContent;   // the scrolling parts
    ScrollRect timelineScroll;
    Button runButton, doneButton;
    Text runLabel;
    HeistCoop coop;
    OnlineStatusBar onlineBar;   // only in an online heist
    bool CanEditSelection => Selected != null && clock.State == RunState.Planning &&
        (coop == null || coop.CanEdit(Selected));
    readonly Dictionary<string, Button> actionButtons = new Dictionary<string, Button>();
    // The buttons that wait for a tap on the map, by the mode they turn on, with their usual colour.
    readonly Dictionary<PlanMode, (Button button, Color normal)> targetButtons = new Dictionary<PlanMode, (Button, Color)>();
    readonly List<GameObject> timelineItems = new List<GameObject>();
    string defaultStatus = "Tap a character on the map to plan their moves.";

    /// <summary>Seconds from Run until everyone must be in the van (0 = no limit).</summary>
    float TimeLimit => spawner != null && spawner.Difficulty != null ? spawner.Difficulty.RunTimeLimit : 0f;

    IEnumerator Start()
    {
        yield return null; // let LevelSpawner create everything first

        // Fill any reference that wasn't dragged in, so a missing field can't break the screen.
        if (spawner == null) spawner = FindAnyObjectByType<LevelSpawner>();
        if (map == null) map = spawner != null && spawner.Map != null ? spawner.Map : FindAnyObjectByType<MapBuilder>();
        if (clock == null) clock = spawner != null && spawner.Clock != null ? spawner.Clock : FindAnyObjectByType<RunClock>();
        if (cameraFit == null && Camera.main != null) cameraFit = Camera.main.GetComponent<CameraFit>();
        if (Camera.main != null) panZoom = Camera.main.GetComponent<CameraPanZoom>();

        clock.TutorialMode = false; // failures show the "Attempt failed" window instead
        clock.PreviewTime = 0f;     // during planning everyone stands at their start position
        if (TimeLimit > 0f) defaultStatus += $" Everyone must be in the van within {TimeLimit:0}s.";
        BuildUI();
        mapPreview = new PlanningMapPreview(transform, map, spawner);

        if (isActiveAndEnabled) SubscribeToRunResults();

        ClosePanel();
        PlanChanged();
        Ready = true;
        if (spawner.Session?.IsOnlineHeist == true)
        {
            coop = FindAnyObjectByType<HeistCoop>();
            if (coop != null)
            {
                coop.Bind(this);
                onlineBar = OnlineStatusBar.Create(topBarRect, coop);
                foreach (Character character in spawner.Characters)
                    if (coop.Owns(character)) { Select(character); break; }
                SetStatus(coop.Status);
            }
        }
    }

    void OnEnable()
    {
        if (Ready) SubscribeToRunResults();
    }

    void OnDisable()
    {
        if (clock != null) clock.OnRunEnded -= HandleRunEnded;
    }

    void SubscribeToRunResults() => clock.OnRunEnded += HandleRunEnded;

    // ------------------------------------------------------------------ selecting and modes

    public void Select(Character c)
    {
        Selected = c;
        SetMode(PlanMode.None);
        panel.SetActive(true);
        panelName.text = c.DisplayName;
        panelPortrait.sprite = c.Body != null ? c.Body.sprite : null;
        BuildActionButtons(c);
        RefreshAll();
        bool vents = spawner.World.Doors.Exists(d => d.Kind == DoorKind.Vent || d.Kind == DoorKind.Grate);
        if (coop != null)
        {
            SetStatus(coop.Owns(c) ? coop.Status : c.DisplayName + " is planned by " + coop.PartnerName + ".");
            return;
        }
        SetStatus(c.Role == CharacterRole.Sneak && vents
            ? "Sneak: the only one who fits through vents - just walk through them."
            : c.DisplayName + ": add actions with the buttons below.");
    }

    public void ClosePanel()
    {
        Selected = null;
        SetMode(PlanMode.None);
        if (panel != null) panel.SetActive(false);
        RefreshAll();
        SetStatus(defaultStatus);
    }

    void SetMode(PlanMode mode)
    {
        Mode = mode;
        mapPreview.SetMode(mode);
        HighlightWaitingButton();
        if (mode == PlanMode.ChooseCell) SetStatus("Tap a cell on the map to walk there.");
        if (mode == PlanMode.ChooseCamera) SetStatus("Tap the camera you want to switch off.");
        if (mode == PlanMode.ChooseDoor) SetStatus("Tap a door or a security terminal next to " + Selected.DisplayName + ".");
        if (mode == PlanMode.ChooseLaser) SetStatus("Tap the laser (the Technician must stand next to it, e.g. at the laser panel).");
        if (mode == PlanMode.ChoosePanel) SetStatus("Tap a gate panel. Someone else must press the other panel within a second of this press.");
        if (mode == PlanMode.ChooseGuard) SetStatus("Tap the guard to distract (drag the timeline to see where he is).");
    }

    /// <summary>The pressed action button stays gold until its target on the map is chosen.</summary>
    void HighlightWaitingButton()
    {
        foreach (var pair in targetButtons)
        {
            bool waiting = pair.Key == Mode;
            pair.Value.button.image.color = waiting ? UIKit.Gold : pair.Value.normal;
            pair.Value.button.GetComponentInChildren<Text>().color = waiting ? UIKit.Background : Color.white;
        }
    }

    /// <summary>A tap on the map (from MapTapCatcher).</summary>
    public void MapTap(Vector2 screenPos)
    {
        if (!Ready || clock.State != RunState.Planning) return;
        Vector2Int cell = map.WorldToDoc(Camera.main.ScreenToWorldPoint(screenPos));

        if (Mode != PlanMode.None && !CanEditSelection) return;

        if (Mode == PlanMode.ChooseCell)
        {
            if (!map.IsWalkable(cell)) { SetStatus("You can't walk there. Tap a lit cell."); return; }
            SetMode(PlanMode.None);
            AddCommand(new MoveCommand(cell));
            return;
        }

        if (Mode == PlanMode.ChooseCamera)
        {
            SecurityCamera cam = spawner.Cameras.Find(c => Vector2Int.Distance(c.Cell, cell) < CameraTapRadius);
            if (cam == null) { SetStatus("Tap a security camera."); return; }
            SetMode(PlanMode.None);
            AddCommand(new DisableCameraCommand(cam, spawner.CameraOffSeconds));
            return;
        }

        HeistWorld world = spawner.World;
        if (Mode == PlanMode.ChooseDoor)
        {
            if (world.IsTerminal(cell))
            {
                SetMode(PlanMode.None);
                AddCommand(new TerminalCommand(cell));
                return;
            }
            Door door = world.DoorAt(cell);
            if (door == null || door.Kind == DoorKind.Vent || door.Kind == DoorKind.Laser)
            {
                SetStatus("Tap a locked door, a service door or a terminal.");
                return;
            }
            SetMode(PlanMode.None);
            AddCommand(new OpenDoorCommand(door));
            return;
        }

        if (Mode == PlanMode.ChooseLaser)
        {
            Door laser = world.DoorAt(cell);
            if (laser == null || laser.Kind != DoorKind.Laser) { SetStatus("Tap a laser."); return; }
            SetMode(PlanMode.None);
            AddCommand(new LaserOffCommand(laser));
            return;
        }

        if (Mode == PlanMode.ChoosePanel)
        {
            if (world.PanelIndex(cell) < 0) { SetStatus("Tap a gate panel."); return; }
            SetMode(PlanMode.None);
            AddCommand(new PressPanelCommand(cell));
            return;
        }

        if (Mode == PlanMode.ChooseGuard)
        {
            Guard guard = spawner.Guards.Find(g => Vector2.Distance(g.DocPos, cell) < GuardTapRadius);
            if (guard == null) { SetStatus("Tap a guard."); return; }
            SetMode(PlanMode.None);
            AddCommand(new DistractCommand(guard));
            return;
        }

        Character tapped = spawner.Characters.Find(c => Vector2.Distance(c.DocPos, cell) < CharacterTapRadius);
        if (tapped != null) Select(tapped);
    }

    // ------------------------------------------------------------------ actions

    void BuildActionButtons(Character c)
    {
        foreach (Button b in actionButtons.Values) Destroy(b.gameObject);
        actionButtons.Clear();
        targetButtons.Clear();

        AddTargetAction("walk", "Walk", PlanMode.ChooseCell, WalkButtonWidth);
        AddAction("wait1", $"Wait +{ShortWait:0}s", () => AddWait(ShortWait), WaitButtonWidth);
        AddAction("wait5", $"Wait +{LongWait:0}s", () => AddWait(LongWait), WaitButtonWidth);
        AddAction("pickup", "Pick up", () => AddCommand(new PickupCommand()), PickupButtonWidth);

        // Doors and terminals: anyone can pick a lock (the Burglar fast) or use a terminal.
        // Buttons only show up when the level has something for them to act on.
        HeistWorld world = spawner.World;
        bool hasDoors = world.Terminals.Count > 0 ||
                        world.Doors.Exists(d => d.Kind == DoorKind.Lock || d.Kind == DoorKind.Service || d.Kind == DoorKind.Grate);
        string useLabel = c.Role == CharacterRole.Burglar ? "Pick lock" : "Open/Use";
        if (hasDoors) AddTargetAction("use", useLabel, PlanMode.ChooseDoor, UseButtonWidth, UseButtonColor);

        // Special skills: only the characters who have them get the button.
        if (c.Role == CharacterRole.Hacker)
            AddTargetAction("camera", "Camera off", PlanMode.ChooseCamera, SkillButtonWidth, CameraButtonColor);
        if (c.Role == CharacterRole.Technician && world.Doors.Exists(d => d.Kind == DoorKind.Laser))
            AddTargetAction("laser", "Laser off", PlanMode.ChooseLaser, SkillButtonWidth, SkillButtonColor);
        if (c.Role == CharacterRole.Impostor && spawner.Guards.Count > 0)
            AddTargetAction("distract", "Distract", PlanMode.ChooseGuard, SkillButtonWidth, SkillButtonColor);
        if (world.Panels.Count > 0)
            AddTargetAction("panel", "Press panel", PlanMode.ChoosePanel, SkillButtonWidth);

        // The safe around the diamond: cracked (no code) or opened with a code from the clues.
        Safe safe = world.Safe;
        if (safe != null)
        {
            string safeLabel = !safe.NeedsCode && c.Role == CharacterRole.Burglar ? "Crack safe" : "Open safe";
            AddAction("safe", safeLabel, OpenSafe, UseButtonWidth, UseButtonColor);
        }

        AddAction("undo", "Undo", Undo, UndoButtonWidth);
    }

    /// <summary>An action that needs a target: after the press it waits, highlighted, for a tap on the map.</summary>
    void AddTargetAction(string id, string label, PlanMode mode, float width, Color? color = null)
    {
        AddAction(id, label, () => SetMode(mode), width, color);
        Button b = actionButtons[id];
        targetButtons[mode] = (b, b.image.color);
    }

    void AddAction(string id, string label, UnityEngine.Events.UnityAction onClick, float width, Color? color = null)
    {
        Button b = UIKit.NewButton(actionBar, label, onClick, color, ActionFontSize);
        var le = b.gameObject.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = width;
        actionButtons[id] = b;
    }

    /// <summary>
    /// "Open safe": without a code the command goes straight into the plan. With a code the
    /// code window opens first, showing the clues the crew has read before this moment;
    /// the command is added only when the player presses DONE (right code or not).
    /// </summary>
    void OpenSafe()
    {
        SetMode(PlanMode.None);
        Safe safe = spawner.World.Safe;
        if (!safe.NeedsCode)
        {
            AddCommand(new SafeCommand(null));
            return;
        }

        Character who = Selected;
        float at = who.PlanEndTime;
        // The crew share what they read by radio: a clue anyone reads before this moment counts.
        var lines = new List<(SafeClue, bool, string)>();
        foreach (SafeClue clue in spawner.World.Settings.Clues)
        {
            bool read = spawner.World.FirstReading(clue, spawner.Characters, out float when, out Character reader);
            if (read && when <= at)
                lines.Add((clue, true, $"{reader.DisplayName} read it by radio at second {when:0.0}"));
            else if (read)
                lines.Add((clue, false, $"{reader.DisplayName} reads it only at second {when:0.0} - wait at the safe until then"));
            else
                lines.Add((clue, false, $"nobody reads it yet - send someone to Pick up {clue.place}"));
        }
        safeWindow.Show(who.DisplayName, lines, code =>
        {
            if (Selected != who) Select(who);
            AddCommand(new SafeCommand(code));
        });
    }

    void AddWait(float seconds)
    {
        if (!CanEditSelection) return;
        List<Command> plan = Selected.Plan;
        if (coop != null && (plan.Count >= OnlineCrewPlan.MaxActions || (plan.Count > 0 && plan[plan.Count - 1] is WaitCommand last &&
            last.Seconds + seconds > OnlineCrewPlan.MaxWaitSeconds))) return;
        if (plan.Count > 0 && plan[plan.Count - 1] is WaitCommand w)
            plan[plan.Count - 1] = new WaitCommand(w.Seconds + seconds); // one longer wait instead of many short ones
        else
            plan.Add(new WaitCommand(seconds));
        PlanChanged();
        coop?.PublishPlan();
    }

    void AddCommand(Command cmd)
    {
        if (!CanEditSelection || (coop != null && Selected.Plan.Count >= OnlineCrewPlan.MaxActions)) return;
        Selected.Plan.Add(cmd);
        bool placed = PlanLayout.PrepareAll(spawner.Characters, spawner.World);
        string problem = placed ? cmd.Problem : "That isn't possible from there.";
        if (problem != null) Selected.Plan.RemoveAt(Selected.Plan.Count - 1);
        PlanChanged();
        if (problem != null) SetStatus(problem);
        else coop?.PublishPlan();
    }

    void Undo()
    {
        if (!CanEditSelection) return;
        if (Selected.Plan.Count > 0) Selected.Plan.RemoveAt(Selected.Plan.Count - 1);
        SetMode(PlanMode.None);
        PlanChanged();
        coop?.PublishPlan();
    }

    void Run()
    {
        if (coop != null)
        {
            SetMode(PlanMode.None);
            coop.ToggleReady();
            return;
        }
        StartOnlineRun();
    }

    public bool CanRunOnline() =>
        PlanLayout.PrepareAll(spawner.Characters, spawner.World) && FirstProblem() == null;

    public void StartOnlineRun()
    {
        ClosePanel();
        if (spawner.Session != null) spawner.Session.RecordAttempt();
        clock.StartRun();
        if (clock.State == RunState.Running) SetStatus("Running... watch your crew!");
    }

    public void PlanChanged()
    {
        PlanLayout.PrepareAll(spawner.Characters, spawner.World);
        RefreshAll();
        Command broken = FirstProblem();
        if (broken != null) SetStatus("Red step: " + broken.Problem);
    }

    /// <summary>A command that an earlier change broke (for example, the door it needs now opens later).</summary>
    Command FirstProblem()
    {
        foreach (Character c in spawner.Characters)
            foreach (Command cmd in c.Plan)
                if (cmd.Problem != null) return cmd;
        return null;
    }

    void RefreshAll()
    {
        if (timelineArea == null) return;
        RefreshTimeline();
        mapPreview.RefreshPaths(Selected);
    }


    public void ScrubTo(Vector2 screenPos)
    {
        if (!AllowRun || clock.State != RunState.Planning || !PanelOpen) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(timelineArea, screenPos, null, out Vector2 local)) return;

        float x = Mathf.Clamp(local.x - timelineArea.rect.xMin, 0f, timelineArea.rect.width);
        clock.PreviewTime = x / pixelsPerSecond;
    }

    public void SetStatus(string text)
    {
        if (statusText != null) statusText.text = text;
    }

    // ------------------------------------------------------------------ run results

    void HandleRunEnded(bool success, string reason)
    {
        if (coop != null)
        {
            SetStatus("Waiting for the shared result...");
            return;
        }
        CloudProgress.RecordRun(spawner.Session, clock.RunTime, success, clock.AlarmRaised, reason);
        ShowOnlineResult(success, reason);
    }

    public void ShowOnlineResult(bool success, string reason)
    {
        if (success)
        {
            SetStatus("Heist complete!");
            StartCoroutine(GoToWin(clock.RunTime));
        }
        else
        {
            SetStatus("Attempt failed.");   // not the last alarm countdown, which stopped mid-way
            failReason.text = reason + "\n\nYour plan is kept. Change it and try again.";
            failWindow.SetActive(true);
        }
    }

    IEnumerator GoToWin(float runTime)
    {
        yield return new WaitForSeconds(winScreenDelay);
        HeistSession session = spawner.Session;
        if (session != null)
        {
            session.LastRunTime = runTime;
            session.LastRunHadAlarm = clock.AlarmRaised;
            if (session.CurrentLevel.isTutorial) PlayerProgress.TutorialCompleted = true;
        }
        SceneFlow.ShowWin();
    }

    void BackToPlanning()
    {
        failWindow.SetActive(false);
        clock.ResetToPlanning();
        SetStatus(coop != null ? coop.Status : defaultStatus);
    }

    // ------------------------------------------------------------------ per frame

    void Update()
    {
        if (!Ready) return;
        bool planning = clock.State == RunState.Planning;

        runButton.gameObject.SetActive(AllowRun);
        if (fitButton != null) fitButton.gameObject.SetActive(panZoom != null && panZoom.IsZoomed);
        runButton.interactable = planning && (coop == null || coop.CanToggleReady) && !CodeWindowOpen;
        if (coop != null) runLabel.text = coop.ButtonText;
        foreach (Button b in actionButtons.Values) b.interactable = CanEditSelection;
        if (actionButtons.TryGetValue("undo", out Button undo))
            undo.interactable = CanEditSelection && Selected.Plan.Count > 0;

        if (clock.State == RunState.Running && clock.AlarmRaised)
        {
            // With a time limit too, show whichever runs out first.
            string alarm = $"ALARM! Get everyone into the van - caught in {clock.AlarmTimeLeft:0.0}s";
            if (TimeLimit > 0f) alarm += $"  |  {Mathf.Max(0f, TimeLimit - clock.RunTime):0.0}s left";
            SetStatus(alarm);
        }
        else if (clock.State == RunState.Running && TimeLimit > 0f)
            SetStatus($"Running... {Mathf.Max(0f, TimeLimit - clock.RunTime):0.0}s left to get everyone into the van");

        if (PanelOpen)
        {
            playhead.anchoredPosition = new Vector2(clock.CurrentTime * pixelsPerSecond, 0f);
            if (clock.State == RunState.Running) ScrollTimelineTo(clock.CurrentTime);   // follow the run
        }

        // Tell the camera how much of the screen the bars cover, so the map fits in the rest
        // (and slides up above the timeline window when it opens).
        if (cameraFit != null && Screen.height > 0)
        {
            float top = UIKit.ScreenRect(topBarRect).height / Screen.height;
            if (onlineBar != null) top += UIKit.ScreenRect(onlineBar.Rect).height / Screen.height;
            float bottom = PanelOpen ? UIKit.ScreenRect((RectTransform)panel.transform).height / Screen.height : ClosedPanelCover;
            cameraFit.SetCovered(top, bottom);
        }

        mapPreview.UpdateHighlights(Time.time);
    }

    // ------------------------------------------------------------------ timeline

    /// <summary>
    /// Height of one timeline row: the Inspector value, or less when the whole team
    /// wouldn't fit in the timeline window (big teams in the later levels).
    /// </summary>
    float RowHeight
    {
        get
        {
            float space = panelHeight - timelineTopInset - timelineBottomInset;
            int rows = Mathf.Max(1, spawner.Characters.Count);
            return Mathf.Min(rowHeight, space / rows);
        }
    }

    void RefreshTimeline()
    {
        foreach (GameObject g in timelineItems) Destroy(g);
        timelineItems.Clear();

        List<Character> chars = spawner.Characters;
        float rowHeight = RowHeight;
        int nameSize = Mathf.Min(MaxNameFontSize, Mathf.RoundToInt(rowHeight * NameFontPerRow));
        int blockSize = Mathf.Min(MaxBlockFontSize, Mathf.RoundToInt((rowHeight - BlockInset) * BlockFontPerRow));

        // The timeline is as long as the longest plan (plus some room), never shorter than
        // the window; anything wider scrolls sideways.
        float longest = 0f;
        foreach (Character c in chars) longest = Mathf.Max(longest, c.PlanEndTime);
        float seconds = Mathf.Max(Mathf.Max(longest + TimelineExtraSeconds, TimelineSeconds),
                                  (timelineView.rect.width - Numbers.Twice * TimelinePad) / pixelsPerSecond);
        int markSeconds = Mathf.FloorToInt(seconds / MarkEverySeconds) * MarkEverySeconds;
        timelineContent.sizeDelta = new Vector2(Numbers.Twice * TimelinePad + seconds * pixelsPerSecond, timelineContent.sizeDelta.y);
        for (int i = 0; i < chars.Count; i++)
        {
            Character c = chars[i];
            bool selected = c == Selected;

            Image stripe = UIKit.NewImage("Row", timelineArea, new Color(1, 1, 1, selected ? SelectedRowAlpha : RowAlpha));
            stripe.raycastTarget = false;
            var srt = stripe.rectTransform;
            srt.anchorMin = new Vector2(0, 1); srt.anchorMax = Vector2.one; srt.pivot = new Vector2(0, 1);
            srt.sizeDelta = new Vector2(0, rowHeight - RowGap); srt.anchoredPosition = new Vector2(0, -i * rowHeight);
            timelineItems.Add(stripe.gameObject);

            Text name = UIKit.NewText(nameColumn, c.DisplayName, nameSize, TextAnchor.MiddleRight,
                                      selected ? RoleColor(c.Role) : UIKit.Muted, FontStyle.Bold);
            UIKit.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-NameRight, -i * rowHeight), new Vector2(NameColumnWidth, rowHeight));
            timelineItems.Add(name.gameObject);

            // Tapping a name opens that character's plan, like tapping them on the map.
            name.raycastTarget = true;
            var pick = name.gameObject.AddComponent<Button>();
            pick.targetGraphic = name;
            pick.transition = Selectable.Transition.None;
            pick.onClick.AddListener(() =>
            {
                if (clock.State == RunState.Planning && c != Selected) Select(c);
            });

            foreach (Command cmd in c.Plan)
            {
                // Exactly as long as the command: blocks never cover each other.
                float width = Mathf.Max(cmd.Duration * pixelsPerSecond, MinDrawnWidth + BlockGap);
                Color col = cmd.Problem != null ? ProblemBlockColor : BlockColor(cmd);
                if (!selected) col *= OtherRowDim;
                Image block = UIKit.NewImage(cmd.Label, timelineArea, col);
                block.raycastTarget = false; // presses go to the scrubber underneath
                UIKit.Place(block.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                            new Vector2(cmd.StartTime * pixelsPerSecond, -i * rowHeight - RowGap), new Vector2(width - BlockGap, rowHeight - BlockInset));
                string label = cmd is WaitCommand w ? $"Wait {w.Seconds:0}s" : cmd.Label;
                if (width >= MinLabelWidth)
                {
                    Text text = UIKit.NewText(block.rectTransform, label, blockSize, TextAnchor.MiddleCenter, Color.white);
                    text.resizeTextForBestFit = true;
                    text.resizeTextMinSize = MinLabelSize;
                    text.resizeTextMaxSize = blockSize;
                    text.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                timelineItems.Add(block.gameObject);
            }

            // "Cam off" takes the Hacker no time, so it is only a line. A band along the bottom of
            // the row, over the later blocks, shows every second the camera stays switched off.
            foreach (Command cmd in c.Plan)
            {
                if (!(cmd is DisableCameraCommand cam)) continue;
                float blockHeight = rowHeight - BlockInset;
                float bandHeight = blockHeight * CameraSpanPart;
                Color bandColor = cmd.Problem != null ? ProblemBlockColor : CameraBlockColor;
                if (!selected) bandColor *= OtherRowDim;
                bandColor.a = CameraSpanAlpha;
                Image band = UIKit.NewImage("Camera off span", timelineArea, bandColor);
                band.raycastTarget = false;
                UIKit.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                            new Vector2(cam.StartTime * pixelsPerSecond, -i * rowHeight - RowGap - (blockHeight - bandHeight)),
                            new Vector2(cam.Seconds * pixelsPerSecond, bandHeight));
                Text text = UIKit.NewText(band.rectTransform, $"Cam off {cam.Seconds:0}s", blockSize, TextAnchor.MiddleCenter, Color.white);
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = MinLabelSize;
                text.resizeTextMaxSize = blockSize;
                timelineItems.Add(band.gameObject);
            }
        }

        // Second marks along the timeline.
        for (int s = 0; s <= markSeconds; s += MarkEverySeconds)
        {
            Text mark = UIKit.NewText(timelineArea, s + "s", MarkFontSize, TextAnchor.UpperCenter, UIKit.Muted);
            UIKit.Place(mark.rectTransform, Vector2.zero, UIKit.TopCenter, new Vector2(s * pixelsPerSecond, -MarkTop), MarkSize);
            timelineItems.Add(mark.gameObject);
        }
        playhead.SetAsLastSibling();

        // A new command at the end of the selected plan is scrolled into view.
        int planCount = Selected != null ? Selected.Plan.Count : 0;
        if (Selected != null && (Selected != shownPlanOwner || planCount > shownPlanCount))
        {
            Canvas.ForceUpdateCanvases();
            ScrollTimelineTo(Selected.PlanEndTime);
        }
        shownPlanOwner = Selected;
        shownPlanCount = planCount;
    }

    Character shownPlanOwner;
    int shownPlanCount;

    /// <summary>Scrolls the timeline (only if needed) so that second t is inside the window.</summary>
    void ScrollTimelineTo(float t)
    {
        float viewWidth = timelineView.rect.width;
        float extra = timelineContent.rect.width - viewWidth;
        if (extra <= 0f) return;
        float x = TimelinePad + t * pixelsPerSecond;
        float left = -timelineContent.anchoredPosition.x;
        if (x >= left + TimelinePad && x <= left + viewWidth - TimelinePad) return;
        float target = x < left + TimelinePad ? x - ScrollLead * TimelinePad : x - viewWidth + ScrollLead * TimelinePad;
        timelineScroll.horizontalNormalizedPosition = Mathf.Clamp(target, 0f, extra) / extra;
    }

    /// <summary>A thin horizontal scrollbar (hidden by its ScrollRect when everything fits).</summary>
    static Scrollbar NewScrollbar(string name, Transform parent)
    {
        Image back = UIKit.NewImage(name, parent, ScrollbarBack);
        RectTransform area = UIKit.NewRect("Sliding Area", back.rectTransform);
        UIKit.Stretch(area);
        Image handle = UIKit.NewImage("Handle", area, ScrollbarHandle);
        UIKit.Stretch(handle.rectTransform);
        var bar = back.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle.rectTransform;
        bar.targetGraphic = handle;
        bar.direction = Scrollbar.Direction.LeftToRight;
        return bar;
    }

    /// <summary>Sideways scrolling of content inside view: drag, mouse wheel or the scrollbar.</summary>
    static ScrollRect NewHorizontalScroll(RectTransform view, RectTransform content, Scrollbar bar)
    {
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view;
        scroll.content = content;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = ScrollWheelSpeed;
        scroll.horizontalScrollbar = bar;
        scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    /// <summary>Screen rectangle of one command block in the selected character's row (for the tutorial).</summary>
    public Rect LastBlockScreenRect(Character c)
    {
        int row = spawner.Characters.IndexOf(c);
        if (row < 0 || c.Plan.Count == 0) return UIKit.ScreenRect(timelineArea);
        Command cmd = c.Plan[c.Plan.Count - 1];
        float rowHeight = RowHeight;
        var corners = new Vector3[UIKit.RectCorners]; // bottom-left, top-left, top-right, bottom-right
        timelineArea.GetWorldCorners(corners);
        float scale = timelineArea.lossyScale.x;
        float x0 = corners[UIKit.TopLeftCorner].x + cmd.StartTime * pixelsPerSecond * scale;
        float w = Mathf.Max(cmd.Duration * pixelsPerSecond, MinBlockWidth) * scale;
        float yTop = corners[UIKit.TopLeftCorner].y - row * rowHeight * scale;
        return Rect.MinMaxRect(x0, yTop - rowHeight * scale, x0 + w, yTop);
    }

    internal static Color RoleColor(CharacterRole role)
    {
        switch (role)
        {
            case CharacterRole.Hacker: return HackerColor;
            case CharacterRole.Sneak: return SneakColor;
            case CharacterRole.Burglar: return BurglarColor;
            case CharacterRole.Impostor: return ImpostorColor;
            case CharacterRole.Technician: return TechnicianColor;
            default: return OtherRoleColor;
        }
    }

    static Color BlockColor(Command cmd)
    {
        if (cmd is MoveCommand) return MoveBlockColor;
        if (cmd is WaitCommand) return WaitBlockColor;
        if (cmd is DisableCameraCommand) return CameraBlockColor;
        if (cmd is OpenDoorCommand || cmd is TerminalCommand || cmd is SafeCommand) return DoorBlockColor;
        if (cmd is LaserOffCommand || cmd is DistractCommand) return SkillBlockColor;
        return OtherBlockColor;
    }

    // ------------------------------------------------------------------ building the UI

    void BuildUI()
    {
        Transform root = UIKit.CreateCanvas("Planning UI").transform;

        // Taps that miss every panel land here and go to the map.
        Image catcher = UIKit.NewImage("Map Input", root, new Color(0, 0, 0, 0));
        UIKit.Stretch(catcher.rectTransform);
        var tapCatcher = catcher.gameObject.AddComponent<MapTapCatcher>();
        tapCatcher.ui = this;
        tapCatcher.panZoom = panZoom;

        // Top bar: status text, Home, RUN.
        Image top = UIKit.NewImage("Top Bar", root, UIKit.Panel);
        var trt = top.rectTransform;
        trt.anchorMin = new Vector2(0, 1); trt.anchorMax = Vector2.one; trt.pivot = UIKit.TopCenter;
        trt.sizeDelta = new Vector2(0, topBarHeight); trt.anchoredPosition = Vector2.zero;
        topBarRect = trt;

        Button home = UIKit.NewButton(trt, "< Home", SceneFlow.ShowMainMenu);
        UIKit.Place((RectTransform)home.transform, UIKit.MiddleLeft, UIKit.MiddleLeft, new Vector2(Margin, 0), SmallButtonSize);

        statusText = UIKit.NewText(trt, "", StatusFontSize, TextAnchor.MiddleLeft, Color.white);
        UIKit.Stretch(statusText.rectTransform, StatusLeft, 0, StatusRight, 0);

        // Shown only while the player is zoomed in: back to the whole map.
        fitButton = UIKit.NewButton(trt, "Fit map", () => panZoom.ResetView());
        UIKit.Place((RectTransform)fitButton.transform, UIKit.MiddleRight, UIKit.MiddleRight, new Vector2(FitButtonX, 0), SmallButtonSize);
        fitButton.gameObject.SetActive(false);

        runButton = UIKit.NewButton(trt, "RUN  >", Run, UIKit.Green, RunFontSize);
        runLabel = runButton.GetComponentInChildren<Text>();
        UIKit.Place((RectTransform)runButton.transform, UIKit.MiddleRight, UIKit.MiddleRight, new Vector2(-Margin, 0), RunButtonSize);

        // Bottom panel: the selected character's timeline window.
        Image p = UIKit.NewImage("Timeline Window", root, UIKit.Panel);
        panel = p.gameObject;
        var prt = p.rectTransform;
        prt.anchorMin = Vector2.zero; prt.anchorMax = new Vector2(1, 0); prt.pivot = UIKit.BottomCenter;
        prt.sizeDelta = new Vector2(0, panelHeight); prt.anchoredPosition = Vector2.zero;

        panelPortrait = UIKit.NewSprite("Portrait", prt, null, Color.white);
        UIKit.Place(panelPortrait.rectTransform, new Vector2(0, 1), new Vector2(0, 1), PortraitPos, PortraitSize);
        panelName = UIKit.NewText(prt, "", PanelNameFontSize, TextAnchor.MiddleLeft, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(panelName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), PanelNamePos, PanelNameSize);

        // The action buttons scroll sideways (drag, mouse wheel or the thin bar under them)
        // when they don't fit between the name and the Done button.
        Image actionViewImage = UIKit.NewImage("Actions View", prt, Color.clear);
        actionView = actionViewImage.rectTransform;
        actionView.anchorMin = new Vector2(0, 1); actionView.anchorMax = Vector2.one; actionView.pivot = new Vector2(0, 1);
        actionView.offsetMin = new Vector2(ActionBarLeft, -ActionBarBottom); actionView.offsetMax = new Vector2(-ActionBarRight, -PanelTop);
        actionView.gameObject.AddComponent<RectMask2D>();

        actionBar = UIKit.NewRect("Actions", actionView);
        actionBar.anchorMin = Vector2.zero; actionBar.anchorMax = new Vector2(0, 1); actionBar.pivot = UIKit.MiddleLeft;
        actionBar.offsetMin = Vector2.zero; actionBar.offsetMax = Vector2.zero;
        var layout = actionBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = ActionSpacing; layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = false; layout.childForceExpandHeight = true;
        actionBar.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        Scrollbar actionScrollbar = NewScrollbar("Actions Scrollbar", prt);
        var abr = (RectTransform)actionScrollbar.transform;
        abr.anchorMin = new Vector2(0, 1); abr.anchorMax = Vector2.one; abr.pivot = new Vector2(0, 1);
        abr.offsetMin = new Vector2(ActionBarLeft, -ActionBarBottom - ScrollbarGap - ScrollbarHeight);
        abr.offsetMax = new Vector2(-ActionBarRight, -ActionBarBottom - ScrollbarGap);
        NewHorizontalScroll(actionView, actionBar, actionScrollbar);

        doneButton = UIKit.NewButton(prt, "Done", ClosePanel, UIKit.Green, DoneFontSize);
        UIKit.Place((RectTransform)doneButton.transform, Vector2.one, Vector2.one, new Vector2(-Margin, -PanelTop), DoneButtonSize);

        // The character names stay put; the rows to their right scroll sideways as the plans grow.
        nameColumn = UIKit.NewRect("Names", prt);
        nameColumn.anchorMin = Vector2.zero; nameColumn.anchorMax = Vector2.one; nameColumn.pivot = new Vector2(0, 1);
        nameColumn.offsetMin = new Vector2(TimelineLeft, timelineBottomInset);
        nameColumn.offsetMax = new Vector2(-Margin, -timelineTopInset);

        Image view = UIKit.NewImage("Timeline View", prt, new Color(1, 1, 1, RowAlpha));
        timelineView = view.rectTransform;
        timelineView.anchorMin = Vector2.zero; timelineView.anchorMax = Vector2.one; timelineView.pivot = new Vector2(0, 1);
        timelineView.offsetMin = new Vector2(TimelineLeft, timelineBottomInset - MarkStrip);
        timelineView.offsetMax = new Vector2(-Margin, -timelineTopInset);
        view.gameObject.AddComponent<RectMask2D>();

        // The scrolled content: a little room on the left so the "0s" mark isn't cut off.
        timelineContent = UIKit.NewRect("Timeline Content", timelineView);
        timelineContent.anchorMin = Vector2.zero; timelineContent.anchorMax = new Vector2(0, 1); timelineContent.pivot = new Vector2(0, 1);
        timelineContent.offsetMin = Vector2.zero; timelineContent.offsetMax = new Vector2(Numbers.Twice * TimelinePad + TimelineSeconds * pixelsPerSecond, 0);

        Image area = UIKit.NewImage("Timeline", timelineContent, Color.clear);
        timelineArea = area.rectTransform;
        area.gameObject.AddComponent<TimelineScrubber>().ui = this;
        timelineArea.anchorMin = Vector2.zero; timelineArea.anchorMax = Vector2.one;
        timelineArea.pivot = new Vector2(0, 1);
        timelineArea.offsetMin = new Vector2(TimelinePad, MarkStrip);   // the second marks sit under the rows
        timelineArea.offsetMax = new Vector2(-TimelinePad, 0);

        Scrollbar timelineScrollbar = NewScrollbar("Timeline Scrollbar", prt);
        var tbr = (RectTransform)timelineScrollbar.transform;
        tbr.anchorMin = Vector2.zero; tbr.anchorMax = new Vector2(1, 0); tbr.pivot = Vector2.zero;
        tbr.offsetMin = new Vector2(TimelineLeft, timelineBottomInset - MarkStrip - ScrollbarGap - ScrollbarHeight);
        tbr.offsetMax = new Vector2(-Margin, timelineBottomInset - MarkStrip - ScrollbarGap);
        timelineScroll = NewHorizontalScroll(timelineView, timelineContent, timelineScrollbar);

        Image ph = UIKit.NewImage("Playhead", timelineArea, UIKit.Gold);
        ph.raycastTarget = false;
        playhead = ph.rectTransform;
        playhead.anchorMin = Vector2.zero; playhead.anchorMax = new Vector2(0, 1);
        playhead.pivot = UIKit.Middle;
        playhead.sizeDelta = new Vector2(PlayheadWidth, 0);

        BuildFailWindow(root);
        safeWindow = new SafeCodePanel(root);
    }

    void BuildFailWindow(Transform root)
    {
        Image shade = UIKit.NewImage("Attempt Failed", root, new Color(0, 0, 0, FailShade));
        UIKit.Stretch(shade.rectTransform);
        failWindow = shade.gameObject;

        Image box = UIKit.NewImage("Box", shade.rectTransform, UIKit.Panel);
        UIKit.Place(box.rectTransform, UIKit.Middle, UIKit.Middle, Vector2.zero, FailBoxSize);

        Text title = UIKit.NewText(box.rectTransform, "Attempt failed", FailTitleFontSize, TextAnchor.UpperCenter, FailTitleColor, FontStyle.Bold);
        UIKit.Place(title.rectTransform, UIKit.TopCenter, UIKit.TopCenter, FailTitlePos, FailTitleSize);

        failReason = UIKit.NewText(box.rectTransform, "", FailReasonFontSize, TextAnchor.UpperCenter, Color.white);
        UIKit.Place(failReason.rectTransform, UIKit.TopCenter, UIKit.TopCenter, FailReasonPos, FailReasonSize);

        Button back = UIKit.NewButton(box.rectTransform, "Back to planning", BackToPlanning, UIKit.Green, BackFontSize);
        UIKit.Place((RectTransform)back.transform, UIKit.BottomCenter, UIKit.BottomCenter, BackButtonPos, BackButtonSize);

        failWindow.SetActive(false);
    }
}
