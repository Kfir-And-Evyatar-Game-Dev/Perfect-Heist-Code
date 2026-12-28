using System;
using System.Linq;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Connects two players to a heist through a private Fusion room.</summary>
public sealed class OnlineHeistRoom : MonoBehaviour
{
    LevelInfo level;
    OnlineCrewSelection crewSelection;
    readonly System.Collections.Generic.List<Button> heistButtons = new();
    const int PlayerLimit = 2;
    const int CodeLength = 8;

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

        Text title = UIKit.NewText(parent, "Online co-op", 68, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        Place(title.rectTransform, 310, 760, 100);

        LevelInfo[] levels = LevelInfo.All.Where(candidate => !candidate.isTutorial).ToArray();
        for (int i = 0; i < levels.Length; i++)
        {
            LevelInfo candidate = levels[i];
            Button button = UIKit.NewButton(parent, candidate.title, () => SelectLevel(candidate), UIKit.ButtonColor, 28);
            Place((RectTransform)button.transform, 195, 260, 65, (i - (levels.Length - 1) / 2f) * 285);
            heistButtons.Add(button);
        }
        SelectLevel(levels[0]);

        Image fieldBackground = UIKit.NewImage("Room code", parent, UIKit.Card);
        Place(fieldBackground.rectTransform, 95, 500, 76);
        codeField = fieldBackground.gameObject.AddComponent<InputField>();
        codeField.characterLimit = CodeLength;
        codeField.contentType = InputField.ContentType.Alphanumeric;
        codeField.targetGraphic = fieldBackground;
        codeField.textComponent = UIKit.NewText(fieldBackground.transform, "", 36, TextAnchor.MiddleCenter, Color.white);
        codeField.placeholder = UIKit.NewText(fieldBackground.transform, "Room code", 36, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Stretch(codeField.textComponent.rectTransform);
        UIKit.Stretch(codeField.placeholder.rectTransform);

        createButton = UIKit.NewButton(parent, "Create room", () => Connect(true), UIKit.Green, 32);
        joinButton = UIKit.NewButton(parent, "Join room", () => Connect(false), UIKit.ButtonColor, 32);
        closeButton = UIKit.NewButton(parent, "Back", Close, UIKit.ButtonColor, 30);
        Place((RectTransform)createButton.transform, -12, 240, 70, -130);
        Place((RectTransform)joinButton.transform, -12, 240, 70, 130);
        Place((RectTransform)closeButton.transform, -200, 180, 62);

        status = UIKit.NewText(parent, "Choose a heist to create a room, or enter a code to join.",
            29, TextAnchor.MiddleCenter, UIKit.Muted);
        Place(status.rectTransform, -105, 900, 85);
        DontDestroyOnLoad(gameObject);
        SceneManager.activeSceneChanged += OnSceneChanged;
    }

    void SelectLevel(LevelInfo chosen)
    {
        level = chosen;
        int i = 0;
        foreach (LevelInfo candidate in LevelInfo.All.Where(candidate => !candidate.isTutorial))
        {
            Button button = heistButtons[i++];
            button.image.color = candidate == level ? UIKit.Green : UIKit.ButtonColor;
        }
    }

    async void Connect(bool create)
    {
        if (runner != null || closing) return;

        if (!create) level = null;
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
        if (string.IsNullOrWhiteSpace(appSettings.FixedRegion)) appSettings.FixedRegion = "eu";

        if (create && level == null) SelectLevel(LevelInfo.All.First(candidate => !candidate.isTutorial));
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
                SessionName = "heist-v4-" + roomCode,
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
                ShowConnectionError("Could not connect: " + result.ShutdownReason);
                return;
            }
            connected = true;
            if (panel != null)
            {
                codeField.text = roomCode;
                status.text = $"Share room code {roomCode}. Waiting for the other player...";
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
        codeField.interactable = createButton.interactable = joinButton.interactable = closeButton.interactable = available;
        foreach (Button button in heistButtons) button.interactable = available;
    }

    void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;

    static void Place(RectTransform rect, float y, float width, float height, float x = 0f) =>
        UIKit.Place(rect, Vector2.one * .5f, Vector2.one * .5f, new Vector2(x, y), new Vector2(width, height));
}
