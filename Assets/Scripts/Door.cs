using UnityEngine;

public class Door : MonoBehaviour, IInteractable
{
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float speed = 4f;

    private bool _isOpen;
    private Quaternion _closedRotation;
    private Quaternion _openRotation;

    private void Awake()
    {
        _closedRotation = transform.localRotation;
        _openRotation = _closedRotation * Quaternion.Euler(0f, openAngle, 0f);
    }

    private void Update()
    {
        Quaternion target = _isOpen ? _openRotation : _closedRotation;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, target, speed * Time.deltaTime);
    }

    public string GetPrompt(PlayerInteractor player)
    {
        return _isOpen ? "[E] Close Door" : "[E] Open Door";
    }

    public void Interact(PlayerInteractor player)
    {
        _isOpen = !_isOpen;
    }
}
