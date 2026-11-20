using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemigoA : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Shoot,
        Transition,
        Airborne
    }

    public enum TipoDano
    {
        Espada,
        Disparo
    }

    private Coroutine rutinaElevacion;
    private Coroutine rutinaCaida;

    private NavMeshAgent agent;
    public Transform[] waypoints;
    private int currentTargetIndex;
    public EnemyState currentState = EnemyState.Patrol;
    
    //Detection
    private float detectionRadius = 8f;
    private Transform player;
    public float chaseStoppingDistance = 1.5f;
    public LayerMask obstacleWall; 
    public Transform eyePoint; 
    
    //posicion fija de disparo
    private Vector3 fixedShootPosition;
    
    //Salud
    public int maxHealth = 10;
    public int currentHealth;
    public float invincivilityDuration = 0.3f;
    public bool isInvincible = false;
    protected float invincivilityTimer;
    
    [Space]
    public bool canBeBounced = false;
    public float bounceCooldown = 0.5f;
    protected float lastBounceTime = 0f;
    
    //Knockback
    [Space]
    public bool canBeKnockedBack = true;
    public float knockBackHorizontalForce= 4f;
    public float knockBackVerticalForce= 2f;
    public float knockBackDuration = 0.2f;
    private float knockBackCooldown = 0.1f;
    float lastKnockBackTime = 0f;
    private float tiempoEnAire = 0f;

    private bool isKnockedBack = false;
    private float knockBackTimer = 0f;
    private Vector3 knockBackDirection;

    [Space]
    //Points
    public GameObject orb;
    public int orbOnBreakCount = 5;
    public float orbSpawnRadius = 1f;
    
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        currentHealth = maxHealth;
        currentTargetIndex = 0;
        player = GameObject.FindGameObjectWithTag("Player").transform;

        agent.stoppingDistance = 0;
        if (waypoints != null && agent != null && waypoints.Length > 0)
        {
            agent.destination = waypoints[currentTargetIndex].position;
        }
    }

    void Update()
    {
        HandleInvincibility();

        if (isKnockedBack)
        {
            HandleKnockBack();
            return;
        }

        switch (currentState)
        {
            case EnemyState.Patrol:
                if (agent != null && waypoints.Length > 0)
                {
                    if (!agent.pathPending && agent.remainingDistance < 0.05f)
                    {
                        currentTargetIndex = (currentTargetIndex + 1) % waypoints.Length;
                        agent.SetDestination(waypoints[currentTargetIndex].position);
                    }
                }

                if (CanDetectPlayer())
                {
                    currentState = EnemyState.Shoot;
                    agent.stoppingDistance = chaseStoppingDistance;
                    fixedShootPosition = transform.position;
                    agent.ResetPath();
                    agent.isStopped = true;
                }
                break;

            case EnemyState.Shoot:
                if (!CanDetectPlayer())
                {
                    agent.isStopped = false;
                    currentState = EnemyState.Transition;
                }
                break;

            case EnemyState.Transition:
                currentTargetIndex = GetNearestWaypointIndex();
                agent.stoppingDistance = 0f;
                agent.SetDestination(waypoints[currentTargetIndex].position);
                if (!agent.pathPending && agent.remainingDistance < 0.5f)
                {
                    currentState = EnemyState.Patrol;
                }
                break;

            case EnemyState.Airborne:
                if (tiempoEnAire > 0f)
                {
                    tiempoEnAire -= Time.deltaTime;
                    if (tiempoEnAire <= 0f)
                    {
                        BajarAlSuelo();
                    }
                }
                break;
        }
    }

    public bool CanDetectPlayer()
    {
        if (player == null) return false;
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > detectionRadius) return false;
        
        Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.3f;
        Vector3 direction = (player.position - origin).normalized;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, detectionRadius))
        {
            return hit.transform == player || hit.transform.IsChildOf(player);
        }
        return false;
    }

    int GetNearestWaypointIndex()
    {
        int nearest = 0;
        float minDist = float.MaxValue;
        for (int i = 0; i < waypoints.Length; i++)
        {
            float dist = Vector3.Distance(transform.position, waypoints[i].position);
            if (minDist < dist)
            {
                minDist = dist;
                nearest = i;
            }
        }
        return nearest;
    }
    
    public void TakeDamage(int damage)
    {
        if (isInvincible) return;
        
        currentHealth -= damage;
        isInvincible = true;
        invincivilityTimer = invincivilityDuration;

        if (currentState == EnemyState.Airborne)
        {
            tiempoEnAire = 1f; 
        }

        if (currentHealth <= 0)
        {
            if (agent != null)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }

            SpawnOrbOnBreak();
            Destroy(gameObject);
        }
    }

    public void RecibirGolpeEspada()
    {
        if (currentState == EnemyState.Shoot)
        {
            currentState = EnemyState.Transition;
        }

        if (currentState == EnemyState.Airborne)
        {
            tiempoEnAire = 1f;
        }
        else
        {
            ApplyKnockBack(GameObject.FindGameObjectWithTag("Player").transform.position);
        }
    }

    public void ElevarEnAire()
    {
        isKnockedBack = false;
        knockBackTimer = 0f;
        
        
        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = true;
            if (agent.enabled) agent.enabled = false;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        
        currentState = EnemyState.Airborne;
        tiempoEnAire = 1f;
        
        if(rutinaElevacion != null) StopCoroutine(rutinaElevacion);

        rutinaElevacion = StartCoroutine(SubidaSuave());
    }

    void HandleInvincibility()
    {
        if (isInvincible)
        {
            invincivilityTimer -= Time.deltaTime;
            if (invincivilityTimer <= 0f)
            {
                isInvincible = false;
            }
        }
    }

    bool CanBeBounced()
    {
        return canBeBounced && !isInvincible && (Time.time - lastBounceTime > bounceCooldown);
    }

    void RegisterBounce()
    {
        if (!CanBeBounced()) return;
        lastBounceTime = Time.time;
        TakeDamage(1);
    }

    public bool CanBeKnockedBack()
    {
        return canBeKnockedBack && !isKnockedBack && (Time.time - lastKnockBackTime > knockBackCooldown);
    }

    void ApplyKnockBack(Vector3 attackerPosition)
    {
        if (!CanBeKnockedBack()) return;
        Vector3 dir = transform.position - attackerPosition;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
        {
            dir = -transform.forward;
            dir.y = 0f;
        }

        knockBackDirection = dir.normalized;
        isKnockedBack = true;
        knockBackTimer = knockBackDuration;
        lastKnockBackTime = Time.time;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.updatePosition = false;
            agent.updateRotation = false;
        }
    }

    void HandleKnockBack()
    {
        if(!isKnockedBack) return;
        knockBackTimer -= Time.deltaTime;
        
        Vector3 velocity = knockBackDirection * knockBackHorizontalForce + Vector3.up * knockBackVerticalForce;
        transform.position += velocity * Time.deltaTime;

        if (knockBackTimer <= 0f)
        {
            isKnockedBack = false;
            if (agent != null && agent.enabled)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    transform.position = hit.position;
                }

                agent.updatePosition = true;
                agent.updateRotation = true;
                agent.Warp(transform.position);
                agent.isStopped = false;
            }
        }
    }

    private void SpawnOrbOnBreak()
    {
        if (orb == null) return;
        
        for (int i = 0; i < orbOnBreakCount; i++)
        {
            Vector3 randomOffset = Random.insideUnitCircle * orbSpawnRadius;
            randomOffset.y = Mathf.Abs(randomOffset.y);
            Vector3 spawnPosition = transform.position + randomOffset;
            
            Instantiate(orb, spawnPosition, Quaternion.identity);
        }
    }

    private IEnumerator SubidaSuave()
    {
        Vector3 posInicial = transform.position;
        Vector3 posFinal = transform.position + (Vector3.up * 3f);
        
        float duracionSubida = 0.3f; 
        float tiempo = 0f;

        while (tiempo < duracionSubida)
        {
            tiempo += Time.deltaTime;
            float t = tiempo / duracionSubida;

            t = Mathf.Sin(t * Mathf.PI * 0.5f);
            transform.position = Vector3.Lerp(posInicial, posFinal, t);
            yield return null;
        }

        transform.position = posFinal;
    }

    public void BajarAlSuelo()
    {
        if(rutinaElevacion != null) StopCoroutine(rutinaElevacion);
        if(rutinaCaida != null)  StopCoroutine(rutinaCaida);

        tiempoEnAire = -1f;
        rutinaCaida = StartCoroutine(CaidaSuave());
    }

    private IEnumerator CaidaSuave()
    {
        Vector3 posInicial = transform.position;
        Vector3 posFinal = posInicial - (Vector3.up * 3f);

       
        Collider miCollider = GetComponent<Collider>();
        if (miCollider != null) miCollider.enabled = false;

       
        if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hitFisico, 10f))
        {
            posFinal = hitFisico.point;
        }
        else if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 10f, NavMesh.AllAreas))
        {
            posFinal = navHit.position;
        }

       
        if (miCollider != null) miCollider.enabled = true;

        float duracionCaida = 0.1f;
        float tiempo = 0f;

        while (tiempo < duracionCaida)
        {
            tiempo += Time.deltaTime;
            float t = tiempo / duracionCaida;

            transform.position = Vector3.Lerp(posInicial, posFinal, t * t);
            yield return null;
        }

        transform.position = posFinal;
        currentState = EnemyState.Transition;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        if (agent != null)
        {
 
            agent.enabled = true;
            agent.Warp(posFinal);
            agent.isStopped = false;
        }
    }
}