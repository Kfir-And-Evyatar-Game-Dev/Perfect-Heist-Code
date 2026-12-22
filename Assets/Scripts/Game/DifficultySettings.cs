using UnityEngine;

/// <summary>A clue to the safe code, written somewhere on the map (a note, a terminal screen, paintings).</summary>
[System.Serializable]
public class SafeClue
{
    [Tooltip("The cell to stand on or next to, to read it.")]
    public Vector2Int cell;
    [Tooltip("What the crew member reads there.")]
    public string text;
    [Tooltip("Where it is, in words (shown in the code window before it is found).")]
    public string place;
}

/// <summary>
/// The rules of one difficulty level (Level_Design.md, "DifficultySettings" table):
/// how strong the security is and how long every action takes. The map stays the same;
/// each level scene points its LevelSpawner at one of these assets.
/// </summary>
[CreateAssetMenu(menuName = "Perfect Heist/Difficulty Settings")]
public class DifficultySettings : ScriptableObject
{
    [Header("Security")]
    [Tooltip("Camera viewing radius in cells.")]
    [SerializeField, Min(0f)] float cameraRadius = 3f;

    [Tooltip("Seconds from the alarm until the crew is caught. 0 = being seen ends the run at once (tutorial).")]
    [SerializeField, Min(0f)] float secondsToCapture = 15f;

    [Tooltip("Guards' running speed after an alarm, in cells per second (walking is 2).")]
    [SerializeField, Min(0.1f)] float guardChaseSpeed = 2.5f;

    [Tooltip("Seconds every chasing guard stands frozen when the alarm goes off, before he starts running.")]
    [SerializeField, Min(0f)] float guardReactionSeconds = 1.5f;
    [Tooltip("How many guards run after the crew when the alarm goes off: the ones nearest to where someone was seen. 0 = all of them. The others keep their patrol.")]
    [SerializeField, Min(0)] int chasingGuards = 0;

    [Tooltip("Seconds from Run until the whole crew must be in the van. 0 = no limit.")]
    [SerializeField, Min(0f)] float runTimeLimit;

    [Header("Abilities (seconds)")]
    [SerializeField, Min(0f)] float cameraDisableSeconds = 8f;

    [Tooltip("Seconds the Burglar needs to pick a lock.")]
    [SerializeField, Min(0f)] float lockSecondsBurglar = 3f;

    [Tooltip("Seconds anyone else needs to pick a lock.")]
    [SerializeField, Min(0f)] float lockSecondsOthers = 8f;

    [Tooltip("Seconds the Technician needs to open a service door.")]
    [SerializeField, Min(0f)] float serviceDoorSeconds = 2f;

    [Tooltip("How long a laser stays off after the Technician cuts it.")]
    [SerializeField, Min(0f)] float laserOffSeconds = 8f;

    [Tooltip("Seconds at a security terminal to switch every laser off for good.")]
    [SerializeField, Min(0f)] float terminalSeconds = 3f;

    [Tooltip("How long the Impostor keeps a guard talking (he stops and looks only at her).")]
    [SerializeField, Min(0f)] float distractSeconds = 6f;

    [Header("Safe (the diamond is locked in it)")]
    [Tooltip("Off = the diamond lies free (tutorial).")]
    [SerializeField] bool hasSafe = true;

    [Tooltip("Seconds the Burglar needs to crack the safe when it has no code.")]
    [SerializeField, Min(0f)] float safeSecondsBurglar = 4f;

    [Tooltip("Seconds anyone else needs to crack the safe when it has no code.")]
    [SerializeField, Min(0f)] float safeSecondsOthers = 10f;

    [Tooltip("Seconds to type the code in.")]
    [SerializeField, Min(0f)] float codeSeconds = 2f;

    [Tooltip("The safe's code. Empty = no code, it is cracked instead. A wrong code sets off the alarm.")]
    [SerializeField] string safeCode = "";

    [Tooltip("Where the clues to the code are. A clue shows in the code window only if someone in the crew passed by it earlier in the plan.")]
    [SerializeField] SafeClue[] clues = new SafeClue[0];

    public bool HasSafe { get => hasSafe; set => hasSafe = value; }
    public float SafeSecondsBurglar { get => safeSecondsBurglar; set => safeSecondsBurglar = value; }
    public float SafeSecondsOthers { get => safeSecondsOthers; set => safeSecondsOthers = value; }
    public float CodeSeconds { get => codeSeconds; set => codeSeconds = value; }
    public string SafeCode { get => safeCode; set => safeCode = value; }
    public SafeClue[] Clues { get => clues; set => clues = value; }
    public bool NeedsCode => !string.IsNullOrEmpty(safeCode);

    public float CameraRadius { get => cameraRadius; set => cameraRadius = value; }
    public float LockSecondsBurglar { get => lockSecondsBurglar; set => lockSecondsBurglar = value; }
    public float LockSecondsOthers { get => lockSecondsOthers; set => lockSecondsOthers = value; }
    public float ServiceDoorSeconds { get => serviceDoorSeconds; set => serviceDoorSeconds = value; }
    public float LaserOffSeconds { get => laserOffSeconds; set => laserOffSeconds = value; }
    public float TerminalSeconds { get => terminalSeconds; set => terminalSeconds = value; }
    public float DistractSeconds { get => distractSeconds; set => distractSeconds = value; }
    public float SecondsToCapture { get => secondsToCapture; set => secondsToCapture = value; }
    public float GuardChaseSpeed { get => guardChaseSpeed; set => guardChaseSpeed = value; }
    public float GuardReactionSeconds { get => guardReactionSeconds; set => guardReactionSeconds = value; }
    public int ChasingGuards { get => chasingGuards; set => chasingGuards = value; }
    public float RunTimeLimit { get => runTimeLimit; set => runTimeLimit = value; }
    public float CameraDisableSeconds { get => cameraDisableSeconds; set => cameraDisableSeconds = value; }

    /// <summary>True when being seen raises an alarm with a timer, instead of ending the run at once.</summary>
    public bool UsesAlarm => secondsToCapture > 0f;
}
