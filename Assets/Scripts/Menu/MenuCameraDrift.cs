using UnityEngine;

public class MenuCameraDrift : MonoBehaviour
{
    [SerializeField] private float swayAngle = 1.5f;
    [SerializeField] private float swaySpeed = 0.12f;
    [SerializeField] private float bobHeight = 0.02f;
    [SerializeField] private float bobSpeed = 0.2f;

    private Vector3 _position;
    private Quaternion _rotation;

    private void Start()
    {
        _position = transform.localPosition;
        _rotation = transform.localRotation;
    }

    private void Update()
    {
        float t = Time.time * swaySpeed;
        float yaw = (Mathf.PerlinNoise(t, 0.2f) - 0.5f) * 2f * swayAngle;
        float pitch = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * swayAngle;
        transform.localRotation = _rotation * Quaternion.Euler(pitch, yaw, 0f);
        transform.localPosition = _position + Vector3.up * (Mathf.Sin(Time.time * bobSpeed * Mathf.PI * 2f) * bobHeight);
    }
}
