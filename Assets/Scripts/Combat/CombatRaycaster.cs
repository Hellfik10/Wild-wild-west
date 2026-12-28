using UnityEngine;

internal sealed class CombatRaycaster
{
    private const int INLINE_HIT_CAPACITY = 16;
    private const float MIN_RAY_LENGTH = 0.001f;

    private readonly RaycastHit[] _hits = new RaycastHit[INLINE_HIT_CAPACITY];
    private readonly Transform _owner;

    public CombatRaycaster(Transform owner)
    {
        _owner = owner;
    }

    public bool TryFindHit(Ray ray, float distance, int mask, out RaycastHit nearest)
    {
        int count = Physics.RaycastNonAlloc(ray, _hits, distance, mask, QueryTriggerInteraction.Ignore);

        // A full buffer can omit the closest collider.
        if (count == _hits.Length)
        {
            RaycastHit[] allHits = Physics.RaycastAll(ray, distance, mask, QueryTriggerInteraction.Ignore);

            return FindNearest(allHits, allHits.Length, out nearest);
        }

        return FindNearest(_hits, count, out nearest);
    }

    public bool HasClearPath(Vector3 start, Vector3 end, Transform target)
    {
        Vector3 offset = end - start;

        if (offset.IsEnoughClose(Vector3.zero, MIN_RAY_LENGTH))
        {
            return true;
        }

        return !TryFindHit(new Ray(start, offset), offset.magnitude, Physics.DefaultRaycastLayers, out RaycastHit hit)
            || hit.transform.IsChildOf(target);
    }

    private bool FindNearest(RaycastHit[] hits, int count, out RaycastHit nearest)
    {
        nearest = default;
        float distance = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];

            if (hit.distance >= distance || hit.transform.IsChildOf(_owner))
            {
                continue;
            }

            nearest = hit;
            distance = hit.distance;
        }

        return nearest.collider != null;
    }
}
