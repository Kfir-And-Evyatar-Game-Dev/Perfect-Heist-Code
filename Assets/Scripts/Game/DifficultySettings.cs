using UnityEngine;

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
    [SerializeField, Min(0.1f)] float guardChaseSpeed = 3f;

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

    public float CameraRadius { get => cameraRadius; set => cameraRadius = value; }
    public float LockSecondsBurglar { get => lockSecondsBurglar; set => lockSecondsBurglar = value; }
    public float LockSecondsOthers { get => lockSecondsOthers; set => lockSecondsOthers = value; }
    public float ServiceDoorSeconds { get => serviceDoorSeconds; set => serviceDoorSeconds = value; }
    public float LaserOffSeconds { get => laserOffSeconds; set => laserOffSeconds = value; }
    public float TerminalSeconds { get => terminalSeconds; set => terminalSeconds = value; }
    public float DistractSeconds { get => distractSeconds; set => distractSeconds = value; }
    public float SecondsToCapture { get => secondsToCapture; set => secondsToCapture = value; }
    public float GuardChaseSpeed { get => guardChaseSpeed; set => guardChaseSpeed = value; }
    public float RunTimeLimit { get => runTimeLimit; set => runTimeLimit = value; }
    public float CameraDisableSeconds { get => cameraDisableSeconds; set => cameraDisableSeconds = value; }

    /// <summary>True when being seen raises an alarm with a timer, instead of ending the run at once.</summary>
    public bool UsesAlarm => secondsToCapture > 0f;
}
