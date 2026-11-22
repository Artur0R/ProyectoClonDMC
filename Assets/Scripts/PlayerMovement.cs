using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private CharacterController cc;
    private Camera mainCamera;
    private Vector3 referenceForward;
    private Vector3 referenceRight;

    private PlayerCombat combat;
    private PlayerStats stats;

    [Header("Movimiento")]
    private float gravity = -9.8f;
    private float speed = 5f;
    private float targetSpeedMultiplier = 0.5f;
    private float jumpForce = 6f;
    private Vector3 verticalVelocity;

    public Vector2 moveInput;
    private Vector2 lastRawInput = Vector2.zero;

    private Vector3 lockedWorldDirection = Vector3.zero;
    private bool hasDirection = false;

    [Header("Salto con targeting")]
    [SerializeField] private float sideRollDistance = 2f;
    [SerializeField] private float forwardJumpForce = 5f;
    [SerializeField] private float forwardJumpDistance = 2.5f;
    [SerializeField] private float backwardJumpForce = 2f;
    [SerializeField] private float backwardJumpDistance = 2f;
    [SerializeField] private float targetingJumpThreshold = 0.3f;
    [SerializeField] private float jumpMoveSpeed = 9f;
    private float pendingSideDistance = 0f;
    private float pendingSideSign = 0f;
    private Vector3 pendingForwardMove = Vector3.zero;
    private Vector3 pendingJumpMove = Vector3.zero;

    [Header("Impulso de ataque")]
    private Vector3 attackImpulseVelocity = Vector3.zero;
    private float attackImpulseEndTime = 0f;
    [SerializeField] private float hangTimeGravityMultiplier = 0.3f;
    private float hangTimeEndTime = 0f;

    public bool IsHanging => Time.time < hangTimeEndTime; 
    public Vector2 MoveInput => moveInput;
    public Vector3 LockedDirection => lockedWorldDirection;
    public bool HasDirection => hasDirection;
    public bool IsGrounded => cc != null && cc.isGrounded;
    public float MaxSpeed => speed;
    public float CurrentSpeed => hasDirection && moveInput.sqrMagnitude > 0.01f
        ? speed * Mathf.Clamp01(moveInput.magnitude)
        : 0f;
    public bool CanMove => combat == null || !combat.IsAttacking;



    private void Start()
    {
        mainCamera = Camera.main;
        cc = GetComponent<CharacterController>();
        combat = GetComponent<PlayerCombat>();
        stats = GetComponent<PlayerStats>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        HandleMovement();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f) return;
        if (!context.performed || !cc.isGrounded) return;

        if (combat != null && combat.IsAttacking)
            combat.CancelAttack();

        bool targeting = combat != null && combat.IsTargeting;
        bool canTargetDash = stats != null && stats.hasTargetDash;

        if (!targeting || !canTargetDash)
        {
            verticalVelocity.y = jumpForce;
            return;
        }

        Vector3 forward;
        if (combat.CurrentTarget != null)
        {
            forward = combat.CurrentTarget.position - transform.position;
            forward.y = 0f;
            forward.Normalize();
        }
        else
        {
            forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        Vector3 camForward = mainCamera.transform.forward;
        Vector3 camRight = mainCamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 worldInput = camForward * moveInput.y + camRight * moveInput.x;
        worldInput.y = 0f;

        float localY = Vector3.Dot(worldInput, forward);
        float localX = Vector3.Dot(worldInput, right);

        if (new Vector2(localX, localY).magnitude < targetingJumpThreshold)
        {
            verticalVelocity.y = jumpForce;
            return;
        }

        pendingSideDistance = 0f;
        pendingSideSign = 0f;
        pendingForwardMove = Vector3.zero;

        if (Mathf.Abs(localX) > Mathf.Abs(localY))
        {
            pendingSideDistance = sideRollDistance;
            pendingSideSign = Mathf.Sign(localX);
        }
        else if (localY > 0f)
        {
            verticalVelocity.y = forwardJumpForce;
            pendingForwardMove = forward * (Mathf.Clamp01(localY) * forwardJumpDistance);
        }
        else
        {
            verticalVelocity.y = backwardJumpForce;
            pendingForwardMove = -forward * (Mathf.Clamp01(-localY) * backwardJumpDistance);
        }
    }

    public void ApplyAirShotLift(float lift)
    {
        verticalVelocity.y = lift;
    }

    public void ApplyAttackImpulse(float speed, float duration)
    {
        ApplyAttackImpulse(transform.forward, speed, duration);
    }

    public void ApplyAttackImpulse(Vector3 direction, float speed, float duration)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        direction.Normalize();

        attackImpulseVelocity = direction * speed;
        attackImpulseEndTime = Time.time + duration;
    }
    public void ApplyUppercutLift(float lift, float hangDuration)
    {
        verticalVelocity.y = lift;

        if (hangDuration > 0f)
            hangTimeEndTime = Time.time + hangDuration;
    }

    private void HandleMovement()
    {
        bool targeting = combat != null && combat.IsTargeting;
        bool inputActive = moveInput.sqrMagnitude > 0.01f;
        bool wasInputActive = lastRawInput.sqrMagnitude > 0.01f;
        bool attacking = combat != null && combat.IsAttacking;
        bool isGroundFire = combat != null
                            && combat.CurrentAttack == PlayerCombat.AttackState.Fire
                            && !combat.IsAttackingInAir;
        bool blockMovement = attacking && !isGroundFire;

        if (inputActive && !wasInputActive)
        {
            referenceForward = mainCamera.transform.forward;
            referenceRight = mainCamera.transform.right;
            referenceForward.y = 0f;
            referenceRight.y = 0f;
            referenceForward.Normalize();
            referenceRight.Normalize();
        }

        if (inputActive)
        {
            Vector3 dir = referenceForward * moveInput.y + referenceRight * moveInput.x;
            if (dir.sqrMagnitude > 0.0001f)
            {
                lockedWorldDirection = dir.normalized;
                hasDirection = true;
                if (!targeting)
                    transform.forward = lockedWorldDirection;
            }
        }
        else
        {
            hasDirection = false;
            lockedWorldDirection = Vector3.zero;
        }

        lastRawInput = moveInput;

        Vector3 horizontalVelocity = Vector3.zero;
        if (!blockMovement && hasDirection && inputActive)
        {
            float magnitude = Mathf.Clamp01(moveInput.magnitude);
            float currentSpeed = targeting ? speed * targetSpeedMultiplier : speed;
            horizontalVelocity = lockedWorldDirection * (currentSpeed * magnitude);
        }

        Vector3 jumpStep = Vector3.zero;

        if (pendingForwardMove.sqrMagnitude > 0.0001f)
        {
            Vector3 step = pendingForwardMove.normalized * jumpMoveSpeed * Time.deltaTime;
            if (step.magnitude >= pendingForwardMove.magnitude)
            {
                step = pendingForwardMove;
                pendingForwardMove = Vector3.zero;
            }
            else
            {
                pendingForwardMove -= step;
            }
            jumpStep = step;
        }

        if (pendingSideDistance > 0f)
        {
            float stepDist = Mathf.Min(jumpMoveSpeed * Time.deltaTime, pendingSideDistance);

            Vector3 sideDir;
            if (targeting && combat.CurrentTarget != null)
            {
                Vector3 toTarget = combat.CurrentTarget.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.0001f)
                    sideDir = Vector3.Cross(Vector3.up, toTarget.normalized).normalized * pendingSideSign;
                else
                    sideDir = transform.right * pendingSideSign;
            }
            else
            {
                sideDir = transform.right * pendingSideSign;
            }

            jumpStep += sideDir * stepDist;
            pendingSideDistance -= stepDist;
            if (pendingSideDistance <= 0f) pendingSideDistance = 0f;
        }

        if (attackImpulseVelocity.sqrMagnitude > 0.0001f
    && combat != null && combat.IsTargeting && combat.CurrentTarget != null)
        {
            Vector3 toTarget = combat.CurrentTarget.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.5f)
            {
                attackImpulseVelocity = Vector3.zero;
                attackImpulseEndTime = 0f;
            }
        }

        Vector3 impulseStep = Vector3.zero;
        if (Time.time < attackImpulseEndTime)
            impulseStep = attackImpulseVelocity * Time.deltaTime;
        else
            attackImpulseVelocity = Vector3.zero;

        if (cc.isGrounded && verticalVelocity.y < 0f)
            verticalVelocity.y = -2f;
        else
        {
            float g = IsHanging ? gravity * hangTimeGravityMultiplier : gravity;
            verticalVelocity.y += g * Time.deltaTime;
        }
        if (cc.isGrounded && hangTimeEndTime > 0f)
            hangTimeEndTime = 0f;

        Vector3 displacement = new Vector3(horizontalVelocity.x, verticalVelocity.y, horizontalVelocity.z) * Time.deltaTime;
        displacement += jumpStep;
        displacement += impulseStep;

        cc.Move(displacement);
    }
}
