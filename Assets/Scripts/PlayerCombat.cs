using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] GameObject AttackHitbox;
    public enum AttackState
    {
        None,
        NormalCombo,
        Stab,
        Uppercut,
        Fire,
        DiveAttack
    }

    [Header("Referencias")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private AttackHitbox attackHitboxComponent;
    public Transform shootPoint;
    private Camera mainCamera;


    [Header("Stats")]
    [SerializeField] private PlayerStats playerStats;

    [Header("Targeting")]
    [SerializeField] private float targetRadius = 10f;
    [SerializeField] private string enemyTag = "Enemy";
    public bool IsTargeting { get; private set; }
    public Transform CurrentTarget { get; private set; }

    [Header("Ataques")]
    [SerializeField] private float normalAttackDuration = 0.35f;
    [SerializeField] private float comboWindow = 0.6f;
    [SerializeField] private float stabCooldown = 0.3f;
    [SerializeField] private float stabDuration = 0.25f;
    [SerializeField] private float stabNoTargetImpulseMultiplier = 1.5f;
    [SerializeField] private float uppercutCooldown = 0.8f;
    [SerializeField] private float uppercutDuration = 0.4f;
    [SerializeField] private float diveDuration = 0.35f;
    [SerializeField] private float diveCooldown = 0.5f;
    private int comboIndex = 0;
    private float comboWindowEndTime = 0f;
    private float nextStabTime = 0f;
    private float nextUppercutTime = 0f;
    private float nextDiveTime = 0f;

    [Header("Impulso de ataque")]
    [SerializeField] private float comboImpulseSpeed = 6f;
    [SerializeField] private float comboImpulseDuration = 0.15f;
    [SerializeField] private float stabImpulseSpeed = 8f;
    [SerializeField] private float stabImpulseDuration = 0.12f;
    [SerializeField] private float uppercutLift = 6f;
    [SerializeField] private float uppercutHangTime = 0.35f;

    [Header("Hitbox")]
    [SerializeField] private float comboHitboxDuration = 0.2f;
    [SerializeField] private float stabHitboxDuration = 0.15f;
    [SerializeField] private float uppercutHitboxDuration = 0.25f;
    [SerializeField] private float diveHitboxDuration = 0.3f;

    private float hitboxEndTime = 0f;
    private bool hitboxActive = false;

    [Header("Estado de ataque")]
    public AttackState CurrentAttack { get; private set; } = AttackState.None;
    public bool IsAttacking => CurrentAttack != AttackState.None;

    private float attackEndTime = 0f;
    private float attackDuration = 0f;
    private bool attackInAir = false;

    public bool IsAttackingInAir => IsAttacking && attackInAir;
    public float AttackNormalizedTime => attackDuration > 0f
        ? Mathf.Clamp01(1f - (attackEndTime - Time.time) / attackDuration)
        : 0f;

    [Header("Disparo")]
    [SerializeField] private LayerMask fireHitMask = ~0;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private bool automaticFire = false;
    private float nextFireTime = 0f;
    private bool fireHeld = false;
    private bool firePressedThisFrame = false;

    [Header("Disparo aereo")]
    [SerializeField] private float airShotLift1 = 4f;
    [SerializeField] private float airShotLift2 = 1.2f;
    private float airShootTimer = 0f;

    public bool IsAirShooting => CurrentAttack == AttackState.Fire && attackInAir;

    [Header("Vibracion")]
    [SerializeField] private float rumbleLow = 0.3f;
    [SerializeField] private float rumbleHigh = 0.5f;
    [SerializeField] private float rumbleDuration = 0.08f;
    private Coroutine rumbleCoroutine;

    [Header("Debug disparo")]
    [SerializeField] private LineRenderer shotLine;
    [SerializeField] private float shotLineDuration = 0.1f;

    private void Start()
    {
        mainCamera = Camera.main;
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (playerStats == null) playerStats = GetComponent<PlayerStats>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (IsTargeting)
            FaceTarget();

        UpdateAttackState();

        if (movement != null && movement.IsGrounded)
            airShootTimer = 0f;
        else if (CurrentAttack == AttackState.Fire && attackInAir)
            airShootTimer += Time.deltaTime;

        if (automaticFire)
        {
            if (fireHeld) TryFire(false);
        }
        else
        {
            if (firePressedThisFrame) TryFire(true);
        }
        if (hitboxActive && Time.time >= hitboxEndTime && CurrentAttack != AttackState.DiveAttack)
            DisableHitbox();
        firePressedThisFrame = false;
    }

    private void UpdateAttackState()
    {
        if (!IsAttacking) return;

        if (CurrentAttack == AttackState.DiveAttack)
        {
            if (movement != null && movement.IsGrounded)
                EndAttack();
            return;
        }

        if (Time.time < attackEndTime) return;

        if (CurrentAttack == AttackState.NormalCombo
            && comboIndex < 3
            && Time.time <= comboWindowEndTime)
        {
            return;
        }

        EndAttack();
    }

    private void BeginAttack(AttackState state, float duration, bool inAir)
    {
        CurrentAttack = state;
        attackDuration = duration;
        attackEndTime = Time.time + duration;
        attackInAir = inAir;
    }

    private void EndAttack()
    {
        if (CurrentAttack == AttackState.DiveAttack)
            nextDiveTime = Time.time + diveCooldown;

        CurrentAttack = AttackState.None;
        attackDuration = 0f;
        attackEndTime = 0f;
        attackInAir = false;
        comboIndex = 0;
        comboWindowEndTime = 0f;
        DisableHitbox();
    }

    public void CancelAttack()
    {
        if (IsAttacking) EndAttack();
    }

    public void OnTarget(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f) return;
        if (context.started)
        {
            IsTargeting = true;
            FindTarget();
        }
        else if (context.canceled)
        {
            IsTargeting = false;
            CurrentTarget = null;
        }
    }

    private void FindTarget()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, targetRadius);
        float best = float.MaxValue;
        CurrentTarget = null;

        foreach (var h in hits)
        {
            if (!h.CompareTag(enemyTag)) continue;
            float d = (h.transform.position - transform.position).sqrMagnitude;
            if (d < best) { best = d; CurrentTarget = h.transform; }
        }
    }

    private void FaceTarget()
    {
        if (CurrentTarget == null) return;
        Vector3 dir = CurrentTarget.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f) return;
        if (!context.performed) return;

        bool inAir = movement != null && !movement.IsGrounded;

        if (inAir)
        {
            TryDiveAttack();
            return;
        }

        if (IsTargeting)
        {
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 camForward = mainCamera.transform.forward;
            Vector3 camRight = mainCamera.transform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 worldInput = camForward * movement.MoveInput.y + camRight * movement.MoveInput.x;
            worldInput.y = 0f;

            float localY = Vector3.Dot(worldInput, forward);
            float localX = Vector3.Dot(worldInput, right);

            if (localY > 0.5f && Mathf.Abs(localY) > Mathf.Abs(localX) && playerStats != null && playerStats.hasStab) 
            { 
                TryStab();
                return; 
            }

            if (localY < -0.5f && Mathf.Abs(localY) > Mathf.Abs(localX) && playerStats != null && playerStats.hasUpperCut)
            {
                TryUppercut(); 
                return;
            }
        }

        TryNormalAttack();
    }

    private void TryNormalAttack()
    {
        bool canStartNew = !IsAttacking;
        bool canChain = CurrentAttack == AttackState.NormalCombo
                        && comboIndex > 0 && comboIndex < 3
                        && Time.time >= attackEndTime
                        && Time.time <= comboWindowEndTime;

        if (!canStartNew && !canChain) return;

        bool inAir = movement != null && !movement.IsGrounded;

        if (canChain)
            comboIndex++;
        else
            comboIndex = 1;

        BeginAttack(AttackState.NormalCombo, normalAttackDuration, inAir);
        comboWindowEndTime = attackEndTime + comboWindow;

        NormalAttack(comboIndex);
    }

    private void TryStab()
    {
        if (IsAttacking) return;
        if (Time.time < nextStabTime) return;

        bool inAir = movement != null && !movement.IsGrounded;

        float attackDur = stabDuration;
        float impulseDur = stabImpulseDuration;

        if (!inAir)
        {
            if (IsTargeting && CurrentTarget != null)
            {
                Vector3 toTarget = CurrentTarget.position - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                float travelTime = distance / Mathf.Max(0.01f, stabImpulseSpeed);
                impulseDur = Mathf.Max(travelTime + 0.05f, stabImpulseDuration);
            }
            else
            {
                impulseDur = stabImpulseDuration * stabNoTargetImpulseMultiplier;
            }
            attackDur = Mathf.Max(stabDuration, impulseDur);
        }

        nextStabTime = Time.time + stabCooldown + attackDur;
        BeginAttack(AttackState.Stab, attackDur, inAir);
        Stab(impulseDur);
    }

    private void TryUppercut()
    {
        if (IsAttacking) return;
        if (Time.time < nextUppercutTime) return;

        bool inAir = movement != null && !movement.IsGrounded;
        nextUppercutTime = Time.time + uppercutCooldown + uppercutDuration;
        BeginAttack(AttackState.Uppercut, uppercutDuration, inAir);
        Uppercut();
    }

    private void TryDiveAttack()
    {
        if (IsAttacking) return;
        if (Time.time < nextDiveTime) return;

        BeginAttack(AttackState.DiveAttack, float.MaxValue, true);
        DiveAttack();
    }

    private void NormalAttack(int index)
    {
        if (!attackInAir && movement != null)
            movement.ApplyAttackImpulse(comboImpulseSpeed, comboImpulseDuration);

        int dmg = playerStats != null
            ? playerStats.GetAttackDamage(AttackState.NormalCombo, index)
            : 1;
        EnableHitbox(comboHitboxDuration, dmg);
    }

    private void Stab(float impulseDuration)
    {
        float hitboxDuration = stabHitboxDuration;

        if (!attackInAir && movement != null)
        {
            if (IsTargeting && CurrentTarget != null)
            {
                Vector3 toTarget = CurrentTarget.position - transform.position;
                toTarget.y = 0f;
                movement.ApplyAttackImpulse(toTarget.normalized, stabImpulseSpeed, impulseDuration);
            }
            else
            {
                float speed = stabImpulseSpeed * stabNoTargetImpulseMultiplier;
                movement.ApplyAttackImpulse(speed, impulseDuration);
            }

            hitboxDuration = impulseDuration;
        }

        int dmg = playerStats != null ? playerStats.GetAttackDamage(AttackState.Stab) : 1;
        EnableHitbox(hitboxDuration, dmg);
    }

    private void Uppercut()
    {
        if (movement != null)
        {
            movement.ApplyUppercutLift(uppercutLift, uppercutHangTime);
        }

        int dmg = playerStats != null ? playerStats.GetAttackDamage(AttackState.Uppercut) : 1;
        EnableHitbox(uppercutHitboxDuration, dmg);
    }

    private void DiveAttack()
    {
        if (movement != null)
            movement.ApplyAirShotLift(-8f);

        int dmg = playerStats != null ? playerStats.GetAttackDamage(AttackState.DiveAttack) : 1;
        EnableHitbox(float.MaxValue, dmg);
    }

    private void EnableHitbox(float duration, int damage)
    {
        if (AttackHitbox == null) return;
        if (attackHitboxComponent != null)
        {
            attackHitboxComponent.SetDamage(damage);
            attackHitboxComponent.esUpperCut = (CurrentAttack == AttackState.Uppercut);
            attackHitboxComponent.esDiveAttack = (CurrentAttack == AttackState.DiveAttack);
        }

        AttackHitbox.SetActive(true);
        hitboxActive = true;
        hitboxEndTime = attackEndTime;
    }

    private void DisableHitbox()
    {
        if (AttackHitbox == null) return;
        AttackHitbox.SetActive(false);
        hitboxActive = false;
        hitboxEndTime = 0f;
    }

    public void OnFire(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f) return;
        if (context.performed)
        {
            fireHeld = true;
            firePressedThisFrame = true;
        }
        else if (context.canceled)
        {
            fireHeld = false;
        }
    }

    private void TryFire(bool ignoreCooldown)
    {
        if (IsAttacking && CurrentAttack != AttackState.Fire) return;
        if (!ignoreCooldown && Time.time < nextFireTime) return;

        bool inAir = movement != null && !movement.IsGrounded;

        if (CurrentAttack != AttackState.Fire)
            BeginAttack(AttackState.Fire, fireRate, inAir);
        else
        {
            attackEndTime = Time.time + fireRate;
            attackDuration = fireRate;
            attackInAir = inAir;
        }

        nextFireTime = Time.time + fireRate;

        if (inAir)
        {
            float lift = 0f;
            if (airShootTimer < 1f) lift = airShotLift1;
            else if (airShootTimer < 2f) lift = airShotLift2;

            if (lift > 0f && movement != null)
                movement.ApplyAirShotLift(lift);
        }

        Rumble();

        Vector3 origin = shootPoint != null ? shootPoint.position : transform.position;

        Vector3 dir;

        if (IsTargeting && CurrentTarget != null)
            dir = (CurrentTarget.position - origin).normalized;
        else
        {
            dir = transform.forward;
            dir.y = 0f;
            dir.Normalize();
        }

        Vector3 endPoint = origin + dir * 100f;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, 100f, fireHitMask, QueryTriggerInteraction.Collide))
        {
            endPoint = hit.point;
            TryDamageEnemy(hit.transform, playerStats != null ? playerStats.GetFireDamage() : 1);
        }

        ShowShotLine(origin, endPoint);
    }

    private void TryDamageEnemy(Transform target, int damage)
    {
        if (target == null) return;
        if (!target.CompareTag("Enemy")) return;

        EnemigoA enemigoA = target.GetComponentInParent<EnemigoA>();
        if (enemigoA != null)
        {
            enemigoA.TakeDamage(damage);
            return;
        }

        HitEnemy hitEnemy = target.GetComponentInParent<HitEnemy>();
        if (hitEnemy != null)
        {
            hitEnemy.TakeDamage(damage);
            return;
        }

        BombEnemy bombEnemy = target.GetComponentInParent<BombEnemy>();
        if (bombEnemy != null)
        {
            bombEnemy.TakeDamage(damage);
            return;
        }
    }


    private void ShowShotLine(Vector3 start, Vector3 end)
    {
        if (shotLine == null) return;

        StopCoroutine(nameof(HideShotLine));
        shotLine.enabled = true;
        shotLine.SetPosition(0, start);
        shotLine.SetPosition(1, end);
        StartCoroutine(nameof(HideShotLine));
    }

    private System.Collections.IEnumerator HideShotLine()
    {
        yield return new WaitForSeconds(shotLineDuration);
        if (shotLine != null) shotLine.enabled = false;
    }

    private void Rumble()
    {
        if (Gamepad.current == null) return;
        if (rumbleCoroutine != null) StopCoroutine(rumbleCoroutine);
        Gamepad.current.SetMotorSpeeds(rumbleLow, rumbleHigh);
        rumbleCoroutine = StartCoroutine(StopRumbleAfter(rumbleDuration));
    }

    private System.Collections.IEnumerator StopRumbleAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        if (Gamepad.current != null)
            Gamepad.current.SetMotorSpeeds(0f, 0f);
    }
}