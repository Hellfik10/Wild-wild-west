using UnityEngine;
using UnityEngine.UI;

public sealed class SmokeOverlay : MonoBehaviour
{
    [SerializeField] private Image _overlay;

    private SpawnSmoke[] _entrances;
    private Camera _camera;

    public void Bind(Camera viewCamera, SpawnSmoke[] entrances)
    {
        _camera = viewCamera;
        _entrances = entrances;
    }

    private void LateUpdate()
    {
        if (_camera == null || _entrances == null)
        {
            return;
        }

        float opacity = 0f;
        Vector3 position = _camera.transform.position;

        foreach (SpawnSmoke entrance in _entrances)
        {
            if (entrance != null)
            {
                opacity = Mathf.Max(opacity, entrance.GetInteriorOpacity(position));
            }
        }

        Color tint = _overlay.color;

        if (tint.a != opacity)
        {
            tint.a = opacity;
            _overlay.color = tint;
        }
    }
}
