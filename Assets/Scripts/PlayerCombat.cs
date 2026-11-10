using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PlayerMovement movement;
    public Transform shootPoint;
    private Camera mainCamera;

    [Header("Targeting")]
    [SerializeField] private float targetRadius = 10f;
    [SerializeField] private string enemyTag = "Enemy";
    public bool IsTargeting { get; private set; }
    public Transform CurrentTarget { get; private set; }

    [Header("Ataques")]
    [SerializeField] private float normalAttackDuration = 0.35f;   
    [SerializeField] private float comboWindow = 0.6f;             
    [SerializeField] private float stabCooldown = 0.3f;
    [SerializeField] private float uppercutCooldown = 0.8f;

    private int comboIndex = 0;            
    private float comboExpireTime = 0f;    
    private float nextNormalTime = 0f;     
    private float nextStabTime = 0f;
    private float nextUppercutTime = 0f;

    [Header("Disparo")]
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private bool automaticFire = false;
    private float nextFireTime = 0f;
    private bool fireHeld = false;
    private bool firePressedThisFrame = false;

    [Header("Disparo aéreo")]
    [SerializeField] private float airShotLift1 = 4f;
    [SerializeField] private float airShotLift2 = 1.2f;
    private float airShootTimer = 0f;
    private bool isAirShooting = false;

    public bool IsAirShooting => isAirShooting;
    public float AirShootTimer => airShootTimer;

    [Header("Vibración")]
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
    }

    private void Update()
    {
        if (IsTargeting)
            FaceTarget();

        if (isAirShooting)
        {
            if (movement == null || movement.IsGrounded)
            {
                isAirShooting = false;
                airShootTimer = 0f;
            }
            else
            {
                airShootTimer += Time.deltaTime;
            }
        }

        if (automaticFire)
        {
            if (fireHeld) TryFire(false);
        }
        else
        {
            if (firePressedThisFrame) TryFire(true);
        }

        firePressedThisFrame = false;
    }

    // --- Targeting ---

    public void OnTarget(InputAction.CallbackContext context)
    {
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

    // --- Ataques ---

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        if (IsTargeting && CurrentTarget != null)
        {
            Vector3 camForward = mainCamera.transform.forward;
            Vector3 camRight = mainCamera.transform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 worldInput = camForward * movement.MoveInput.y + camRight * movement.MoveInput.x;
            worldInput.y = 0f;

            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            float localY = Vector3.Dot(worldInput, forward);
            float localX = Vector3.Dot(worldInput, right);

            if (localY > 0.5f && Mathf.Abs(localY) > Mathf.Abs(localX)) { TryStab(); return; }
            if (localY < -0.5f && Mathf.Abs(localY) > Mathf.Abs(localX)) { TryUppercut(); return; }
        }

        TryNormalAttack();
    }

    private void TryNormalAttack()
    {
        if (Time.time < nextNormalTime) return;

        bool canChain = comboIndex > 0 && comboIndex < 3 && Time.time <= comboExpireTime;

        if (canChain)
            comboIndex++;
        else
            comboIndex = 1;

        nextNormalTime = Time.time + normalAttackDuration;
        comboExpireTime = nextNormalTime + comboWindow;

        NormalAttack(comboIndex);
    }

    private void TryStab()
    {
        if (Time.time < nextStabTime) return;
        nextStabTime = Time.time + stabCooldown;
        Stab();
    }

    private void TryUppercut()
    {
        if (Time.time < nextUppercutTime) return;
        nextUppercutTime = Time.time + uppercutCooldown;
        Uppercut();
    }

    private void NormalAttack(int index)
    {
        Debug.Log($"[Attack] Normal combo #{index}");
    }

    private void Stab()
    {
        Debug.Log("[Attack] Stab");
    }

    private void Uppercut()
    {
        Debug.Log("[Attack] Uppercut");
    }

    // --- Disparo ---

    public void OnFire(InputAction.CallbackContext context)
    {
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
        if (!ignoreCooldown && Time.time < nextFireTime) return;

        nextFireTime = Time.time + fireRate;

        bool inAir = movement != null && !movement.IsGrounded;

        if (inAir)
        {
            if (!isAirShooting)
            {
                isAirShooting = true;
                airShootTimer = 0f;
            }

            float lift = 0f;
            if (airShootTimer < 1f)
                lift = airShotLift1;
            else if (airShootTimer < 2f)
                lift = airShotLift2;

            if (lift > 0f && movement != null)
                movement.ApplyAirShotLift(lift);
        }
        else
        {
            isAirShooting = false;
            airShootTimer = 0f;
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

        if (Physics.Raycast(origin, dir, out RaycastHit hit, 100f))
            endPoint = hit.point;

        ShowShotLine(origin, endPoint);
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

    // --- Vibración ---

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