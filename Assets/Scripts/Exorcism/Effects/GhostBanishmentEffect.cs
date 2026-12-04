using UnityEngine;

public class GhostBanishmentEffect : RitualEffect
{
    private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    [SerializeField] private Renderer ghostRenderer;
    [SerializeField] private Material dissolveMaterial;
    [SerializeField] private Light burstLight;
    [SerializeField] private float burstIntensity = 40000f;
    [SerializeField] private float burstDecay = 2.5f;

    [Header("Tearing Out")] [SerializeField] private float tearDuration = 2.8f;
    [SerializeField] [Min(1)] private int tugs = 3;
    [SerializeField] [Range(0f, 1f)] private float maxEmerge = 0.55f;
    [SerializeField] [Range(0f, 1f)] private float snapBack = 0.35f;
    [SerializeField] [Range(0f, 1f)] private float startScale = 0.15f;
    [SerializeField] private float strainStretch = 0.9f;
    [SerializeField] private float objectShake = 0.03f;
    [SerializeField] private float objectTilt = 12f;
    [SerializeField] private float ripDuration = 0.35f;
    [SerializeField] [Range(0f, 1f)] private float ripFlash = 0.35f;

    [Header("Dissolving")] [SerializeField] private float dissolveDuration = 1.35f;
    [SerializeField] [Range(0f, 1f)] private float dissolveBeforeBurst = 0.8f;
    [SerializeField] private float writheAmount = 0.2f;
    [SerializeField] private float writheSpeed = 25f;

    private MaterialPropertyBlock _block;
    private float _burst;
    private bool _dissolving;
    private bool _ripped;
    private Vector3 _anchor;
    private Vector3 _localPosition;
    private Vector3 _objectPosition;
    private Quaternion _objectRotation;
    private float _below;
    private Material[] _original;
    private Vector3 _rest;
    private float _ripStretch;
    private RitualController _ritual;
    private Vector3 _scale;
    private float _start;
    private Transform _target;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
    }

    private void Update()
    {
        _burst = Mathf.MoveTowards(_burst, 0f, burstDecay * Time.deltaTime);
        burstLight.intensity = burstIntensity * _burst * _burst;
        if (!_dissolving) return;
        float elapsed = Time.time - _start;
        if (elapsed < tearDuration) Tear(elapsed / tearDuration);
        else Rip(elapsed - tearDuration);
    }

    public override void RitualStarted(RitualController ritual)
    {
        _ritual = ritual;
    }

    public override void BanishmentStarted()
    {
        _original = ghostRenderer.sharedMaterials;
        Material[] materials = new Material[_original.Length];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = dissolveMaterial;
        ghostRenderer.sharedMaterials = materials;
        Transform ghostTransform = ghostRenderer.transform;
        _scale = ghostTransform.localScale;
        _localPosition = ghostTransform.localPosition;
        _rest = ghostTransform.position;
        _target = _ritual.Target.transform;
        _objectPosition = _target.position;
        _objectRotation = _target.rotation;
        _anchor = ObjectCenter();
        _below = -ghostRenderer.localBounds.min.y * _scale.y;
        _ripStretch = 1f;
        _start = Time.time;
        _ripped = false;
        _dissolving = true;
        SetDissolve(0f);
        Pose(0f, 1f, Vector3.zero);
    }

    public override void Banished()
    {
        burstLight.transform.position = ghostRenderer.bounds.center;
        _burst = 1f;
        Restore();
    }

    public override void RitualEnded()
    {
        Restore();
    }

    private void Tear(float t)
    {
        float scaled = t * tugs;
        int tug = Mathf.Min(Mathf.FloorToInt(scaled), tugs - 1);
        float local = scaled - tug;
        float reach = maxEmerge * (tug + 1) / tugs;
        float previous = tug == 0 ? 0f : maxEmerge * tug / tugs * (1f - snapBack);
        float settled = reach * (1f - snapBack);
        bool pulling = local < 0.6f;
        float emerge = pulling
            ? Mathf.Lerp(previous, reach, 1f - Mathf.Pow(1f - local / 0.6f, 3f))
            : Mathf.Lerp(reach, settled, Mathf.SmoothStep(0f, 1f, (local - 0.6f) / 0.4f));
        float effort = (tug + 1f) / tugs * (pulling ? 1f : 0.35f);
        ShakeObject(effort);
        _ripStretch = Mathf.Max(TetherStretch(emerge), 1f + strainStretch * effort);
        Pose(emerge, _ripStretch, Vector3.zero);
    }

    private void Rip(float elapsed)
    {
        if (!_ripped)
        {
            _ripped = true;
            _target.SetPositionAndRotation(_objectPosition, _objectRotation);
            burstLight.transform.position = _anchor;
            _burst = Mathf.Max(_burst, ripFlash);
        }

        float rip = Mathf.Clamp01(elapsed / ripDuration);
        float emerge = Mathf.LerpUnclamped(maxEmerge * (1f - snapBack), 1f, EaseOutBack(rip));
        float stretch = Mathf.LerpUnclamped(_ripStretch, 1f, EaseOutBack(rip));
        float dissolve = Mathf.Clamp01((elapsed - ripDuration) / dissolveDuration);
        float time = Time.time * writheSpeed;
        Vector3 writhe = new(
            Mathf.PerlinNoise(time, 0.3f) - 0.5f,
            Mathf.PerlinNoise(0.6f, time) - 0.5f,
            Mathf.PerlinNoise(time, time) - 0.5f);
        Pose(emerge, stretch, writhe * (writheAmount * (0.5f + dissolve) * 2f));
        SetDissolve(dissolve * dissolveBeforeBurst);
    }

    private void Pose(float emerge, float stretch, Vector3 writhe)
    {
        Transform ghostTransform = ghostRenderer.transform;
        ghostTransform.position = Vector3.LerpUnclamped(_anchor, _rest, emerge);
        float size = Mathf.LerpUnclamped(startScale, 1f, emerge);
        Vector3 shape = new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f / Mathf.Sqrt(stretch)) * size;
        ghostTransform.localScale = Vector3.Scale(_scale, Vector3.Scale(shape, Vector3.one + writhe));
    }

    private float TetherStretch(float emerge)
    {
        float height = Vector3.LerpUnclamped(_anchor, _rest, emerge).y - _anchor.y;
        float size = Mathf.LerpUnclamped(startScale, 1f, emerge);
        return height / (_below * size);
    }

    private void ShakeObject(float effort)
    {
        float noise = Time.time * 40f;
        Vector3 offset = new Vector3(
            Mathf.PerlinNoise(noise, 0.1f) - 0.5f,
            Mathf.PerlinNoise(0.4f, noise) * 0.5f,
            Mathf.PerlinNoise(noise, 0.8f) - 0.5f) * (objectShake * 2f * effort);
        Quaternion tilt = Quaternion.Euler(
            (Mathf.PerlinNoise(noise, 0.5f) - 0.5f) * objectTilt * 2f * effort,
            0f,
            (Mathf.PerlinNoise(0.9f, noise) - 0.5f) * objectTilt * 2f * effort);
        _target.SetPositionAndRotation(_objectPosition + offset, tilt * _objectRotation);
    }

    private Vector3 ObjectCenter()
    {
        Renderer[] renderers = _ritual.Target.Renderers;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer objectRenderer in renderers)
            bounds.Encapsulate(objectRenderer.bounds);
        return bounds.center;
    }

    private void SetDissolve(float amount)
    {
        ghostRenderer.GetPropertyBlock(_block);
        _block.SetFloat(DissolveId, amount);
        ghostRenderer.SetPropertyBlock(_block);
    }

    private static float EaseOutBack(float t)
    {
        const float overshoot = 1.70158f;
        float shifted = t - 1f;
        return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
    }

    private void Restore()
    {
        if (!_dissolving) return;
        _dissolving = false;
        if (!_ripped) _target.SetPositionAndRotation(_objectPosition, _objectRotation);
        ghostRenderer.enabled = false;
        ghostRenderer.sharedMaterials = _original;
        ghostRenderer.SetPropertyBlock(null);
        ghostRenderer.transform.localPosition = _localPosition;
        ghostRenderer.transform.localScale = _scale;
    }
}
