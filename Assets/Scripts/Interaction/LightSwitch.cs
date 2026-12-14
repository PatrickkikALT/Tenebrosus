using UnityEngine;

public class LightSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private Room room;
    [SerializeField] private Transform lever;
    [SerializeField] private float leverOffset = 0.2f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip switchClip;

    private void Update()
    {
        Vector3 position = lever.localPosition;
        position.y = room.LightsOn ? leverOffset : -leverOffset;
        lever.localPosition = position;
    }

    public string GetPrompt(PlayerInteractor player)
    {
        return room.LightsOn ? "[E] Turn off the lights" : "[E] Turn on the lights";
    }

    public void Interact(PlayerInteractor player)
    {
        room.ToggleLights();
        audioSource.PlayOneShot(switchClip);
    }
}