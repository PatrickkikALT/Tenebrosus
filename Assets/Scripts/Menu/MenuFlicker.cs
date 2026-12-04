using UnityEngine;

public class MenuFlicker : MonoBehaviour
{
    [SerializeField] private Light[] lights;
    [SerializeField] private float speed = 9f;
    [SerializeField] [Range(0f, 1f)] private float amount = 0.35f;

    private float[] _intensities;

    private void Start()
    {
        _intensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            _intensities[i] = lights[i].intensity;
    }

    private void Update()
    {
        for (int i = 0; i < lights.Length; i++)
        {
            float noise = Mathf.PerlinNoise(Time.time * speed, i * 7.31f);
            lights[i].intensity = _intensities[i] * (1f - amount + amount * 2f * noise);
        }
    }
}
