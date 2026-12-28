using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Mover))]
public sealed class EnemyNavigation : MonoBehaviour
{
    private const float WAYPOINT_RADIUS = 0.25f;
    private const float SAMPLE_RADIUS = 2f;
    private const float REPATH_INTERVAL = 0.35f;

    private NavMeshPath _path;
    private Vector3[] _waypoints = System.Array.Empty<Vector3>();
    private int _waypointIndex;
    private float _nextRepathTime;
    private Mover _mover;

    private void Awake()
    {
        _mover = GetComponent<Mover>();
        _path = new NavMeshPath();
    }

    internal void ResetPath()
    {
        _nextRepathTime = 0f;
        _waypoints = System.Array.Empty<Vector3>();
        _waypointIndex = 0;
    }

    internal bool HasReached(Vector3 position) => HorizontalDirectionTo(position).IsEnoughClose(Vector3.zero, WAYPOINT_RADIUS);

    public void Chase(Vector3 destination)
    {
        if (Time.time >= _nextRepathTime)
        {
            _nextRepathTime = Time.time + REPATH_INTERVAL;
            RefreshPath(destination);
        }

        while (_waypointIndex < _waypoints.Length && HasReached(_waypoints[_waypointIndex]))
            _waypointIndex++;

        Vector3 direction = _waypointIndex < _waypoints.Length
            ? HorizontalDirectionTo(_waypoints[_waypointIndex]).normalized
            : Vector3.zero;
        _mover.Move(direction);
    }

    private void RefreshPath(Vector3 destination)
    {
        _waypointIndex = 0;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit start, SAMPLE_RADIUS, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(destination, out NavMeshHit end, SAMPLE_RADIUS, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path) &&
            _path.status != NavMeshPathStatus.PathInvalid)
        {
            _waypoints = _path.corners;
        }
        else
        {
            _waypoints = System.Array.Empty<Vector3>();
        }
    }

    private Vector3 HorizontalDirectionTo(Vector3 position)
    {
        return Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
    }
}
