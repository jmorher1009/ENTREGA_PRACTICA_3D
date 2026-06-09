using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

[RequireComponent(typeof(CharacterController))]
public class VolleyballAgent : Agent
{
    [Header("Referencias")]
    public Transform ball;
    public Rigidbody ballRb;
    public Transform teammate;
    public Transform net;

    [Header("Campo")]
    public Transform[] alliedCorners;
    public Transform[] enemyCorners;

    [Header("Equipo")]
    public int teamId=0;

    [Header("Spawn")]
    public Transform spawnPoint;

    [Header("Movimiento")]
    public float moveSpeed = 5f;
    public float jumpForce = 0.8f;
    public float gravity = -12f;
    public float rotationSpeed = 6f;

    [Header("Air Control")]
    [Range(0f, 1f)]
    public float airControlMultiplier = 0.08f;

    [Header("Ground Check")]
    public LayerMask groundMask;
    public Transform groundCheck;
    public float groundDistance = 0.3f;

    [Header("Rewards")]
    public float touchBallReward = 0.35f;
    public float airTouchReward = 0.15f;
    public float goodDirectionReward = 0.75f;
    public float scorePointReward = 3f;
    public float losePointPunishment = -1.5f;
    public float netTouchPunishment = -1.5f;

    [Header("Training")]
    public bool receivesTrainingRewards = true;

    CharacterController controller;
    Animator animator;

    Vector3 velocity;
    bool isGrounded;
    public Vector3 StartPosition;
    Quaternion startRotation;
    bool isFrozen = false;
    float jumpCooldown = 0f;
    bool referencesReady = false;

    //INICIALIZA EL AGENTE
    public override void Initialize()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        TryFindReferences();

        if (spawnPoint != null)
        {
            StartPosition = spawnPoint.position;
            startRotation = spawnPoint.rotation;
        }
        else
        {
            StartPosition = transform.position;
            startRotation = transform.rotation;
        }
    }
    //BUSCAR REFERENCIAS SI NO ESTÁN ASIGNADAS EN EL INSPECTOR
    void TryFindReferences()
    {
        if (referencesReady) return;

        if (ball == null)
        {
            GameObject ballObj = GameObject.FindGameObjectWithTag("Ball");
            if (ballObj != null) ball = ballObj.transform;
        }

        if (ballRb == null && ball != null)
            ballRb = ball.GetComponent<Rigidbody>();

        if (net == null)
        {
            GameObject netObj = GameObject.FindGameObjectWithTag("Net");
            if (netObj != null) net = netObj.transform;
        }

        if (ball != null && ballRb != null && net != null)
            referencesReady = true;
    }
    
    public override void OnEpisodeBegin()
    {
        if (Academy.Instance.IsCommunicatorOn)
        {
            ResetAgent(StartPosition);
        }
    }
    //RESETEA EL AGENTE
    public void ResetAgent(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        transform.rotation = startRotation;
        controller.enabled = true;
        velocity = Vector3.zero;
    }
    //CONGELA O DESCONGELA EL AGENTE
    public void SetFrozen(bool frozen)
    {
        isFrozen = frozen;
    }

    public void ResetAgentState()
    {
        velocity = Vector3.zero;

        jumpCooldown = 0f;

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

    //RECOLECTA TODAS LAS OBSERVACIONES NECESARIAS PARA EL APRENDIZAJE DEL AGENTE
    public override void CollectObservations(VectorSensor sensor)
    {
        TryFindReferences();

        if (ball == null || ballRb == null || net == null)
        {
            for (int i = 0; i < 30; i++) sensor.AddObservation(0f);
            return;
        }

        Vector3 safeBallVelocity = ballRb.linearVelocity;
        if (float.IsNaN(safeBallVelocity.x) || float.IsNaN(safeBallVelocity.y) || float.IsNaN(safeBallVelocity.z))
            safeBallVelocity = Vector3.zero;

        sensor.AddObservation(ball.position - transform.position);
        sensor.AddObservation(safeBallVelocity);
        sensor.AddObservation(ball.position + safeBallVelocity * 0.4f - transform.position);
        sensor.AddObservation(transform.forward);
        sensor.AddObservation(velocity);
        sensor.AddObservation(isGrounded ? 1f : 0f);

        if (teammate != null)
            sensor.AddObservation(teammate.position - transform.position);
        else
            sensor.AddObservation(Vector3.zero);

        sensor.AddObservation(net.position - transform.position);

        if (enemyCorners != null && enemyCorners.Length >= 4)
            sensor.AddObservation(GetCourtCenter(enemyCorners) - transform.position);
        else
            sensor.AddObservation(Vector3.zero);

        sensor.AddObservation(transform.localPosition);
        sensor.AddObservation(ball.position.y);

        Vector3 toBall = ball.position - transform.position;
        float approaching = 0f;
        if (safeBallVelocity.magnitude > 0.01f && toBall.magnitude > 0.01f)
            approaching = Vector3.Dot(safeBallVelocity.normalized, -toBall.normalized);

        sensor.AddObservation(approaching);
    }
    //RECIBE LAS ACCIONES DECIDIDAS POR EL MODELO Y LAS EJECUTA EN EL ENTORNO
    public override void OnActionReceived(ActionBuffers actions)
    {
        TryFindReferences();

        if (ball == null || ballRb == null || net == null) return;
        if (isFrozen) return;

        float moveX = actions.ContinuousActions[0];
        float moveZ = actions.ContinuousActions[1];
        float jump = actions.ContinuousActions[2];

        if (Mathf.Abs(moveX) < 0.15f) moveX = 0f;
        if (Mathf.Abs(moveZ) < 0.15f) moveZ = 0f;

        if (jumpCooldown > 0f) jumpCooldown -= Time.deltaTime;

        GroundCheck();

        Vector3 move = new Vector3(moveX, 0f, moveZ);
        if (move.magnitude > 1f) move.Normalize();

        float currentAirControl = isGrounded ? 1f : airControlMultiplier;
        controller.Move(move * moveSpeed * currentAirControl * Time.deltaTime);

        if (move.magnitude > 0.4f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        Vector3 toBall = ball.position - transform.position;
        Vector3 horizontalToBall = new Vector3(toBall.x, 0f, toBall.z);
        float horizontalDistance = horizontalToBall.magnitude;
        Vector3 ballVelocity = ballRb.linearVelocity;
        float approaching = Vector3.Dot(horizontalToBall.normalized, ballVelocity.normalized);

        float distToNet = Mathf.Abs(transform.position.z - net.position.z);
        bool tooCloseToNet = distToNet < 1.2f;

        bool jumpOpportunity =
            horizontalDistance < 2.2f &&
            ball.position.y > 1.5f &&
            ball.position.y < 5.5f &&
            approaching > 0.2f;

        if (jump > 0.5f && jumpOpportunity && isGrounded && jumpCooldown <= 0f && !tooCloseToNet)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
            jumpCooldown = 0.45f;
            if (animator != null) animator.SetTrigger("Jump");
            AddReward(0.05f);
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(Vector3.up * velocity.y * Time.deltaTime);

        if (!IsInsideBounds(transform.position, alliedCorners))
            AddReward(-0.002f);

        bool ballEnemySide = ball.position.z > net.position.z;
        bool ballComing = ballRb.linearVelocity.z < 0f;

        if (ballEnemySide && !ballComing)
        {
            Vector3 centerPos = GetCourtCenter(alliedCorners);
            float distToCenter = Vector3.Distance(transform.position, centerPos);
            AddReward(-distToCenter * 0.0004f);
            AddReward(-move.magnitude * 0.0002f);
        }

        ClampInsideCourt();
        UpdateAnimations(move);
    }

    //COMPRUEBA SI EL AGENTE ESTÁ TOCANDO EL SUELO
    void GroundCheck()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        if (isGrounded && velocity.y < 0) velocity.y = -2f;
    }
    // FUNCION QUE LLAMA LA PELOTA (PUBLICA)
    public void RewardBallTouchExternal()
    {
        RewardBallTouch();
    }
    //MISMA FUNCIÓN PERO PRIVADA
    void RewardBallTouch()
    {
        AddReward(touchBallReward);
        if (!isGrounded) AddReward(airTouchReward);

        if (enemyCorners == null || enemyCorners.Length < 4) return;

        Vector3 enemyCenter = GetCourtCenter(enemyCorners);
        Vector3 ballDirection = ballRb.linearVelocity.normalized;
        Vector3 desiredDirection = (enemyCenter - ball.position).normalized;

        Vector3 flatBallDir = new Vector3(ballDirection.x, 0, ballDirection.z).normalized;
        Vector3 flatDesiredDir = new Vector3(desiredDirection.x, 0, desiredDirection.z).normalized;

        float alignment = Vector3.Dot(flatBallDir, flatDesiredDir);
        if (alignment > 0.7f) AddReward(goodDirectionReward);

        bool crossedNet =
            (teamId == 0 && ball.position.z > net.position.z) ||
            (teamId == 1 && ball.position.z < net.position.z);

        bool offensiveShot = ballRb.linearVelocity.y < -0.5f;

        if (crossedNet && offensiveShot) AddReward(0.25f);
    }
    //RECOMPENSA POR HACER UN PUNTO
    public void RewardPoint()
    {
        AddReward(scorePointReward);
    }
    //CASTIGO POR NO HACER EL PUNTO
    public void PunishMiss()
    {
        AddReward(losePointPunishment);
    }
    //FUNCION QUE DETECTA SI EL AGENTE ESTÁ O NO DENTRO DE LOS LÍMITES DEL CAMPO
    bool IsInsideBounds(Vector3 pos, Transform[] corners)
    {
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
    //FUNCION QUE MANTIENE AL AGENTE DENTRO DE LOS LÍMITES DEL CAMPO
    void ClampInsideCourt()
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        foreach (var c in alliedCorners)
        {
            if (c.position.x < minX) minX = c.position.x;
            if (c.position.x > maxX) maxX = c.position.x;
            if (c.position.z < minZ) minZ = c.position.z;
            if (c.position.z > maxZ) maxZ = c.position.z;
        }

        Vector3 pos = transform.position;
        float margin = 0.3f;

        pos.x = Mathf.Clamp(pos.x, minX + margin, maxX - margin);
        pos.z = Mathf.Clamp(pos.z, minZ + margin, maxZ - margin);

        transform.position = pos;
    }
    //CENTRO DE LA PISTA
    Vector3 GetCourtCenter(Transform[] corners)
    {
        Vector3 center = Vector3.zero;
        foreach (var c in corners) center += c.position;
        return center / corners.Length;
    }
    //ACTUALIZAR ANIMACIONES
    void UpdateAnimations(Vector3 move)
    {
        if (animator == null) return;
        animator.SetBool("isRunning", move.magnitude > 0.1f);
    }
    //HEURISTICA PARA CONTROL MANUAL CON TECLADO
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var actions = actionsOut.ContinuousActions;
        actions[0] = Input.GetAxisRaw("Horizontal");
        actions[1] = Input.GetAxisRaw("Vertical");
        actions[2] = Input.GetKey(KeyCode.Space) ? 1f : 0f;
    }

    //FUNCIÓN PUBLICA PARA COMPROBAR SI EL AGENTE ESTÁ TOCANDO EL SUELO, SE USA EN LA ANIMACIÓN DE SALTO
    public bool IsGrounded()
    {
        return isGrounded;
    }
}