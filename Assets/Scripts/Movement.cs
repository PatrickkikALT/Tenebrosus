using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Movement : MonoBehaviour
{
    [Header("General")] public bool canMove = true;
    [SerializeField] private float speed;
    private float _fallVel;
    private Vector2 _input;
    private Rigidbody _rb;
    private CameraMovement _look;

    public Vector2 Input => _input;
    

    private void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _look = GetComponent<CameraMovement>();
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