using System.Collections;
using UnityEngine;

public class StreetLightFlicker : MonoBehaviour
{
    private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");

    [SerializeField] private Light lampLight;
    [SerializeField] private Renderer glass;
    [SerializeField] private Vector2 interval = new(6f, 25f);
    [SerializeField] private Vector2 duration = new(0.3f, 1.6f);
    [SerializeField] private Vector2 stepTime = new(0.03f, 0.15f);
    [SerializeField] [Range(0f, 1f)] private float dimLevel = 0.1f;

    private MaterialPropertyBlock _block;
    private Vector4 _emissiveColor;
    private float _intensity;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _emissiveColor = glass.sharedMaterial.GetVector(EmissiveColorId);
        _intensity = lampLight.intensity;
    }

    private void OnEnable()
    {
        StartCoroutine(Run());
    }

    private void OnDisable()
    {
        Apply(1f);
    }

    private IEnumerator Run()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
            float end = Time.time + Random.Range(duration.x, duration.y);
            while (Time.time < end)
            {
                Apply(Random.value > 0.5f ? 1f : Random.Range(0f, dimLevel));
                yield return new WaitForSeconds(Random.Range(stepTime.x, stepTime.y));
            }

            Apply(1f);
        }
    }

    private void Apply(float level)
    {
        lampLight.intensity = _intensity * level;
        glass.GetPropertyBlock(_block);
        _block.SetVector(EmissiveColorId, _emissiveColor * level);
        glass.SetPropertyBlock(_block);
    }
}
