using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    private Player player;
    private PlayerHealth playerHealth;
    private int pendingInteractRequests;

    public Vector2 RawMovementInput { get; private set; }
    public int NormInputX { get; private set; }
    public int NormInputY { get; private set; }
    public Vector2 FacingDirection { get; private set; } = Vector2.down;
    public bool IsMovementSuppressed { get; private set; }

    private void Awake()
    {
        player = GetComponent<Player>();
        playerHealth = GetComponent<PlayerHealth>();
    }

    public void SetMovementSuppressed(bool suppressed)
    {
        IsMovementSuppressed = suppressed;
        if (suppressed)
            ClearMovementInput();
    }

    public void OnMoveInput(InputAction.CallbackContext context)
    {
        if (IsMovementSuppressed)
        {
            ClearMovementInput();
            return;
        }

        RawMovementInput = context.ReadValue<Vector2>();

        // Lấy giá trị hướng -1, 0, hoặc 1
        NormInputX = Mathf.RoundToInt(RawMovementInput.x);
        NormInputY = Mathf.RoundToInt(RawMovementInput.y);

        if (RawMovementInput.sqrMagnitude > 0.01f)
            FacingDirection = RawMovementInput.normalized;
    }

    public void OnInteractInput(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        // InputAction callbacks run before EventSystem has processed this
        // frame's pointer state. Preserve every performed press and consume it
        // from LateUpdate instead.
        if (pendingInteractRequests < int.MaxValue)
            pendingInteractRequests++;
    }

    private void LateUpdate()
    {
        if (player == null)
            player = GetComponent<Player>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerHealth != null && playerHealth.IsDead)
        {
            pendingInteractRequests = 0;
            return;
        }

        int requests = pendingInteractRequests;
        pendingInteractRequests = 0;

        // EventSystem.Update and its input module Process have completed by
        // LateUpdate, so this is the current frame's UI pointer state.
        bool pointerOverUI = EventSystem.current != null &&
                             EventSystem.current.IsPointerOverGameObject();
        HouseDoorController.ProcessPlayerFrame(player, pointerOverUI, requests);
    }

    private void OnDisable()
    {
        // Do not replay a stale press if this Player is later re-enabled.
        pendingInteractRequests = 0;
    }

    private void ClearMovementInput()
    {
        RawMovementInput = Vector2.zero;
        NormInputX = 0;
        NormInputY = 0;
    }
}
