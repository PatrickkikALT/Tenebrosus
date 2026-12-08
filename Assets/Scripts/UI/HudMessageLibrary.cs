using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Tenebrosus/HUD Messages")]
public class HudMessageLibrary : ScriptableObject
{
    [SerializeField] private List<HudMessage> messages = new();

    public List<HudMessage> Messages => messages;

    public HudMessage Get(HudMessageId id)
    {
        string key = id.ToString();
        return messages.Find(message => message.Id == key);
    }
}
