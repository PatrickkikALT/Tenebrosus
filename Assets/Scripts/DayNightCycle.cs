using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private Light sun;
    [SerializeField] private Light moon;
    [SerializeField] private float dayLengthMinutes = 12f;
    [SerializeField] [Range(0f, 24f)] private float startHour = 16f;
    [SerializeField] private float heading = 35f;
    [SerializeField] private float sunIntensity = 6000f;
    [SerializeField] private float moonIntensity = 150f;
    [SerializeField] private float twilightHeight = 0.15f;
    [SerializeField] private Color noonColor = new(1f, 0.96f, 0.9f);
    [SerializeField] private Color horizonColor = new(1f, 0.55f, 0.3f);
    [SerializeField] private bool isPaused;

    public float Hour { get; private set; }
    public bool IsNight => SunHeight < 0f;

    private float SunAngle => (Hour - 6f) / 24f * 360f;
    private float SunHeight => Mathf.Sin(SunAngle * Mathf.Deg2Rad);

    private void Awake()
    {
        Hour = startHour;
        Apply();
    }

    private void Update()
    {
        if (isPaused) return;
        Hour = (Hour + 24f * Time.deltaTime / (dayLengthMinutes * 60f)) % 24f;
        Apply();
    }

    private void Apply()
    {
        float angle = SunAngle;
        float height = SunHeight;
        sun.transform.rotation = Quaternion.Euler(angle, heading, 0f);
        moon.transform.rotation = Quaternion.Euler(angle + 180f, heading, 0f);

        float day = Mathf.Clamp01((height + 0.05f) / twilightHeight);
        sun.enabled = day > 0f;
        sun.intensity = sunIntensity * day;
        sun.color = Color.Lerp(horizonColor, noonColor, Mathf.Clamp01(height * 2f));

        moon.enabled = !sun.enabled;
        moon.intensity = moonIntensity * Mathf.Clamp01(-height / twilightHeight);
    }
}
