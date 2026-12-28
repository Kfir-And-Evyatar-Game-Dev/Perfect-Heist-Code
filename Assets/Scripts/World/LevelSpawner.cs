using System.Collections.Generic;
using UnityEngine;

/// <summary>A guard's patrol: the guard starts on its number in the layout and walks to patrolEnd and back.</summary>
[System.Serializable]
public class GuardRoute
{
    [Tooltip("The guard's number in the layout: 1, 2 or 3.")]
    public int guardNumber = 1;
    public Vector2Int patrolEnd = new Vector2Int(6, 4);
    [Tooltip("Seconds for a full round trip.")]
    public float period = 8f;
    public Vector2 stationaryFacing = Vector2.up;
    public bool visitStorage;
    public Vector2Int storageCell;
    [Min(0f)] public float storageDwell;
}

/// <summary>
/// Reads the MapBuilder layout and creates an instance of the right prefab on
/// every special character: '&' camera, '1'-'3' guard, '$' diamond, 'X' exit,
/// 'P' team start, 'L' locked door, 'S' service door, 'V' vent, 'Z' laser,
/// 'T' security terminal, 'W' double gate with its two panels 'p', 'G' grate, 'E' exit door that opens from inside. Then hands everything to the RunClock.
/// </summary>
public class LevelSpawner : MonoBehaviour
{
    [SerializeField] MapBuilder map;
    [SerializeField] RunClock clock;

    [Header("Prefabs")]
    [SerializeField] Character characterPrefab;
    [SerializeField] Guard guardPrefab;
    [SerializeField] SecurityCamera cameraPrefab;
    [SerializeField] Diamond diamondPrefab;
    [SerializeField] ExitZone exitPrefab;

    [Header("Level settings")]
    [Tooltip("The rules of this level: camera radius, alarm timer, ability times (Assets/Settings/Difficulty).")]
    [SerializeField] DifficultySettings difficulty;

    [Tooltip("FOR TESTING ONLY: no cameras, guards or lasers, so the crew can walk straight to the safe. Turn it off before a build.")]
    [SerializeField] bool securityOffForTesting;
    [SerializeField] List<GuardRoute> guardRoutes = new List<GuardRoute> { new GuardRoute() };

    [Header("Team")]
    [SerializeField]
    List<CharacterData> team = new List<CharacterData>
    {
        new CharacterData { displayName = "Hacker", role = CharacterRole.Hacker },
        new CharacterData { displayName = "Sneak",  role = CharacterRole.Sneak },
    };

    [Tooltip("Pixels per cell for crew members drawn from their menu portrait (the map sprites use 350).")]
    [SerializeField, Min(1f)] float portraitPixelsPerCell = 350f;

    [Tooltip("Give the team the correct tutorial plan (the \"Show me\" solution). Press Run to try it.")]
    [SerializeField] bool useDemoPlan = true;

    readonly List<Character> characters = new List<Character>();
    readonly List<Guard> guards = new List<Guard>();
    readonly List<SecurityCamera> cameras = new List<SecurityCamera>();
    readonly List<Diamond> diamonds = new List<Diamond>();
    readonly List<ExitZone> vans = new List<ExitZone>();

    public List<Character> Characters => characters;
    public List<SecurityCamera> Cameras => cameras;
    public List<Guard> Guards => guards;
    public List<ExitZone> Vans => vans;
    public MapBuilder Map => map;
    public RunClock Clock => clock;
    public DifficultySettings Difficulty => difficulty;

    /// <summary>Doors, lasers, terminals and guards: what the crew's commands act on.</summary>
    public HeistWorld World { get; private set; }

    /// <summary>The player's choices from the menus. Given by ScreenBootstrap; null when the scene is started in a test.</summary>
    public HeistSession Session { get; set; }
    /// <summary>How long "Camera off" lasts, including the live event bonus (LiveConfig).</summary>
    public float CameraOffSeconds => difficulty.CameraDisableSeconds + (Session?.IsOnlineHeist == true ? 0 : LiveConfig.Current.ActiveCameraOffBonusSeconds);

    /// <summary>The camera viewing radius, including the live event multiplier (LiveConfig).</summary>
    public float CameraRadius => difficulty.CameraRadius * (Session?.IsOnlineHeist == true ? 1 : LiveConfig.Current.ActiveCameraRadiusMultiplier);

    void Start()
    {
        map.EnableWallCollisions3D();
        World = new HeistWorld(difficulty) { Map = map, Now = () => clock.CurrentTime };
        Spawn();
        World.Guards.AddRange(guards);
        foreach (Guard g in guards) g.World = World;
        World.Crew.AddRange(characters);
        World.Cameras.AddRange(cameras);
        foreach (var (cell, wallLeftAndRight) in SwingDoor.FindDoorways(map))
            World.SwingDoors.Add(SwingDoor.Create(transform, map, this, cell, wallLeftAndRight));
        if (useDemoPlan) ApplyDemoPlan();
        clock.SetActors(characters, guards, cameras, diamonds, vans);
        clock.SetDifficulty(difficulty);
        clock.SetWorld(World);
        if (difficulty.Clues != null)
            foreach (SafeClue clue in difficulty.Clues) ClueNoteView.Create(transform, clue, World, characters, clock);
        World.RaiseAlarm = clock.ReportDetected;
        clock.ResetToPlanning();
    }

    void Spawn()
    {
        Vector2Int start = Vector2Int.zero;

        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                Vector3 pos = map.DocToWorld(cell);
                char ch = map.CharAt(x, y);

                switch (ch)
                {
                    case '&':
                        if (securityOffForTesting) break;
                        SecurityCamera cam = Instantiate(cameraPrefab, pos, Quaternion.identity, transform);
                        cam.Init(map, cell, CameraRadius, clock);
                        cameras.Add(cam);
                        break;

                    case '1':
                    case '2':
                    case '3':
                        if (securityOffForTesting) break;
                        int number = ch - '0';
                        GuardRoute route = guardRoutes.Find(r => r.guardNumber == number)
                                           ?? new GuardRoute { guardNumber = number, patrolEnd = cell };
                        Guard guard = Instantiate(guardPrefab, pos, Quaternion.identity, transform);
                        guard.name = $"Guard G{number}";
                        guard.Init(map, cell, route);
                        guards.Add(guard);
                        break;

                    case '$':
                        diamonds.Add(Instantiate(diamondPrefab, pos, Quaternion.identity, transform));
                        World.DiamondCell = cell;
                        if (difficulty.HasSafe)
                        {
                            World.Safe = new Safe(cell, difficulty.SafeCode);
                            SafeView.Create(transform, map, World.Safe, clock);
                        }
                        break;

                    case 'X':
                        ExitZone van = Instantiate(exitPrefab, pos, Quaternion.identity, transform);
                        van.Init(map);
                        vans.Add(van);
                        break;

                    case 'P':
                        start = cell;
                        break;

                    case 'L': AddDoor(cell, DoorKind.Lock); break;
                    case 'S': AddDoor(cell, DoorKind.Service); break;
                    case 'V': AddDoor(cell, DoorKind.Vent); break;
                    case 'Z': if (!securityOffForTesting) AddDoor(cell, DoorKind.Laser); break;
                    case 'T': World.Terminals.Add(cell); break;
                    case 'W': AddDoor(cell, DoorKind.DualGate); break;
                    case 'G': AddDoor(cell, DoorKind.Grate); break;
                    case 'E': AddDoor(cell, DoorKind.Exit); break;
                    case 'p': World.Panels.Add(cell); break;
                }
            }
        }

        List<CharacterData> crew = ChosenCrew();
        for (int i = 0; i < crew.Count; i++)
        {
            // Stand side by side so each one can be tapped: the last one on 'P', the others to its left.
            Vector2Int cell = start + new Vector2Int(i - (crew.Count - 1), 0);
            if (!map.IsWalkable(cell)) cell = start;

            Character c = Instantiate(characterPrefab, map.DocToWorld(cell), Quaternion.identity, transform);
            c.Init(map, crew[i], cell, World);
            characters.Add(c);
        }
    }

    void AddDoor(Vector2Int cell, DoorKind kind)
    {
        var door = new GameObject().AddComponent<Door>();
        door.transform.SetParent(transform, false);
        door.Init(map, cell, kind, clock, World);
        World.Doors.Add(door);
    }

    /// <summary>
    /// The crew picked on the crew screen (carried here by the HeistSession).
    /// When the scene is started directly in the editor, the Inspector team is used.
    /// </summary>
    List<CharacterData> ChosenCrew()
    {
        if (Session == null || Session.Team.Count == 0) return team;

        var crew = new List<CharacterData>();
        foreach (CharacterRole role in Session.Team)
        {
            CharacterData data = team.Find(d => d.role == role)
                                 ?? new CharacterData
                                 {
                                     role = role,
                                     displayName = CharacterCatalog.Get(role).name,
                                     sprite = MapSized(CharacterCatalog.Portrait(CharacterCatalog.Get(role))),
                                 };
            crew.Add(data);
        }
        return crew;
    }

    /// <summary>
    /// The menu portraits are imported large (100 pixels per unit) for the crew screen.
    /// On the map a character must fit one cell, like the map sprites (350 pixels per unit),
    /// so the same image is wrapped in a smaller sprite.
    /// </summary>
    Sprite MapSized(Sprite portrait)
    {
        if (portrait == null) return null;
        Vector2 pivot = new Vector2(portrait.pivot.x / portrait.rect.width, portrait.pivot.y / portrait.rect.height);
        return Sprite.Create(portrait.texture, portrait.rect, pivot, portraitPixelsPerCell);
    }

    /// <summary>
    /// The tutorial solution from the level design: the hacker switches the camera
    /// off at second 3, the sneak waits for the guard to turn its back, crosses,
    /// takes the diamond and both meet at the van.
    /// </summary>
    // The demo plan for the practice garage (cells of the garage map, seconds).
    const float DemoHackerWait = 3f, DemoSneakWait = 6f;
    static readonly Vector2Int DemoFirstRoom = new Vector2Int(3, 3), DemoDoor = new Vector2Int(7, 2);
    static readonly Vector2Int DemoSafeTop = new Vector2Int(9, 1), DemoSafeBottom = new Vector2Int(9, 4), DemoBeforeExit = new Vector2Int(8, 4);

    public void ApplyDemoPlan()
    {
        Character hacker = characters.Find(c => c.Role == CharacterRole.Hacker);
        Character sneak = characters.Find(c => c.Role == CharacterRole.Sneak);
        if (hacker == null || sneak == null || cameras.Count == 0)
        {
            Debug.LogWarning("Demo plan needs a Hacker, a Sneak and one camera.");
            return;
        }

        Vector2Int exit = FindCell('X');

        hacker.Plan.Clear();
        hacker.Plan.Add(new WaitCommand(DemoHackerWait));
        hacker.Plan.Add(new DisableCameraCommand(cameras[0], CameraOffSeconds));
        hacker.Plan.Add(new MoveCommand(exit));

        // The guard walks x=6 and sees 3 cells ahead, so column x=9 (3 cells away) is always safe.
        // Timing: cross the door while the camera is off (3-11) and the guard walks down,
        // take the diamond while its back is turned, then leave along x=9.
        sneak.Plan.Clear();
        sneak.Plan.Add(new MoveCommand(DemoFirstRoom));
        sneak.Plan.Add(new WaitCommand(DemoSneakWait));
        sneak.Plan.Add(new MoveCommand(DemoDoor));
        sneak.Plan.Add(new MoveCommand(FindCell('$')));
        sneak.Plan.Add(new PickupCommand());
        sneak.Plan.Add(new MoveCommand(DemoSafeTop));
        sneak.Plan.Add(new MoveCommand(DemoSafeBottom));
        sneak.Plan.Add(new MoveCommand(DemoBeforeExit));
        sneak.Plan.Add(new MoveCommand(exit));

        PlanLayout.PrepareAll(characters, World);
    }

    public Vector2Int FindCell(char ch)
    {
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (map.CharAt(x, y) == ch) return new Vector2Int(x, y);
        return Vector2Int.zero;
    }
}
