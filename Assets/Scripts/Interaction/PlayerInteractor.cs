using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private Transform camera;
    [SerializeField] private Transform hand;
    [SerializeField] private Transform offHand;
    [SerializeField] private Movement movement;
    [SerializeField] private Rigidbody body;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RitualController ritual;
    [SerializeField] private int slotCount = 3;
    [SerializeField] private float range = 2.5f;
    [SerializeField] private LayerMask mask = 1;
    [SerializeField] private RenderingLayerMask lightLayer;
    [SerializeField] [Range(0f, 1f)] private float minPlaceNormalY = 0.7f;
    private bool _hasHit;
    private RaycastHit _hit;
    private RigidbodyConstraints _constraints;

    private Carryable[] _slots;

    public int SlotCount => slotCount;
    public int ActiveSlot { get; private set; }
    public Carryable Held => _slots[ActiveSlot];
    public string Prompt { get; private set; } = "";
    public ExorcismBook Book { get; private set; }
    public Transform CameraTransform => camera;
    public HidingSpot HidingSpot { get; private set; }
    public bool IsHidden => HidingSpot != null;

    private bool HasEmptySlot => Array.IndexOf(_slots, null) >= 0;

    private void Awake()
    {
        _slots = new Carryable[slotCount];
    }

    private void Update()
    {
        _hasHit = Physics.Raycast(camera.position, camera.forward, out _hit, range, mask,
            QueryTriggerInteraction.Ignore);
        Prompt = BuildPrompt();
    }

    public void ClearHeld()
    {
        _slots[ActiveSlot] = null;
    }

    public Carryable GetSlot(int index)
    {
        return _slots[index];
    }

    public void Hide(HidingSpot spot)
    {
        HidingSpot = spot;
        movement.canMove = false;
        _constraints = body.constraints;
        body.linearVelocity = Vector3.zero;
        body.constraints = RigidbodyConstraints.FreezeAll;
        body.position = spot.HidePoint.position;
    }

    private void LeaveHidingSpot()
    {
        body.position = HidingSpot.ExitPoint.position;
        body.constraints = _constraints;
        movement.canMove = true;
        HidingSpot = null;
    }

    public void OnUse(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || !movement.canMove) return;
        if (Book != null && Book.IsInspecting) return;
        if (Held is RitualChalk)
        {
            if (_hasHit && _hit.normal.y >= minPlaceNormalY) ritual.DrawSite(_hit.point, camera.position);
            return;
        }

        if (Held is Tool tool)
            tool.Use();
    }

    public void OnInspectBook(InputAction.CallbackContext ctx)
    {
        if (Book != null) Book.OnInspect(ctx);
    }

    public void OnJournal(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || Book == null) return;
        Book.OpenInvestigation();
    }

    public void OnTurnPage(InputAction.CallbackContext ctx)
    {
        if (Book != null) Book.OnTurnPage(ctx);
    }

    public void OnNextSlot(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || !movement.canMove) return;
        SelectSlot((ActiveSlot + 1) % slotCount);
    }

    public void OnPreviousSlot(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || !movement.canMove) return;
        SelectSlot((ActiveSlot - 1 + slotCount) % slotCount);
    }

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        if (IsHidden)
        {
            if (gameManager.IsPlaying) LeaveHidingSpot();
            return;
        }

        if (!movement.canMove || !_hasHit) return;
        if (_hit.collider.TryGetComponent(out IInteractable interactable))
        {
            interactable.Interact(this);
            return;
        }

        Carryable carryable = _hit.collider.GetComponentInParent<Carryable>();
        if (carryable is ExorcismBook book)
        {
            if (Book != null) Book.Place(book.SurfacePoint, book.transform.rotation);
            book.PickUp(offHand);
            SetHeldLayer(book);
            Book = book;
            return;
        }

        if (ritual.IsActive && carryable == ritual.Target) return;
        if (carryable != null)
        {
            PickUp(carryable);
            return;
        }

        if (_hit.normal.y < minPlaceNormalY) return;
        Quaternion facing = Quaternion.Euler(0f, camera.eulerAngles.y, 0f);
        if (Held != null)
        {
            Held.Place(Held is HauntableObject && ritual.Contains(_hit.point) ? ritual.Site.position : _hit.point,
                facing);
            _slots[ActiveSlot] = null;
            return;
        }

        if (Book == null) return;
        Book.Place(_hit.point, facing);
        Book = null;
    }

    private void SelectSlot(int index)
    {
        if (Held != null)
            Held.gameObject.SetActive(false);
        ActiveSlot = index;
        if (Held != null)
            Held.gameObject.SetActive(true);
    }

    private void PickUp(Carryable carryable)
    {
        if (Held != null)
        {
            if (HasEmptySlot)
                SelectSlot(Array.IndexOf(_slots, null));
            else
                Held.Place(carryable.SurfacePoint, carryable.transform.rotation);
        }

        carryable.PickUp(hand);
        //ew
        SetHeldLayer(carryable);
        _slots[ActiveSlot] = carryable;
    }

    private void SetHeldLayer(Carryable carryable)
    {
        MeshRenderer[] renderers = carryable.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in renderers) renderer.renderingLayerMask = lightLayer;
    }
    

    private string BuildPrompt()
    {
        if (IsHidden) return $"[E] Leave {HidingSpot.DisplayName}";
        if (!_hasHit) return "";
        if (_hit.collider.TryGetComponent(out IInteractable interactable))
            return interactable.GetPrompt(this);
        Carryable carryable = _hit.collider.GetComponentInParent<Carryable>();
        if (carryable is ExorcismBook)
            return $"[E] Pick up {carryable.DisplayName}";
        if (ritual.IsActive && carryable == ritual.Target)
            return carryable.DisplayName;
        if (carryable != null)
            return Held == null || HasEmptySlot
                ? $"[E] Pick up {carryable.DisplayName}"
                : $"[E] Swap for {carryable.DisplayName}";
        if (_hit.normal.y < minPlaceNormalY) return "";
        if (Held is HauntableObject && ritual.Contains(_hit.point))
            return $"[E] Place {Held.DisplayName} in the circle";
        if (Held != null) return $"[E] Place {Held.DisplayName}";
        return Book != null ? $"[E] Put down {Book.DisplayName}" : "";
    }
}