using UnityEngine;

public class Ball : MonoBehaviour
{
    
    [Header("Referencias")]
    public GameManager gameManager;

    [Header("Esquinas Campo")]
    public Transform[] alliedCorners;
    public Transform[] enemyCorners;
     
    [Header("Fuerza")]
    public float normalHitForce = 11f;
    public float jumpHitForce = 16f;
    public float upwardForce = 3f;
 
    [Header("Gravedad")]
    public float customGravity = -6.5f;
    
    [Header("Failsafe")]
    public float maxOutOfBoundsY = -10f;
    Rigidbody rb;

    [Header("Sonidos")]
    public AudioSource audioSource;
    public AudioClip sonidoGolpe;
    int lastTeamTouch = -1;
    public int LastTeamTouch => lastTeamTouch;
    bool pointEnded = false;
    float stuckTimer = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }
     
    void Start()
    {
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void FixedUpdate()
    {
        if (!rb.isKinematic)
        {
            rb.AddForce(Vector3.up * customGravity, ForceMode.Acceleration);
        }
    }

    void Update()
    {
        if (!rb.isKinematic)
        {
            if (rb.linearVelocity.magnitude < 0.1f)
            {
                stuckTimer += Time.deltaTime;
            }
            else
            {
                stuckTimer = 0f;
            }

            if (stuckTimer > 2f)
            {
                if (gameManager.esEntrenamiento)
                {
                    gameManager.ResetRally();
                    stuckTimer = 0f;
                }
                else
                {
                    if (lastTeamTouch == -1)
                    {
                        gameManager.ResetRally();
                    }
                    else
                    {
                        int winningTeam = lastTeamTouch == 0 ? 1 : 0;
                        gameManager.TeamScored(winningTeam);
                    }
                    stuckTimer = 0f;
                }
            }
        }

        
        if (transform.position.y < maxOutOfBoundsY)
        {
            if (lastTeamTouch == -1)
            {
                gameManager.ResetRally();
            }
            else
            {
                int winningTeam = lastTeamTouch == 0 ? 1 : 0;
                gameManager.TeamScored(winningTeam);
            }
        }
    }

     private void OnCollisionEnter(Collision collision)
     {
        if (pointEnded)
            return;
      
        if (collision.gameObject.CompareTag("Net"))
        {
            if (!rb.isKinematic)
            {
                Vector3 vel = rb.linearVelocity;

                vel.y *= 0.35f;

                if (Mathf.Abs(vel.z) < 2.5f)
                {
                    vel.z = lastTeamTouch == 0 ? 2.5f : -2.5f;
                }

                rb.linearVelocity = vel;
            }

            return;
        }
         
        if (
            collision.gameObject.CompareTag("Ground")
        )
        {
            pointEnded = true;

            if (lastTeamTouch == -1)
            {
                gameManager.ResetRally();

                return;
            }

            Vector3 hitPoint = collision.contacts[0].point;
            bool inAllied = IsInsideBounds(hitPoint, alliedCorners);
            bool inEnemy = IsInsideBounds(hitPoint, enemyCorners);
            int winner = -1;

            if (inAllied)
            {
                winner = 1;
            }
 
            else if (inEnemy)
            {
                winner = 0;
            }

            else
            {
                winner = lastTeamTouch == 0 ? 1 : 0;
            }

            gameManager.TeamScored(winner);
            return;
        }

        VolleyballAgent ai = collision.gameObject.GetComponent<VolleyballAgent>();
        EnemyBot enemyBot = collision.gameObject.GetComponent<EnemyBot>();
        bool isPlayerHitbox = collision.gameObject.CompareTag("PlayerHitbox");

        if (ai != null || enemyBot != null || isPlayerHitbox)
        {
            if (audioSource != null && sonidoGolpe != null)
            {
                audioSource.PlayOneShot(sonidoGolpe);
            }

            bool isJumping = false;

            Vector3 forward = collision.transform.root.forward;

            if (ai != null)
            {
                lastTeamTouch = ai.teamId;
                isJumping = !ai.IsGrounded();
                ai.RewardBallTouchExternal();
            }

            if (enemyBot != null)
            {
                lastTeamTouch = 1;
                isJumping = !enemyBot.IsGrounded();
            }

            if (isPlayerHitbox)
            {
                lastTeamTouch = 0;

                ThirdPersonController player = collision.gameObject.GetComponent<ThirdPersonController>();

                if (player != null)
                {
                    isJumping = !player.IsGrounded();
                }
            }

            float force = isJumping ? jumpHitForce : normalHitForce;

            Vector3 hitDirection = (forward * force) + (Vector3.up * upwardForce);

            if (!rb.isKinematic)
            {
                rb.linearVelocity *= 0.45f;
                rb.angularVelocity *= 0.25f;
                rb.AddForce(hitDirection,ForceMode.Impulse);
            }
        }
    }

    bool IsInsideBounds(Vector3 pos, Transform[] corners)
    {
        if (corners == null || corners.Length < 4)
        {
            return false;
        }

        float minX = float.MaxValue;
        float maxX = float.MinValue;

        float minZ = float.MaxValue;
        float maxZ = float.MinValue;

        foreach (var c in corners)
        {
            if (c.position.x < minX)
                minX = c.position.x;

            if (c.position.x > maxX)
                maxX = c.position.x;

            if (c.position.z < minZ)
                minZ = c.position.z;

            if (c.position.z > maxZ)
                maxZ = c.position.z;
        }

        return
            pos.x >= minX
            && pos.x <= maxX
            && pos.z >= minZ
            && pos.z <= maxZ;
    }

     public void ResetBallState()
    {
        pointEnded = false;

        lastTeamTouch = -1;

        stuckTimer = 0f;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}

