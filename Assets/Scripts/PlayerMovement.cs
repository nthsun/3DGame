using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 5f;
    [SerializeField, Min(0f)] private float sprintSpeed = 8f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.5f;
    [SerializeField, Min(0.01f)] private float gravity = 20f;

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction sprintAction;
    private InputAction jumpAction;
    private float verticalSpeed;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        InputActionMap playerActions = InputSystem.actions?.FindActionMap("Player");
        moveAction = playerActions?.FindAction("Move");
        sprintAction = playerActions?.FindAction("Sprint");
        jumpAction = playerActions?.FindAction("Jump");

        if (moveAction == null || sprintAction == null || jumpAction == null)
        {
            Debug.LogError("PlayerMovement requires the project-wide Player action map with Move, Sprint, and Jump.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        float speed = sprintAction.IsPressed() ? sprintSpeed : moveSpeed;
        float deltaTime = Time.deltaTime;

        if (controller.isGrounded && verticalSpeed <= 0f)
        {
            verticalSpeed = jumpAction.WasPressedThisFrame()
                ? Mathf.Sqrt(2f * gravity * jumpHeight)
                : -2f;
        }

        // Integrate the jump over the frame before applying gravity to the next frame.
        float verticalDisplacement = (verticalSpeed - 0.5f * gravity * deltaTime) * deltaTime;
        verticalSpeed -= gravity * deltaTime;
        Vector3 displacement = new Vector3(input.x * speed * deltaTime, verticalDisplacement, input.y * speed * deltaTime);
        CollisionFlags collisions = controller.Move(displacement);
        if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
        {
            verticalSpeed = 0f;
        }
    }
}
