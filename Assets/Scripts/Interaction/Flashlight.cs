using UnityEngine;
using UnityEngine.InputSystem;

public class Flashlight : MonoBehaviour
{
    [SerializeField] private Light light;
    [SerializeField] private Movement movement;
    [SerializeField] private Vector2 flickerIntervalRange = new(0.04f, 0.25f);
    [SerializeField] private AudioSource switchSound;
    [SerializeField] private AudioClip switchClip;

    private bool _isOn;
    private bool _interference;
    private float _nextFlicker;

    public bool IsOn => _isOn;
    
    private void Awake()
    {
        _isOn = light.enabled;
    }

    private void Update()
    {
        if (!_interference)
        {
            light.enabled = _isOn;
            return;
        }

        if (Time.time < _nextFlicker) return;
        _nextFlicker = Time.time + Random.Range(flickerIntervalRange.x, flickerIntervalRange.y);
        light.enabled = _isOn && Random.value > 0.5f;
    }

    public void SetInterference(bool interference)
    {
        _interference = interference;
    }

    public void OnToggle(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || !movement.canMove) return;
        _isOn = !_isOn;
        switchSound.PlayOneShot(switchClip);
    }
}
