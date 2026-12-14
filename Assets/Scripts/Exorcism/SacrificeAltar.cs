using UnityEngine;

public class SacrificeAltar : MonoBehaviour, IInteractable
{
    [SerializeField] private RitualController ritual;
    [SerializeField] private SacrificeDissolve dissolve;
    [SerializeField] private Transform offeringPoint;
    [SerializeField] private string displayName = "Ritual Bowl";

    public string GetPrompt(PlayerInteractor player)
    {
        if (player.Book != null && !ritual.IsActive) return "[E] Begin the exorcism";
        return ritual.IsAwaiting && player.Held is RitualItem item ? player.FormatPrompt("[E] Sacrifice the {0}", item.DisplayName) : displayName;
    }

    public void Interact(PlayerInteractor player)
    {
        if (player.Book != null && !ritual.IsActive)
            ritual.Begin(ritual.FindTarget());
        else if (player.Held is RitualItem offering && Offer(offering))
            player.ClearHeld();
    }

    private bool Offer(RitualItem item)
    {
        SacrificeResult result = ritual.OfferSacrifice(item.ItemType);
        if (result == SacrificeResult.Refused) return false;
        item.Consume(offeringPoint.position);
        dissolve.Burn(item, result == SacrificeResult.Accepted);
        return true;
    }
}
