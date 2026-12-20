using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Live integration check. Run explicitly against the configured Unity Cloud project.</summary>
public class CloudAccountTests
{
    [UnityTest, Explicit]
    public IEnumerator RegisterSaveSignOutAndRestore()
    {
        string username = "test_" + Guid.NewGuid().ToString("N").Substring(0, 12);
        string password = "Test!" + Guid.NewGuid().ToString("N").Substring(0, 14);
        Task login = CloudProgress.Login(username, password, true);
        yield return Wait(login);
        Assert.IsTrue(CloudProgress.Ready);
        Assert.IsFalse(CloudProgress.TutorialCompleted);
        Assert.AreEqual("Cloud saved and verified", CloudProgress.Status);

        var session = ScriptableObject.CreateInstance<HeistSession>();
        session.ChooseLevel(LevelInfo.Tutorial);
        session.RecordAttempt();
        CloudProgress.RecordRun(session, 12.5f, false, true, "Cloud integration test: failed attempt");
        session.RecordAttempt();
        CloudProgress.RecordRun(session, 18.5f, true, false, "Cloud integration test: successful attempt");
        yield return Wait(CloudProgress.Flush());
        Assert.AreEqual("Cloud saved and verified", CloudProgress.Status);
        Assert.IsTrue(CloudProgress.TutorialCompleted);

        yield return Wait(CloudProgress.Logout());
        Assert.IsFalse(CloudProgress.Ready);
        yield return Wait(CloudProgress.Login(username, password, false));
        Assert.IsTrue(CloudProgress.TutorialCompleted, "Tutorial progress should be loaded from the cloud.");
        Assert.AreEqual("Cloud saved and verified", CloudProgress.Status);
        Debug.Log("Cloud integration verified: registration, two run records, sign-out, sign-in and restored tutorial. Test account: " + username);
        yield return Wait(CloudProgress.Logout());
        UnityEngine.Object.Destroy(session);
    }

    static IEnumerator Wait(Task task)
    {
        float deadline = Time.realtimeSinceStartup + 90f;
        while (!task.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(task.IsCompleted, "Cloud request timed out.");
        if (task.IsFaulted) Assert.Fail(task.Exception.ToString());
        Assert.IsFalse(task.IsCanceled);
    }
}
