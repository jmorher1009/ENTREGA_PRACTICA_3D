using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class EnemyBot : MonoBehaviour
{


    [Header("Referencias")]
    public Transform ball;
    public Rigidbody ballRb;
    public Transform net;

    [Header("Campo")]
    public Transform[] enemyCorners;

    [Header("Movimiento")]
    public float moveSpeed = 5.5f;
    public float jumpForce = 2.2f;
    public float gravity = -18f;
    public float rotationSpeed = 10f;

    [Header("IA")]
    public float anticipationMultiplier = 0.55f;
    public float hitForce = 5f;
    public float upwardHitForce = 5.5f;
    public float hitCooldown = 0.35f;

    [Header("Ground")]
    public Transform groundCheck;
    public LayerMask groundMask;
    public float groundDistance = 0.3f;

    CharacterController controller;
    Animator animator;
    Vector3 velocity;
    bool isGrounded;
    float lastHitTime = -999f;
    bool isFrozen = false;
    //FUNCION EJECUTADA AL INSTANCIARSE EL OBJETO EN LA ESCENA
    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }
    //FUNCION EJECUTADA CADA FRAME
    void Update()
    {
        if (isFrozen) return;
        if (ball == null || ballRb == null || net == null) return;

        GroundCheck();

        Vector3 courtCenter = GetCourtCenter(enemyCorners);
        Vector3 idlePosition = new Vector3(courtCenter.x, transform.position.y, courtCenter.z);

        Vector3 predictedBallPos = ball.position + (ballRb.linearVelocity * anticipationMultiplier);

        Vector3 horizontalToBall = new Vector3(
            ball.position.x - transform.position.x,
            0f,
            ball.position.z - transform.position.z
        );

        float horizontalDistance = horizontalToBall.magnitude;
        bool closeToBall = horizontalDistance < 1.8f;
        bool ballComingToEnemySide = ballRb.linearVelocity.z > 0.5f;

        Vector3 targetPosition = idlePosition;

        if (ballComingToEnemySide && !closeToBall)
        {
            targetPosition = new Vector3(
                Mathf.Clamp(predictedBallPos.x, courtCenter.x - 4f, courtCenter.x + 4f),
                transform.position.y,
                Mathf.Clamp(predictedBallPos.z, courtCenter.z - 3f, courtCenter.z + 3f)
            );
        }

        Vector3 move = targetPosition - transform.position;
        move.y = 0f;

        if (move.magnitude > 0.15f)
        {
            if (move.magnitude > 1f) move.Normalize();

            Vector3 futurePosition = transform.position + (move * moveSpeed * Time.deltaTime);

            if (IsInsideBounds(futurePosition, enemyCorners))
            {
                controller.Move(move * moveSpeed * Time.deltaTime);

                if (move.magnitude > 0.2f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(move);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
                }

                if (animator != null) animator.SetBool("isRunning", true);
            }
        }
        else
        {
            if (animator != null) animator.SetBool("isRunning", false);
        }

        bool shouldJump =
            horizontalDistance < 2.2f &&
            ball.position.y > 1.5f &&
            ball.position.y < 5.5f &&
            ballRb.linearVelocity.y < 1.5f;

        if (shouldJump && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
            if (animator != null) animator.SetTrigger("Jump");
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(Vector3.up * velocity.y * Time.deltaTime);
    }
    //FUNCION EJECUTADA CUANDO EL ENEMIGO CHOCA CONTRA LA PELOTA
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (ball == null || ballRb == null) return;
        if (hit.gameObject != ball.gameObject) return;
        if (Time.time - lastHitTime < hitCooldown) return;

        lastHitTime = Time.time;

        Vector3 target = new Vector3(Random.Range(-3f, 3f), 0f, net.position.z - 4f);
        Vector3 dir = (target - transform.position).normalized;
        Vector3 hitForceVector = (dir * hitForce) + (Vector3.up * upwardHitForce);

        ballRb.linearVelocity *= 0.15f;
        ballRb.angularVelocity *= 0.15f;

        ballRb.AddForce(hitForceVector, ForceMode.Impulse);
    }
    //COMPRUEBA SI EL ENEMIGO ESTA TOCANDO EL SUELO PARA PODER SALTAR
    void GroundCheck()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        if (isGrounded && velocity.y < 0f) velocity.y = -2f;
    }
    //COMPRUEBA SI LA POSICION FUTURA DEL ENEMIGO ESTA DENTRO DE LOS LIMITES DEL CAMPO ENEMIGO
    bool IsInsideBounds(Vector3 pos, Transform[] corners)
    {
        if (corners == null || corners.Length < 4) return false;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        foreach (var c in corners)
        {
            if (c.position.x < minX) minX = c.position.x;
            if (c.position.x > maxX) maxX = c.position.x;
            if (c.position.z < minZ) minZ = c.position.z;
            if (c.position.z > maxZ) maxZ = c.position.z;
        }

        return pos.x >= minX && pos.x <= maxX && pos.z >= minZ && pos.z <= maxZ;
    }
    //CALCULA EL CENTRO DE LA MITAD DEL CAMPO ENEMIGO
    Vector3 GetCourtCenter(Transform[] corners)
    {
        Vector3 center = Vector3.zero;
        foreach (var c in corners) center += c.position;
        return center / corners.Length;
    }
    //DEVUELVE SI EL ENEMIGO TOCA EL SUELO 
    public bool IsGrounded()
    {
        return isGrounded;
    }

    public void SetFrozen(bool frozen)
    {
        isFrozen = frozen;

        if (animator != null)
        {
            animator.SetBool(
                "isRunning",
                false
            );
        }
    }
}   