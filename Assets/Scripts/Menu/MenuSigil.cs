using UnityEngine;

public class MenuSigil : MonoBehaviour
{
    private static readonly int RevealId = Shader.PropertyToID("_Reveal");
    private static readonly int PulseId = Shader.PropertyToID("_Pulse");
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [SerializeField] private Renderer sigil;
    [SerializeField] private Light glow;
    [SerializeField] [ColorUsage(false, true)] private Color color = new(4f, 1.6f, 0.4f);
    [SerializeField] [Range(0f, 1f)] private float intensity = 0.3f;
    [SerializeField] private float breatheSpeed = 0.25f;
    [SerializeField] private float pulseAmount = 0.5f;
    [SerializeField] private float glowIntensity = 300f;

    private MaterialPropertyBlock _block;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        glow.color = color / color.maxColorComponent;
    }

    private void Update()
    {
        float breath = (Mathf.Sin(Time.time * breatheSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
        float flicker = Mathf.PerlinNoise(Time.time * 6f, 0.3f);
        sigil.GetPropertyBlock(_block);
        _block.SetFloat(RevealId, 1f);
        _block.SetFloat(PulseId, breath * pulseAmount);
        _block.SetFloat(IntensityId, intensity);
        _block.SetColor(ColorId, color);
        sigil.SetPropertyBlock(_block);
        glow.intensity = glowIntensity * (0.6f + 0.4f * breath) * (0.85f + 0.3f * flicker);
    }
}
