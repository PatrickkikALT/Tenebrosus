using UnityEngine;

[CreateAssetMenu(menuName = "Tenebrosus/Footstep Surface")]
public class FootstepSurface : ScriptableObject
{
    [SerializeField] private Material[] materials;
    [SerializeField] private AudioClip[] clips;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private Vector2 pitchRange = new(0.9f, 1.1f);

    public Material[] Materials => materials;
    public AudioClip[] Clips => clips;
    public float Volume => volume;
    public Vector2 PitchRange => pitchRange;
}
