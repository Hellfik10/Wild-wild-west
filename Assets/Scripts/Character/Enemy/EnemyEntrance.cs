using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyNavigation))]
public sealed class EnemyEntrance : MonoBehaviour
{
    private const float STALL_TIMEOUT = 1.4f;
    private const float ENTRANCE_TIMEOUT = 9f;
    private const float PROGRESS_DISTANCE = 0.15f;

    private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
    private EnemyNavigation _navigation;
    private Vector3? _destination;
    private Vector3 _lastPosition;
    private float _startedAt;
    private float _lastProgressAt;

    public bool IsConcealed { get; private set; }

    private void Awake() => _navigation = GetComponent<EnemyNavigation>();

    internal void Begin(Vector3 destination, bool concealed)
    {
        End();
        _destination = destination;
        _lastPosition = transform.position;
        _startedAt = Time.time;
        _lastProgressAt = _startedAt;
        IsConcealed = concealed;

        if (!concealed)
        {
            return;
        }

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            if (renderer.forceRenderingOff)
            {
                continue;
            }

            renderer.forceRenderingOff = true;
            _hiddenRenderers.Add(renderer);
        }
    }

    internal bool TryEnterArena()
    {
        if (!_destination.HasValue)
        {
            return false;
        }

        if (!transform.position.IsEnoughClose(_lastPosition, PROGRESS_DISTANCE))
        {
            _lastPosition = transform.position;
            _lastProgressAt = Time.time;
        }

        if (_navigation.HasReached(_destination.Value) || Time.time - _lastProgressAt >= STALL_TIMEOUT ||
            Time.time - _startedAt >= ENTRANCE_TIMEOUT)
        {
            End();

            return false;
        }

        _navigation.Chase(_destination.Value);

        return true;
    }

    private void End()
    {
        foreach (Renderer renderer in _hiddenRenderers)
        {
            if (renderer != null)
            {
                renderer.forceRenderingOff = false;
            }
        }

        _hiddenRenderers.Clear();
        IsConcealed = false;
        _destination = null;
        _navigation.ResetPath();
    }
}
