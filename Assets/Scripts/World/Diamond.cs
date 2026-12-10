using UnityEngine;

/// <summary>
/// The target item. Needs a trigger collider so characters know when they stand on it.
/// Once picked up it shrinks and rides in the carrier's hand until they climb into the van.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Diamond : MonoBehaviour
{
    [SerializeField] SpriteRenderer body;

    [Tooltip("Size in the carrier's hand, compared to its size on the floor.")]
    [SerializeField, Range(0.1f, 1f)] float carriedScale = 0.4f;

    [Tooltip("Where the hand is, in cells from the carrier's centre (x right, y up).")]
    [SerializeField] Vector2 handOffset = new Vector2(0.22f, -0.12f);

    const int CarriedSortingOrder = 6;          // in front of the carrier (crew bodies are 5)

    public bool Collected { get; private set; }

    Collider2D trigger;
    Transform homeParent;
    Vector3 homePosition, homeScale;
    int homeSortingOrder;
    Character carrier;

    void Awake()
    {
        trigger = GetComponent<Collider2D>();
        trigger.isTrigger = true;
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        homeParent = transform.parent;
        homePosition = transform.position;
        homeScale = transform.localScale;
        if (body != null) homeSortingOrder = body.sortingOrder;
    }

    public void Collect(Character by)
    {
        Collected = true;
        carrier = by;
        trigger.enabled = false; // it moves with the carrier now; no one else can stand on it

        // Into the hand: a child of the carrier, small, just in front of the body.
        Vector3 worldScale = transform.lossyScale * carriedScale;
        transform.SetParent(by.transform, true);
        Vector3 parentScale = by.transform.lossyScale;
        transform.localScale = new Vector3(worldScale.x / parentScale.x, worldScale.y / parentScale.y, 1f);
        transform.localPosition = new Vector3(handOffset.x / parentScale.x, handOffset.y / parentScale.y, 0f);
        if (body != null) body.sortingOrder = CarriedSortingOrder;
        Debug.Log($"{by.DisplayName} picked up the diamond.");
    }

    void LateUpdate()
    {
        // Gone with the carrier once they are inside the van.
        if (carrier != null && body != null) body.enabled = !carrier.Boarded;
    }

    public void ResetState()
    {
        Collected = false;
        carrier = null;
        transform.SetParent(homeParent, true);
        transform.position = homePosition;
        transform.localScale = homeScale;
        trigger.enabled = true;
        if (body != null)
        {
            body.enabled = true;
            body.sortingOrder = homeSortingOrder;
        }
    }
}
