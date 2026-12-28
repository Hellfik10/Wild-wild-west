using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class SpawnSmoke : MonoBehaviour
{
    private const float SYSTEM_DURATION = 7f;
    private const int MAX_PARTICLES = 192;
    private const float PARTICLES_PER_SECOND = 27f;
    private const float FADE_IN_END = 0.18f;
    private const float FADE_OUT_START = 0.75f;
    private const float INTERIOR_FADE_DISTANCE = 1f;

    [SerializeField] private Material _material;

    private static readonly Vector3 CloudCenter = new Vector3(0f, 2.3f, 1.5f);
    private static readonly Vector3 CloudSize = new Vector3(7f, 4f, 5f);
    private static readonly Vector2 LifetimeRange = new Vector2(4f, 6f);
    private static readonly Vector2 SizeRange = new Vector2(3.5f, 5.8f);
    private static readonly Vector2 SpeedRange = new Vector2(0.06f, 0.28f);
    private static readonly Color DarkSmoke = new Color(0.22f, 0.21f, 0.19f);
    private static readonly Color LightSmoke = new Color(0.4f, 0.38f, 0.35f);

    private ParticleSystem _cloud;

    public bool IsVisible => isActiveAndEnabled && _cloud != null;

    private void Awake()
    {
        if (_material == null)
        {
            return;
        }

        GameObject visual = new GameObject("Entrance Smoke");
        visual.SetActive(false);
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = CloudCenter;
        _cloud = visual.AddComponent<ParticleSystem>();

        var main = _cloud.main;
        main.duration = SYSTEM_DURATION;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = false;
        main.maxParticles = MAX_PARTICLES;
        main.startLifetime = new ParticleSystem.MinMaxCurve(LifetimeRange.x, LifetimeRange.y);
        main.startSize = new ParticleSystem.MinMaxCurve(SizeRange.x, SizeRange.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(SpeedRange.x, SpeedRange.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(DarkSmoke, LightSmoke);

        var emission = _cloud.emission;
        emission.rateOverTime = PARTICLES_PER_SECOND;

        var shape = _cloud.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = CloudSize;

        var fade = _cloud.colorOverLifetime;
        fade.enabled = true;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, FADE_IN_END),
                new GradientAlphaKey(1f, FADE_OUT_START), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = visual.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = _material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.maxParticleSize = 1f;
    }

    private void OnEnable()
    {
        if (_cloud == null)
        {
            return;
        }

        _cloud.gameObject.SetActive(true);
        _cloud.Play();
    }

    private void OnDisable()
    {
        if (_cloud != null)
        {
            _cloud.gameObject.SetActive(false);
        }
    }

    public float GetInteriorOpacity(Vector3 cameraPosition)
    {
        if (!IsVisible)
        {
            return 0f;
        }

        Vector3 offset = transform.InverseTransformPoint(cameraPosition) - CloudCenter;
        Vector3 halfSize = CloudSize * 0.5f + Vector3.one * INTERIOR_FADE_DISTANCE;
        float distanceToEdge = Mathf.Min(halfSize.x - Mathf.Abs(offset.x),
            halfSize.y - Mathf.Abs(offset.y), halfSize.z - Mathf.Abs(offset.z));

        return Mathf.SmoothStep(0f, 1f, distanceToEdge / INTERIOR_FADE_DISTANCE);
    }
}
