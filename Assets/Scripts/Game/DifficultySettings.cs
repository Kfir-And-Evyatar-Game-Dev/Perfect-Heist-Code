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

    public float CameraRadius { get => cameraRadius; set => cameraRadius = value; }
    public float SecondsToCapture { get => secondsToCapture; set => secondsToCapture = value; }
    public float GuardChaseSpeed { get => guardChaseSpeed; set => guardChaseSpeed = value; }
    public float RunTimeLimit { get => runTimeLimit; set => runTimeLimit = value; }
    public float CameraDisableSeconds { get => cameraDisableSeconds; set => cameraDisableSeconds = value; }

    /// <summary>True when being seen raises an alarm with a timer, instead of ending the run at once.</summary>
    public bool UsesAlarm => secondsToCapture > 0f;
}
