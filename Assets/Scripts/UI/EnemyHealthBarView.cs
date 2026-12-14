using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class EnemyHealthBarView : MonoBehaviour
{
    [SerializeField] private Image _fill;
    [SerializeField] private Color _fullHealthColor = new Color(0.2f, 0.85f, 0.25f);

    private Canvas _canvas;

    private void Awake() => _canvas = GetComponent<Canvas>();

    public void SetHealth(float fraction)
    {
        _fill.rectTransform.anchorMax = new Vector2(fraction, 1f);
        _fill.color = Color.Lerp(Color.red, _fullHealthColor, fraction);
    }

    public void SetVisible(bool visible) => _canvas.enabled = visible;

    public void Position(Vector3 anchor, Camera camera, float depth)
    {
        float halfHeight = camera.orthographic
            ? camera.orthographicSize
            : depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
        transform.SetPositionAndRotation(anchor, camera.transform.rotation);
        transform.localScale = Vector3.one * (2f * halfHeight / camera.pixelHeight);
    }
}
