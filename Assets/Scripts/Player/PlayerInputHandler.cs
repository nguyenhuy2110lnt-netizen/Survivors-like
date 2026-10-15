using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    public Vector2 RawMovementInput { get; private set; }
    public int NormInputX { get; private set; }
    public int NormInputY { get; private set; }
    public Vector2 FacingDirection { get; private set; } = Vector2.down;

    public void OnMoveInput(InputAction.CallbackContext context)
    {
        RawMovementInput = context.ReadValue<Vector2>();

        // Lấy giá trị hướng -1, 0, hoặc 1
        NormInputX = Mathf.RoundToInt(RawMovementInput.x);
        NormInputY = Mathf.RoundToInt(RawMovementInput.y);

        if (RawMovementInput.sqrMagnitude > 0.01f)
            FacingDirection = RawMovementInput.normalized;
    }
}
