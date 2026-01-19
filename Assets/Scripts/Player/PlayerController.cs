using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public enum MovementState
    {
        Idle,
        Walk,
        Run,
        Crouch,
        Jump
    }

    [Header("Movement")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float crouchSpeed = 2f;
    public float gravity = -9.81f;
    public float jumpHeight = 1.2f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float staminaDrainPerSecond = 20f;
    public float staminaRegenPerSecond = 15f;
    public float minStaminaToRun = 5f;

    [Header("Flexible Stamina")]
    public float regenDelayAfterSprint = 0.8f;
    public float regenWhileMovingMultiplier = 0.35f;
    public float regenWhileCrouchedMultiplier = 1.4f;

    [Header("Exhaustion")]
    public float exhaustedDuration = 2.5f;
    public float exhaustedSpeedMultiplier = 0.75f;

    private float regenDelayTimer = 0f;
    private float exhaustedTimer = 0f;
    private bool isExhausted = false;

    [Header("Crouch")]
    public float standingHeight = 1.8f;
    public float crouchingHeight = 1.0f;
    public float crouchTransitionSpeed = 10f;

    [Header("Animation")]
    public Animator animator;

    [Header("Rotation")]
    public float rotationSpeed = 10f;
    public Transform cameraTransform;

    private CharacterController controller;
    private Vector3 velocity;
    private float stamina;
    private MovementState currentState = MovementState.Idle;
    private float currentSpeed;

    public MovementState CurrentState => currentState;
    public float StaminaNormalized => stamina / maxStamina;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stamina = maxStamina;

        if (controller != null)
        {
            standingHeight = controller.height;
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        HandleMovement();
        HandleStamina();
        ApplyGravityAndMove();
        UpdateAnimator();
    }

    private void HandleMovement()
    {
        bool isGrounded = controller.isGrounded;

        float inputX = Input.GetAxisRaw("Horizontal");
        float inputZ = Input.GetAxisRaw("Vertical");

        Vector3 input = new Vector3(inputX, 0f, inputZ);
        input = Vector3.ClampMagnitude(input, 1f);

        bool hasInput = input.sqrMagnitude > 0.01f;

        bool wantsToRun = Input.GetKey(KeyCode.LeftShift);
        bool wantsToCrouch = Input.GetKey(KeyCode.LeftControl);
        bool canRun = !isExhausted && stamina > minStaminaToRun;

        // Decide state
        if (!isGrounded)
        {
            currentState = MovementState.Jump;
        }
        else if (wantsToCrouch)
        {
            currentState = MovementState.Crouch;
        }
        else if (hasInput)
        {
            currentState = (wantsToRun && canRun) ? MovementState.Run : MovementState.Walk;
        }
        else
        {
            currentState = MovementState.Idle;
        }

        // Choose speed
        switch (currentState)
        {
            case MovementState.Run:
                currentSpeed = runSpeed;
                break;
            case MovementState.Crouch:
                currentSpeed = crouchSpeed;
                break;
            case MovementState.Walk:
            case MovementState.Jump:
                currentSpeed = walkSpeed;
                break;
            case MovementState.Idle:
                currentSpeed = 0f;
                break;
        }

        // Exhaustion slows movement (after speed is chosen)
        if (isExhausted)
        {
            currentSpeed *= exhaustedSpeedMultiplier;
        }

        // Smooth crouch height
        float targetHeight = (currentState == MovementState.Crouch) ? crouchingHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

        // Camera-relative movement direction
        Vector3 moveDirection = Vector3.zero;

        if (cameraTransform != null)
        {
            Vector3 camForward = cameraTransform.forward;
            Vector3 camRight = cameraTransform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            moveDirection = (camRight * inputX + camForward * inputZ);
        }
        else
        {
            moveDirection = transform.right * inputX + transform.forward * inputZ;
        }

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            moveDirection.Normalize();

            // Rotate to face movement direction
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Apply horizontal movement
        Vector3 horizontalMove = moveDirection * currentSpeed;
        controller.Move(horizontalMove * Time.deltaTime);

        // Jump
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            currentState = MovementState.Jump;
        }
    }

    private void HandleStamina()
    {
        // Exhaustion timer
        if (isExhausted)
        {
            exhaustedTimer -= Time.deltaTime;
            if (exhaustedTimer <= 0f)
            {
                isExhausted = false;
                exhaustedTimer = 0f;
            }
        }

        bool isRunning = currentState == MovementState.Run;
        bool isMoving = controller.velocity.sqrMagnitude > 0.05f;

        if (isRunning)
        {
            stamina -= staminaDrainPerSecond * Time.deltaTime;

            // Delay regen after sprint
            regenDelayTimer = regenDelayAfterSprint;
        }
        else
        {
            if (regenDelayTimer > 0f)
            {
                regenDelayTimer -= Time.deltaTime;
            }
            else
            {
                float regenMultiplier = 1f;

                if (currentState == MovementState.Crouch)
                    regenMultiplier *= regenWhileCrouchedMultiplier;

                if (isMoving)
                    regenMultiplier *= regenWhileMovingMultiplier;

                stamina += staminaRegenPerSecond * regenMultiplier * Time.deltaTime;
            }
        }

        stamina = Mathf.Clamp(stamina, 0f, maxStamina);

        // Enter exhaustion
        if (stamina <= 0f && !isExhausted)
        {
            isExhausted = true;
            exhaustedTimer = exhaustedDuration;
        }
    }

    public void RestoreStamina(float amount)
    {
        stamina = Mathf.Clamp(stamina + amount, 0f, maxStamina);

        // Optional: cancel exhaustion early
        if (isExhausted)
        {
            isExhausted = false;
            exhaustedTimer = 0f;
        }
    }

    private void ApplyGravityAndMove()
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        bool isGrounded = controller.isGrounded;

        float speedParam = 0f;

        switch (currentState)
        {
            case MovementState.Walk:
                speedParam = 0.5f;
                break;
            case MovementState.Run:
                speedParam = 1f;
                break;
            case MovementState.Crouch:
            case MovementState.Idle:
            case MovementState.Jump:
                speedParam = 0f;
                break;
        }

        animator.SetFloat("Speed", speedParam, 0.1f, Time.deltaTime);
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetBool("IsCrouching", currentState == MovementState.Crouch);
    }
}
