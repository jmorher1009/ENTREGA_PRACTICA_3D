using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform cameraTransform;
    public Transform groundCheck;

    private CharacterController controller;
    private PlayerInput playerInput;
    private Animator animator;

    [Header("Movimiento")]
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float rotationSmoothTime = 0.1f;

    [Header("Salto y gravedad")]
    public float jumpHeight = 3f;
    public float boostedJumpHeight = 5f;
    public float zLimit = -37f;

    public float gravity = -9.81f;

    [Header("Sonidos")]
    public AudioSource audioSourceSalto;
    public AudioClip sonidoSalto;

    [Header("Ground Check")]
    public float groundDistance = 0.3f;
    public LayerMask groundMask;

    private Vector3 velocity;

    private bool isGrounded;

    private float currentSpeed;

    private bool isRunning;

    float turnSmoothVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        playerInput = GetComponent<PlayerInput>();

        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        GroundCheck();

        Move();

        Jump();

        ApplyGravity();

        UpdateAnimator();
    }
    bool isFrozen = false;

    public void SetFrozen(bool frozen)
    {
        isFrozen = frozen;
    }

    public void ResetPlayerState()
    {
        velocity = Vector3.zero;

        isFrozen = false;

        if (controller != null)
        {
            controller.enabled = false;
            controller.enabled = true;
        }

        if (animator != null)
        {
            animator.SetBool("isRunning", false);
        }
    }
    void GroundCheck()
    {
        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundDistance,
            groundMask
        );

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
    }
    void Move()
    {
        Vector3 direction = new Vector3(
            playerInput.horizontal, 0f, 
            playerInput.vertical).normalized;

        // Detectar movimiento
        bool isMoving = direction.magnitude >= 0.1f;

        // solo para animación
        isRunning = isMoving && isGrounded;

        if (isMoving)
        {
            float targetAngle =
                Mathf.Atan2(direction.x, direction.z)
                * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;

            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y,
                targetAngle,
                ref turnSmoothVelocity,
                rotationSmoothTime
            );

            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            Vector3 moveDirection = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;

            currentSpeed = walkSpeed;

            controller.Move(moveDirection.normalized * currentSpeed * Time.deltaTime);
        }
        else
        {
            currentSpeed = 0;
        }
    }

    void Jump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            if (audioSourceSalto != null && sonidoSalto != null)
            {
                audioSourceSalto.PlayOneShot(sonidoSalto);
            }

            float currentHeight = jumpHeight;
            if (transform.position.z > zLimit) currentHeight = boostedJumpHeight;
            velocity.y = Mathf.Sqrt(currentHeight * -2f * gravity);

            animator.SetTrigger("Jump");

            Debug.Log("SALTO");
        }
    }

    void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void UpdateAnimator()
    {
        if (isFrozen) return;

        if (animator == null)
            return;

        animator.SetBool("isRunning", isRunning);
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public void ResetPlayer(Vector3 position)
    {
        transform.position = position;
    }
}
