using System;
using System.Linq;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Connects two players to a heist through a private Fusion room. Every heist has its own rooms:
/// both players choose the heist first, and a code opens only a room of that heist.
/// </summary>
public sealed class OnlineHeistRoom : MonoBehaviour
{
    const int PlayerLimit = 2;
    const int CodeLength = 8;
    /// <summary>Raise the number when the rules or the messages change, so different builds can't meet in a room.</summary>
    const string SessionPrefix = "heist-v5-";
    const string DefaultRegion = "eu";

    // Layout, in pixels at the 1920x1080 reference resolution. The titles and the cards are in HeistMenu.
    const int CodeFontSize = 36, ConnectFontSize = 36, StatusFontSize = 30;
    const float ConnectRowY = 100f, StatusY = 35f;   // from the bottom of the screen
    const float ConnectX = 390f, CodeX = 20f;        // from the middle: Create on the left, the code next to Join
    static readonly Vector2 CodeSize = new Vector2(400f, 80f), ConnectButtonSize = new Vector2(300f, 80f);
    static readonly Vector2 StatusSize = new Vector2(1600f, 50f);
    const float Edge = 40f;
    static readonly Vector2 BackButtonSize = new Vector2(220f, 80f);
    const float MarkWidth = 6f;                      // the gold frame around the chosen heist

    LevelInfo level;
    OnlineCrewSelection crewSelection;
    LevelInfo[] levels;
    Button[] heistButtons;

    HeistSession session;
    NetworkRunner runner;
    GameObject panel;
    InputField codeField;
    Text status;
    Button createButton, joinButton, closeButton;
    string roomCode;
    bool connected, selectingCrew, closing;

    public void Open(Transform canvas, HeistSession heistSession)
    {
        session = heistSession;
        var background = UIKit.NewImage("Online co-op", canvas, UIKit.Background);
        UIKit.Stretch(background.rectTransform);
        panel = background.gameObject;
        Transform parent = background.transform;

        HeistMenu.BuildTitles(parent, "ONLINE CO-OP", "Two players.  One crew.");
        levels = LevelInfo.All.Where(candidate => !candidate.isTutorial).ToArray();
        heistButtons = HeistMenu.BuildCards(parent, levels, SelectLevel);
        foreach (Button button in heistButtons)
        {
            var mark = button.gameObject.AddComponent<Outline>();
            mark.effectColor = UIKit.Gold;
            mark.effectDistance = Vector2.one * MarkWidth;
        }

        Image fieldBackground = UIKit.NewImage("Room code", parent, UIKit.Card);
        Place(fieldBackground.rectTransform, ConnectRowY, CodeSize, CodeX);
        codeField = fieldBackground.gameObject.AddComponent<InputField>();
        codeField.characterLimit = CodeLength;
        codeField.contentType = InputField.ContentType.Alphanumeric;
        codeField.targetGraphic = fieldBackground;
        codeField.textComponent = UIKit.NewText(fieldBackground.transform, "", CodeFontSize, TextAnchor.MiddleCenter, Color.white);
        codeField.placeholder = UIKit.NewText(fieldBackground.transform, "Room code", CodeFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Stretch(codeField.textComponent.rectTransform);
        UIKit.Stretch(codeField.placeholder.rectTransform);

        createButton = UIKit.NewButton(parent, "Create room", () => Connect(true), UIKit.Green, ConnectFontSize);
        joinButton = UIKit.NewButton(parent, "Join room", () => Connect(false), UIKit.ButtonColor, ConnectFontSize);
        closeButton = UIKit.NewButton(parent, "< Home", Close);
        Place((RectTransform)createButton.transform, ConnectRowY, ConnectButtonSize, -ConnectX);
        Place((RectTransform)joinButton.transform, ConnectRowY, ConnectButtonSize, ConnectX);
        UIKit.Place((RectTransform)closeButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Edge, -Edge), BackButtonSize);

        status = UIKit.NewText(parent, "Both players choose the same heist first.", StatusFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        Place(status.rectTransform, StatusY, StatusSize);
        MarkLevel();
        SetControls(true);
        DontDestroyOnLoad(gameObject);
        SceneManager.activeSceneChanged += OnSceneChanged;
    }

    void SelectLevel(LevelInfo chosen)
    {
        level = chosen;
        MarkLevel();
        SetControls(true);
        status.text = $"{level.title}: create a room, or enter the code of a {level.title} room.";
    }

    void MarkLevel()
    {
        for (int i = 0; i < levels.Length; i++)
            heistButtons[i].GetComponent<Outline>().enabled = levels[i] == level;
    }

    async void Connect(bool create)
    {
        if (runner != null || closing || level == null) return;

        roomCode = create
            ? Guid.NewGuid().ToString("N").Substring(0, CodeLength).ToUpperInvariant()
            : codeField.text.Trim().ToUpperInvariant();
        if (roomCode.Length != CodeLength || roomCode.Any(c => !Uri.IsHexDigit(c)))
        {
            status.text = "Enter the eight-character room code.";
            return;
        }

        if (!PhotonAppSettings.TryGetGlobal(out var settings) ||
            string.IsNullOrWhiteSpace(settings.AppSettings?.AppIdFusion))
        {
            status.text = "Set the Fusion App ID in PhotonAppSettings before connecting.";
            return;
        }

        var appSettings = settings.AppSettings.GetCopy();
        if (string.IsNullOrWhiteSpace(appSettings.FixedRegion)) appSettings.FixedRegion = DefaultRegion;

        SetControls(false);
        status.text = "Connecting to Photon...";
        var runnerObject = new GameObject("Heist Fusion Runner");
        DontDestroyOnLoad(runnerObject);
        runner = runnerObject.AddComponent<NetworkRunner>();
        try
        {
            var args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = SessionPrefix + level.sceneName + "-" + roomCode,
                PlayerCount = PlayerLimit,
                IsVisible = false,
                CustomPhotonAppSettings = appSettings,
                EnableClientSessionCreation = create
            };
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            var realtime = new Photon.Realtime.RealtimeClient();
            realtime.RealtimePeer.SocketImplementationConfig[Photon.Client.ConnectionProtocol.WebSocketSecure] =
                typeof(WindowsPhotonWebSocket);
            args.RealtimeClient = realtime;
#endif
            if (NetworkProjectConfig.Global.PeerMode == NetworkProjectConfig.PeerModes.Multiple)
            {
                var sceneInfo = new NetworkSceneInfo();
                sceneInfo.AddSceneRef(SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex), LoadSceneMode.Additive);
                args.Scene = sceneInfo;
                var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();
                sceneManager.IsSceneTakeOverEnabled = false;
                args.SceneManager = sceneManager;
            }
            var result = await runner.StartGame(args);
            if (!result.Ok)
            {
                await StopRunner();
                ShowConnectionError(result.ShutdownReason switch
                {
                    ShutdownReason.GameNotFound => $"There is no {level.title} room with this code. Check the code and the heist.",
                    ShutdownReason.GameIsFull or ShutdownReason.GameClosed => "This room already has two players.",
                    _ => "Could not connect: " + result.ShutdownReason
                });
                return;
            }
            connected = true;
            if (panel != null)
            {
                codeField.text = roomCode;
                status.text = $"{level.title} room code: {roomCode}. Waiting for the other player...";
                closeButton.interactable = true;
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            await StopRunner();
            ShowConnectionError("Could not connect to Photon.");
        }
    }

    void Update()
    {
        if (closing || !connected || selectingCrew || runner == null || !runner.IsRunning ||
            !runner.SessionInfo.IsValid || runner.ActivePlayers.Count() != PlayerLimit) return;

        selectingCrew = true;
        bool host = runner.IsSharedModeMasterClient;
        if (host) runner.SessionInfo.IsOpen = false;
        if (panel == null) return;
        crewSelection = gameObject.AddComponent<OnlineCrewSelection>();
        crewSelection.Configure(runner, host ? level : null, ShowCrewSelection, EnterHeist);
        if (host) ShowCrewSelection(level);
        else status.text = "Waiting for the host's heist...";
    }

    void ShowCrewSelection(LevelInfo chosen)
    {
        if (panel == null) return;
        foreach (Transform child in panel.transform) Destroy(child.gameObject);
        gameObject.AddComponent<TeamSelectScreen>().OpenOnline(panel.transform, chosen, crewSelection, Close);
    }

    void EnterHeist(LevelInfo chosen, int hostCrew, int guestCrew)
    {
        level = chosen;
        var roles = CharacterCatalog.All.Where(info => ((hostCrew | guestCrew) & OnlineCrewSelection.RoleBit(info.role)) != 0)
            .Select(info => info.role).ToArray();
        gameObject.AddComponent<HeistCoop>().Configure(runner, hostCrew, roles);
        session.ChooseLevel(level);
        session.IsOnlineHeist = true;
        session.SetCrew(roles);
        Destroy(panel);
        SceneFlow.ShowLevel(level);
    }

    void OnSceneChanged(Scene previous, Scene next)
    {
        if (level == null || next.name != level.sceneName) Close();
    }

    async void Close()
    {
        if (closing) return;
        closing = true;
        if (panel != null) Destroy(panel);
        await StopRunner();
        Destroy(gameObject);
    }

    async System.Threading.Tasks.Task StopRunner()
    {
        NetworkRunner connection = runner;
        runner = null;
        if (connection == null) return;
        try { await connection.Shutdown(); }
        catch (Exception error) { Debug.LogException(error); }
        if (connection != null) Destroy(connection.gameObject);
    }

    void ShowConnectionError(string message)
    {
        if (panel == null) return;
        status.text = message;
        SetControls(true);
    }

    void SetControls(bool available)
    {
        closeButton.interactable = available;
        codeField.interactable = createButton.interactable = joinButton.interactable = available && level != null;
        foreach (Button button in heistButtons) button.interactable = available;
    }

    void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;

    static void Place(RectTransform rect, float y, Vector2 size, float x = 0f) =>
        UIKit.Place(rect, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(x, y), size);
}
