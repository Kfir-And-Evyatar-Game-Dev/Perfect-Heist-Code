using UnityEngine;

/// <summary>
/// The picture of the safe, drawn over the diamond while the safe is closed. It disappears
/// at the moment the plan opens the safe, in the planning preview and in the run alike.
/// </summary>
public class SafeView : MonoBehaviour
{
    const string ArtPath = "Fixtures/Vault";    // in Resources
    const float Size = 0.95f;                   // part of a cell
    const int SortingOrder = 4;                 // above the diamond and doors, below the crew

    Safe safe;
    RunClock clock;
    SpriteRenderer shape;

    public static SafeView Create(Transform parent, MapBuilder map, Safe safe, RunClock clock)
    {
        var view = new GameObject("Safe").AddComponent<SafeView>();
        view.transform.SetParent(parent, false);
        view.transform.position = map.DocToWorld(safe.Cell);
        view.safe = safe;
        view.clock = clock;

        view.shape = view.gameObject.AddComponent<SpriteRenderer>();
        view.shape.sprite = Resources.Load<Sprite>(ArtPath);
        if (view.shape.sprite == null) view.shape.sprite = map.WallLineSprite; // a plain square if the picture is missing
        view.shape.sortingOrder = SortingOrder;
        Vector2 s = view.shape.sprite != null ? (Vector2)view.shape.sprite.bounds.size : Vector2.one;
        float scale = Size / Mathf.Max(s.x, s.y);
        view.transform.localScale = new Vector3(scale, scale, 1f);
        return view;
    }

    void Update()
    {
        if (shape != null && clock != null) shape.enabled = !safe.IsOpenAt(clock.CurrentTime);
    }
}
