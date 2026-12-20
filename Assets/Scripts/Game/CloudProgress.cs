using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;

/// <summary>Account-specific progress and completed run records in Unity Cloud Save.</summary>
public static class CloudProgress
{
    const string TutorialKey = "tutorial_completed";
    const string UsernameKey = "username";
    static Dictionary<string, object> pending = new Dictionary<string, object>();
    static Task flushTask;
    public static bool Ready { get; private set; }
    public static bool TutorialCompleted { get; private set; }
    public static string Username { get; private set; }
    public static string Status { get; private set; } = "";
    static string QueueKey => "CloudPending_" + AuthenticationService.Instance.PlayerId;

    [Serializable]
    sealed class RunRecord
    {
        public string id, level, utc, crew, reason;
        public int attempt, stars;
        public float seconds;
        public bool success, alarm;
    }

    [Serializable]
    sealed class PendingRecord
    {
        public string key, value;
    }

    [Serializable]
    sealed class PendingQueue
    {
        public List<PendingRecord> items = new List<PendingRecord>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        Ready = false;
        TutorialCompleted = false;
        Username = null;
        Status = "";
        pending.Clear();
        flushTask = null;
    }

    public static async Task Login(string username, string password, bool register)
    {
        await UnityServices.InitializeAsync();
        var auth = AuthenticationService.Instance;
        if (auth.IsSignedIn) auth.SignOut();
        auth.ClearSessionToken();
        try
        {
            if (register) await auth.SignUpWithUsernamePasswordAsync(username, password);
            else await auth.SignInWithUsernamePasswordAsync(username, password);

            var data = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { TutorialKey, UsernameKey });
            TutorialCompleted = data.TryGetValue(TutorialKey, out var tutorial)
                && tutorial.Value.GetAs<bool>();
            Username = username;
            pending.Clear();
            string saved = PlayerPrefs.GetString(QueueKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                var queue = JsonUtility.FromJson<PendingQueue>(saved);
                foreach (var item in queue.items)
                    pending[item.key] = item.key == TutorialKey ? (object)true : item.value;
            }
            TutorialCompleted |= pending.ContainsKey(TutorialKey);
            Ready = true;
            pending[UsernameKey] = username;
            PersistQueue();
            await Flush();
        }
        catch
        {
            Ready = false;
            Username = null;
            if (auth.IsSignedIn) auth.SignOut();
            auth.ClearSessionToken();
            throw;
        }
    }

    public static void CompleteTutorial()
    {
        if (!Ready) return;
        TutorialCompleted = true;
        pending[TutorialKey] = true;
        PersistQueue();
        _ = Flush();
    }

    public static void RecordRun(HeistSession session, float seconds, bool success, bool alarm, string reason)
    {
        if (!Ready || session == null) return;
        var record = new RunRecord
        {
            id = Guid.NewGuid().ToString("N"),
            level = session.CurrentLevel.sceneName,
            utc = DateTime.UtcNow.ToString("o"),
            crew = string.Join(", ", session.Team),
            reason = reason,
            attempt = session.Attempts,
            seconds = seconds,
            success = success,
            alarm = alarm,
            stars = success ? StarRating.Stars(Mathf.Max(1, session.Attempts), alarm) : 0
        };
        pending["run_" + record.id] = JsonUtility.ToJson(record);
        if (success && session.CurrentLevel.isTutorial)
        {
            TutorialCompleted = true;
            pending[TutorialKey] = true;
        }
        PersistQueue();
        _ = Flush();
    }

    static void PersistQueue()
    {
        var queue = new PendingQueue();
        foreach (var pair in pending)
            queue.items.Add(new PendingRecord { key = pair.Key, value = pair.Value.ToString() });
        PlayerPrefs.SetString(QueueKey, JsonUtility.ToJson(queue));
        PlayerPrefs.Save();
    }

    public static Task Flush()
    {
        if (!Ready) return Task.CompletedTask;
        if (flushTask != null && !flushTask.IsCompleted) return flushTask;
        flushTask = FlushPending();
        return flushTask;
    }

    static async Task FlushPending()
    {
        try
        {
            while (pending.Count > 0)
            {
                var batch = new Dictionary<string, object>();
                foreach (var pair in pending)
                {
                    batch.Add(pair.Key, pair.Value);
                    if (batch.Count == 20) break;
                }
                Status = "Saving to cloud...";
                await CloudSaveService.Instance.Data.Player.SaveAsync(batch);
                var verified = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string>(batch.Keys));
                foreach (var pair in batch)
                {
                    if (!verified.TryGetValue(pair.Key, out var item))
                        throw new InvalidOperationException("Cloud record was not found after saving.");
                    bool matches = pair.Value is bool flag
                        ? item.Value.GetAs<bool>() == flag
                        : item.Value.GetAs<string>() == (string)pair.Value;
                    if (!matches) throw new InvalidOperationException("Cloud record differs from saved value.");
                }
                foreach (var pair in batch)
                    if (pending.TryGetValue(pair.Key, out var current) && Equals(current, pair.Value))
                        pending.Remove(pair.Key);
                PersistQueue();
            }
            Status = "Cloud saved and verified";
        }
        catch (Exception ex)
        {
            Status = "Cloud unavailable - results queued. Retry from the main menu.";
            Debug.LogWarning("Cloud save failed: " + ex.GetType().Name);
        }
    }

    public static async Task Logout()
    {
        await Flush();
        AuthenticationService.Instance.SignOut();
        AuthenticationService.Instance.ClearSessionToken();
        Ready = false;
        TutorialCompleted = false;
        Username = null;
        pending.Clear();
        Status = "";
    }
}
