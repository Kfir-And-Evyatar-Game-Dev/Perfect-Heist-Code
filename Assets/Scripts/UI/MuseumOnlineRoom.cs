using System;
using System.Linq;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Connects two players to the museum pilot through a private Fusion room.</summary>
public sealed class MuseumOnlineRoom : MonoBehaviour
{
    const string MuseumScene = "Museum";
    const int PlayerLimit = 2;
    const int CodeLength = 8;

    HeistSession session;
    NetworkRunner runner;
    GameObject panel;
    InputField codeField;
    Text status;
    Button createButton, joinButton, closeButton;
    string roomCode;
    bool connected, enteringMuseum, closing;

    public void Open(Transform canvas, HeistSession heistSession)
    {
        session = heistSession;
        var background = UIKit.NewImage("Museum Online", canvas, UIKit.Background);
        UIKit.Stretch(background.rectTransform);
        panel = background.gameObject;
        Transform parent = background.transform;

        Text title = UIKit.NewText(parent, "Museum Online", 68, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        Place(title.rectTransform, 220, 760, 100);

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

        status = UIKit.NewText(parent, "Create a room or enter the other player's code.",
            29, TextAnchor.MiddleCenter, UIKit.Muted);
        Place(status.rectTransform, -105, 900, 85);
        DontDestroyOnLoad(gameObject);
        SceneManager.activeSceneChanged += OnSceneChanged;
    }

    async void Connect(bool create)
    {
        if (runner != null || closing) return;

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

        SetControls(false);
        status.text = "Connecting to Photon...";
        var runnerObject = new GameObject("Museum Fusion Runner");
        DontDestroyOnLoad(runnerObject);
        runner = runnerObject.AddComponent<NetworkRunner>();
        try
        {
            var args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = "museum-v2-" + roomCode,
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
        if (closing || !connected || enteringMuseum || runner == null || !runner.IsRunning ||
            !runner.SessionInfo.IsValid || runner.ActivePlayers.Count() != PlayerLimit) return;

        enteringMuseum = true;
        if (runner.IsSharedModeMasterClient) runner.SessionInfo.IsOpen = false;
        if (SceneManager.GetActiveScene().name == MuseumScene) return;
        var museum = LevelInfo.All.First(level => level.sceneName == MuseumScene);
        gameObject.AddComponent<MuseumCoop>().Configure(runner);
        session.ChooseLevel(museum);
        session.MuseumOnline = true;
        session.SetCrew(new[] { CharacterRole.Hacker, CharacterRole.Burglar, CharacterRole.Technician });
        Destroy(panel);
        SceneFlow.ShowLevel(museum);
    }

    void OnSceneChanged(Scene previous, Scene next)
    {
        if (next.name != MuseumScene) Close();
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
    }

    void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;

    static void Place(RectTransform rect, float y, float width, float height, float x = 0f) =>
        UIKit.Place(rect, Vector2.one * .5f, Vector2.one * .5f, new Vector2(x, y), new Vector2(width, height));
}
