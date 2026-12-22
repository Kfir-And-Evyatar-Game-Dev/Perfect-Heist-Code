using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models.Data.Player;
using Unity.Services.Core;
using UnityEngine;

/// <summary>Account-specific progress and completed run records in Unity Cloud Save.</summary>
public static class CloudProgress
{
    const string TutorialKey = "tutorial_completed";
    const string OpeningKey = "opening_seen";
    const string GuidesKey = "guides_skipped";
    const string UsernameKey = "username";
    const string RunPrefix = "run_";
    const int MaxKeysPerSave = 20;   // Cloud Save accepts at most 20 keys in one SaveAsync call
    static Dictionary<string, object> pending = new Dictionary<string, object>();
    static readonly Dictionary<string, LevelResult> results = new Dictionary<string, LevelResult>();
    static Task flushTask;
    public static bool Ready { get; private set; }
    public static bool TutorialCompleted { get; private set; }
    public static bool OpeningSeen { get; private set; }
    public static bool GuidesSkipped { get; private set; }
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

    /// <summary>What an account has done in one level, added up from its saved run records.</summary>
    public sealed class LevelResult
    {
        public int Runs, BestStars;
        public List<CharacterRole> LastCrew = new List<CharacterRole>();
        internal string LastUtc = "";
    }

    /// <summary>The signed-in player's results in this level, or null if it was never played.</summary>
    public static LevelResult ResultOf(LevelInfo level) =>
        Ready && results.TryGetValue(level.sceneName, out LevelResult result) ? result : null;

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
        ForgetPlayer();
        flushTask = null;
    }

    /// <summary>Clears the player from memory only. What was saved stays in the account.</summary>
    static void ForgetPlayer()
    {
        Ready = false;
        TutorialCompleted = OpeningSeen = GuidesSkipped = false;
        Username = null;
        Status = "";
        pending.Clear();
        results.Clear();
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

            ForgetPlayer();
            var data = await CloudSaveService.Instance.Data.Player.LoadAllAsync(new LoadAllOptions());
            bool Saved(string key) => data.TryGetValue(key, out var item) && item.Value.GetAs<bool>();
            TutorialCompleted = Saved(TutorialKey);
            OpeningSeen = Saved(OpeningKey);
            GuidesSkipped = Saved(GuidesKey);
            Username = username;
            string saved = PlayerPrefs.GetString(QueueKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                var queue = JsonUtility.FromJson<PendingQueue>(saved);
                foreach (var item in queue.items)
                    pending[item.key] = IsFlag(item.key) ? (object)bool.Parse(item.value) : item.value;
            }
            TutorialCompleted |= pending.ContainsKey(TutorialKey);
            OpeningSeen |= pending.ContainsKey(OpeningKey);
            if (pending.TryGetValue(GuidesKey, out object waiting)) GuidesSkipped = (bool)waiting;

            // The run records rebuild the results. One that is both saved and still waiting counts once.
            foreach (var pair in data)
                if (pair.Key.StartsWith(RunPrefix) && !pending.ContainsKey(pair.Key)) AddResult(pair.Value.Value.GetAs<string>());
            foreach (var pair in pending)
                if (pair.Key.StartsWith(RunPrefix)) AddResult((string)pair.Value);
            Ready = true;
            pending[UsernameKey] = username;
            PersistQueue();
            await Flush();
        }
        catch
        {
            ForgetPlayer();
            if (auth.IsSignedIn) auth.SignOut();
            auth.ClearSessionToken();
            throw;
        }
    }

    public static void CompleteTutorial()
    {
        if (!Ready) return;
        TutorialCompleted = true;
        SaveFlag(TutorialKey);
    }

    static bool IsFlag(string key) => key == TutorialKey || key == OpeningKey || key == GuidesKey;

    static void SaveFlag(string key, bool value = true)
    {
        pending[key] = value;
        PersistQueue();
        _ = Flush();
    }

    /// <summary>Adds one saved run to the results of its level.</summary>
    static void AddResult(string json)
    {
        var record = JsonUtility.FromJson<RunRecord>(json);
        if (record == null || string.IsNullOrEmpty(record.level)) return;
        if (!results.TryGetValue(record.level, out LevelResult result))
            results[record.level] = result = new LevelResult();
        result.Runs++;
        result.BestStars = Mathf.Max(result.BestStars, record.stars);

        // The records are not in order; their UTC times sort as plain text.
        if (string.CompareOrdinal(record.utc, result.LastUtc) < 0) return;
        result.LastUtc = record.utc;
        result.LastCrew.Clear();
        foreach (string name in record.crew.Split(','))
            if (Enum.TryParse(name.Trim(), out CharacterRole role)) result.LastCrew.Add(role);
    }

    /// <summary>Remembers in this account that its player has watched (or skipped) the opening story.</summary>
    public static void SeeOpening()
    {
        if (!Ready) return;
        OpeningSeen = true;
        SaveFlag(OpeningKey);
    }

    /// <summary>Remembers in this account whether its player pressed "Skip tutorial" (true) or "Show guide" (false).</summary>
    public static void SetGuidesSkipped(bool skipped)
    {
        if (!Ready) return;
        GuidesSkipped = skipped;
        SaveFlag(GuidesKey, skipped);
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
        string json = JsonUtility.ToJson(record);
        pending[RunPrefix + record.id] = json;
        AddResult(json);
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
                    if (batch.Count == MaxKeysPerSave) break;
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
        ForgetPlayer();
    }
}
