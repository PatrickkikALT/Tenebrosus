using UnityEngine;

public class AmbienceController : MonoBehaviour
{
    [Header("Room Tone")]
    [SerializeField] private AudioSource roomToneSource;
    [SerializeField] private AudioClip roomToneClip;

    [Header("Dog Bark")]
    [SerializeField] private AudioSource barkSource;
    [SerializeField] private AudioClip[] barkClips;
    [SerializeField] private Vector2 barkDelayRange = new(40f, 120f);
    [SerializeField] private Vector2 barkVolumeRange = new(0.2f, 0.5f);
    [SerializeField] private Vector2 barkPitchRange = new(0.9f, 1.05f);

    private float _barkTimer;

    private void Start()
    {
        roomToneSource.clip = roomToneClip;
        roomToneSource.loop = true;
        roomToneSource.Play();
        ResetBarkTimer();
    }

    private void Update()
    {
        _barkTimer -= Time.deltaTime;
        if (_barkTimer > 0f) return;
        PlayBark();

    }

    [ContextMenu("Play Bark")]
    public void PlayBark()
    {
        barkSource.pitch = Random.Range(barkPitchRange.x, barkPitchRange.y);
        barkSource.PlayOneShot(barkClips.Random(), Random.Range(barkVolumeRange.x, barkVolumeRange.y));
        ResetBarkTimer();
    }

    private void ResetBarkTimer()
    {
        _barkTimer = Random.Range(barkDelayRange.x, barkDelayRange.y);
    }
}
