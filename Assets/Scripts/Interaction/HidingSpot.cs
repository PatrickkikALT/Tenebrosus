using UnityEngine;

public class HidingSpot : MonoBehaviour, IInteractable
{
    [SerializeField] private string displayName;
    [SerializeField] private Transform hidePoint;
    [SerializeField] private Transform exitPoint;

    public string DisplayName => displayName;
    public Transform HidePoint => hidePoint;
    public Transform ExitPoint => exitPoint;

    public string GetPrompt(PlayerInteractor player)
    {
        return $"[E] Hide in {displayName}";
    }

    public void Interact(PlayerInteractor player)
    {
        player.Hide(this);
    }
}
