using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A paper clue on the map (a fixture such as "Note"). When a crew member picks it up, the note
/// shrinks into that character's pocket and goes along with them. Worked out from run time
/// alone, so the planning preview and the run agree.
/// </summary>
public class ClueNoteView : MonoBehaviour
{
    const float PickSeconds = 1f;                       // PickupCommand's duration
    const float PocketScale = 0.22f;
    static readonly Vector2 PocketOffset = new Vector2(-0.18f, -0.15f); // world units from the character's middle

    SafeClue clue;
    HeistWorld world;
    IList<Character> crew;
    RunClock clock;
    Transform note;
    Vector3 homePosition, homeScale;

    public static void Create(Transform parent, SafeClue clue, HeistWorld world, IList<Character> crew, RunClock clock)
    {
        var view = new GameObject("Clue note").AddComponent<ClueNoteView>();
        view.transform.SetParent(parent, false);
        view.clue = clue;
        view.world = world;
        view.crew = crew;
        view.clock = clock;
    }

    void LateUpdate()
    {
        if (note == null && !FindNote()) return;

        float t = clock.CurrentTime;
        if (!world.FirstReading(clue, crew, out float when, out Character who) || t < when - PickSeconds)
        {
            note.position = homePosition;
            note.localScale = homeScale;
            note.gameObject.SetActive(true);
            return;
        }

        // From the table to the pocket while the pick-up lasts, then along with the character.
        float p = Mathf.Clamp01((t - (when - PickSeconds)) / PickSeconds);
        Vector3 pocket = who.transform.position + (Vector3)PocketOffset;
        note.position = Vector3.Lerp(homePosition, pocket, p);
        note.localScale = homeScale * Mathf.Lerp(1f, PocketScale, p);
        note.gameObject.SetActive(!who.Boarded);
    }

    /// <summary>The fixture drawn on the clue's cell, once the map has built it.</summary>
    bool FindNote()
    {
        if (clock == null || world == null) return false;
        var fixtures = FindFirstObjectByType<HeistMapFixtures>();
        if (fixtures == null) return false;
        note = fixtures.FixtureAt(clue.cell);
        if (note == null)
        {
            // Not a paper note (e.g. the code on the terminal's screen): it stays where it is,
            // so there is nothing to move and no reason to keep looking every frame.
            enabled = false;
            return false;
        }
        homePosition = note.position;
        homeScale = note.localScale;
        return true;
    }
}
