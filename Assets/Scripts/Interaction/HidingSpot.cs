using UnityEngine;

public class HidingSpot : MonoBehaviour, IInteractable
{
    [SerializeField] private string displayName;
    [SerializeField] private Transform hidePoint;
    [SerializeField] private Transform exitPoint;

    private string _prompt;

    public string DisplayName => displayName;

    private void Awake()
    {
        _prompt = $"[E] Hide in {displayName}";
    }
    public Transform HidePoint => hidePoint;
    public Transform ExitPoint => exitPoint;

    public string GetPrompt(PlayerInteractor player)
    {
        return _prompt;
    }

    public void Interact(PlayerInteractor player)
    {
        player.Hide(this);
    }
}
