using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Movement : MonoBehaviour
{
    [Header("General")] public bool canMove = true;
    [SerializeField] private float speed;
    [Header("Footsteps")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float stepInterval = 0.5f;
    [SerializeField] private Vector2 pitchRange = new(0.9f, 1.1f);
    [SerializeField] private FootstepSurface[] surfaces;
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundCheckDistance = 2f;
    private readonly Dictionary<Material, FootstepSurface> _surfaceByMaterial = new();
    private readonly Dictionary<Collider, FootstepSurface> _surfaceByCollider = new();
    private float _stepTimer;
    private int _lastStepIndex = -1;
    private float _fallVel;
    private Vector2 _input;
    private Rigidbody _rb;
    private CameraMovement _look;

    public Vector2 Input => _input;
    

    private void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _look = GetComponent<CameraMovement>();

        foreach (FootstepSurface surface in surfaces)
        {
            foreach (Material material in surface.Materials)
                _surfaceByMaterial[material] = surface;
        }
    }

    private void Update()
    {
        Vector3 flatVelocity = new(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
        if (!canMove || flatVelocity.sqrMagnitude < 0.1f)
        {
            _stepTimer = 0f;
            return;
        }

        _stepTimer -= Time.deltaTime;
        if (_stepTimer > 0f) return;

        _stepTimer = stepInterval;
        PlayFootstep();
    }

    private void PlayFootstep()
    {
        FootstepSurface surface = GetSurfaceBelow();
        AudioClip[] clips = surface != null ? surface.Clips : footstepClips;
        Vector2 pitch = surface != null ? surface.PitchRange : pitchRange;
        float volume = surface != null ? surface.Volume : 1f;

        int index = Random.Range(0, clips.Length);
        if (index == _lastStepIndex) index = (index + 1) % clips.Length;
        _lastStepIndex = index;
        footstepSource.pitch = Random.Range(pitch.x, pitch.y);
        footstepSource.PlayOneShot(clips[index], volume);
    }

    private FootstepSurface GetSurfaceBelow()
    {
        if (!Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore))
            return null;

        if (_surfaceByCollider.TryGetValue(hit.collider, out FootstepSurface cached))
            return cached;

        FootstepSurface found = null;
        Renderer groundRenderer = hit.collider.GetComponent<Renderer>();
        if (groundRenderer != null)
        {
            foreach (Material material in groundRenderer.sharedMaterials)
            {
                if (material != null && _surfaceByMaterial.TryGetValue(material, out found))
                    break;
            }
        }

        _surfaceByCollider[hit.collider] = found;
        return found;
    }

    private void FixedUpdate()
    {
        if (!canMove) return;
        Quaternion facing = _look.FlatRotation;
        Vector3 dir = facing * new Vector3(_input.x, 0, _input.y);
        _rb.linearVelocity = new Vector3(dir.x * speed, _rb.linearVelocity.y, dir.z * speed);
    }

    public void OnMove(InputAction.CallbackContext ctx)
    {
        _input = ctx.ReadValue<Vector2>();
    }


}