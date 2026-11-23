using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class HitEnemy : MonoBehaviour
{
    [SerializeField] private Transform player;
     private NavMeshAgent agent;
    public float hitDistance = 1.8f;
    public float detectionRadius = 10f; // distancia a la que detecta al player
    public float loseRadius = 15f; // si el player se aleja más que esto, lo pierde y se queda quieto

    public enum EnemyState
    {
        Chase, 
        Attack, 
        AirBorne,
        Idle // quieto hasta detectar al player
    }
    public EnemyState currentState = EnemyState.Chase;
    public float damageInterval = 1f; // cada cuántos segundos hace daño
    public float damageTimer; // tiempo que falta para el siguiente golpe
    public float bounceDistance = 3f;

    public int attackDamage = 10;
    [Header("Retroceso")]
    public float knockBackDuration = 0.2f; // cuánto dura el retroceso (más alto = más lento)
    public float knockBackHorizontalForce = 4f;
    public float knockBackVerticalForce = 2f; // pequeño salto hacia arriba
    private bool isKnockedBack = false;
    private float knockBackTimer = 0f;
    private Vector3 knockBackDirection;
    private Vector3 airPosition;

    [Header("Uppercut")]
    private float airTime = 0f;
    private Coroutine liftRoutine;
    private Coroutine fallRoutine;

    [Header("Health")]
    public int maxHealth = 5;
    public int currentHealth;
    public int swordDamage = 1; // daño que recibe por cada espadazo

    [Header("Sword stun")]
    public float swordStunDuration = 0.5f; // tiempo sin poder atacar después de un espadazo
    private float swordStunTimer = 0f;

    [Header("Gem drop")]
    public GameObject redGemPrefab;
    public GameObject greenGemPrefab;
    public int redGemCount = 5;
    [Range(0f, 1f)] public float greenGemChance = 0.3f; // probabilidad de soltar una gema verde
    public float gemSpawnRadius = 1f;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform; // busca al player de la escena

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        currentHealth = maxHealth;
        currentState = EnemyState.Idle; // parte quieto hasta detectar al player
    }

    void Update()
    {
        if (swordStunTimer > 0f) swordStunTimer -= Time.deltaTime;

        if (isKnockedBack) // mientras retrocede no persigue ni ataca
        {
            HandleKnockBack();
            return;
        }

        //Chase();

        if (currentState == EnemyState.Idle && Vector3.Distance(transform.position, player.position) <= detectionRadius)
        {
            currentState = EnemyState.Chase; // detectó al player: lo persigue
        }
        else if ((currentState == EnemyState.Chase || currentState == EnemyState.Attack) && Vector3.Distance(transform.position, player.position) > loseRadius)
        {
            currentState = EnemyState.Idle; // perdió al player: se queda quieto
        }

        if (currentState == EnemyState.Chase && Vector3.Distance(transform.position, player.position) <= hitDistance)
        {
            currentState = EnemyState.Attack;
            damageTimer = 0f; // en 0 para que el primer golpe sea de inmediato
        }

        switch (currentState)
        {
            case EnemyState.Idle:
                Idle();
                break;

            case EnemyState.Chase:
                Chase();
                break;

            case EnemyState.Attack:
                Attack();
                break;
            case EnemyState.AirBorne:
                if (airTime > 0f)
                {
                    airTime -= Time.deltaTime;
                    if (airTime <= 0f)
                    {
                        DownFloor();
                    }
                }
                break;
        }
    }

    private void Idle()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true; // quieto esperando al player
    }

    private void Chase()
    {
        agent.destination = player.position;
        agent.isStopped = false;
    }

    private void Attack()
    {
        if (swordStunTimer > 0f) return; // no puede atacar mientras recibe espadazos

        damageTimer -= Time.deltaTime; // descuenta el tiempo

        if (damageTimer <= 0) // si ya toca golpear al player
        {
            player.GetComponent<PlayerStats>()?.TakeDamage(10); // le pega al player
            

            ApplyKnockBack(player.position); // se aleja poco a poco, no de golpe

            damageTimer = damageInterval; // se reinicia el temporizador

            currentState = EnemyState.Chase; // lo vuelve a perseguir
        }
        else if (Vector3.Distance(transform.position, player.position) >= hitDistance) // si el player se aleja
        {
            currentState = EnemyState.Chase; // lo vuelve a perseguir
        }
    }

    void ApplyKnockBack(Vector3 attackerPosition)
    {
        Vector3 dir = transform.position - attackerPosition;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) { dir = -transform.forward; dir.y = 0f; }

        knockBackDirection = dir.normalized;
        isKnockedBack = true;
        knockBackTimer = knockBackDuration;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.updatePosition = false;
            agent.updateRotation = false;
        }
    }

    void HandleKnockBack()
    {
        knockBackTimer -= Time.deltaTime;

        Vector3 velocity = knockBackDirection * knockBackHorizontalForce + Vector3.up * knockBackVerticalForce;
        transform.position += velocity * Time.deltaTime;

        if (knockBackTimer <= 0f)
        {
            isKnockedBack = false;
            if (agent != null && agent.enabled)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    transform.position = hit.position;

                agent.updatePosition = true;
                agent.updateRotation = true;
                agent.Warp(transform.position);
                agent.isStopped = false;
            }
        }
    }

    public void LiftIntoTheAir()
    {
        isKnockedBack = false;
        knockBackTimer = 0f;

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = true;
            if (agent.enabled) agent.enabled = false;
        }

        currentState = EnemyState.AirBorne;
        airTime = 1f;

        if (liftRoutine != null) StopCoroutine(liftRoutine);
        liftRoutine = StartCoroutine(SoftAscent());
    }

    public void KeepOnAir() // si le pegas mientras está en el aire, se queda arriba un poco más
    {
        if (currentState != EnemyState.AirBorne) return;

        if (fallRoutine != null)
        {
            StopCoroutine(fallRoutine);
            fallRoutine = null;
            transform.position = airPosition; // vuelve a la altura de vuelo
        }

        airTime = Mathf.Min(Mathf.Max(airTime, 0f) + 0.5f, 2f);
    }

    public void DownFloor()
    {
        if (fallRoutine != null) return;
        if (liftRoutine != null) StopCoroutine(liftRoutine);
        airTime = -1f;
        fallRoutine = StartCoroutine(SoftFall());
    }

    private IEnumerator SoftAscent()
    {
        Vector3 startPos = transform.position;
        Vector3 endPos = transform.position + (Vector3.up * 3f);
        float riseDuration = 0.3f;
        float elapsed = 0f;

        while (elapsed < riseDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Sin((elapsed / riseDuration) * Mathf.PI * 0.5f);
            transform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }
        transform.position = endPos;
        airPosition = endPos;
    }

    private IEnumerator SoftFall()
    {
        Vector3 startPos = transform.position;
        Vector3 endPos = startPos - (Vector3.up * 3f);

        Collider ownCollider = GetComponent<Collider>();
        if (ownCollider != null) ownCollider.enabled = false;

        if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit groundHit, 10f))
            endPos = groundHit.point;
        else if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 10f, NavMesh.AllAreas))
            endPos = navHit.position;

        if (ownCollider != null) ownCollider.enabled = true;

        float fallDuration = 0.1f;
        float elapsed = 0f;
        while (elapsed < fallDuration)
        {
            if (airTime > 0f) { fallRoutine = null; yield break; }
            elapsed += Time.deltaTime;
            float t = elapsed / fallDuration;
            transform.position = Vector3.Lerp(startPos, endPos, t * t);
            yield return null;
        }
        transform.position = endPos;

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(endPos);
            agent.isStopped = false;
        }
        currentState = EnemyState.Chase; // vuelve a perseguir al player
    }

    public void TakeDamage(int amount) // público para que también lo usen los disparos
    {
        currentHealth -= amount;
        KeepOnAir();
        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        DropGems();
        Destroy(gameObject);
    }

    private void DropGems()
    {
        for (int i = 0; i < redGemCount; i++)
        {
            SpawnGem(redGemPrefab);
        }

        if (Random.value < greenGemChance) // a veces suelta una gema verde (cura)
        {
            SpawnGem(greenGemPrefab);
        }
    }

    private void SpawnGem(GameObject gemPrefab)
    {
        if (gemPrefab == null) return;

        Vector2 randomCircle = Random.insideUnitCircle * gemSpawnRadius;
        Vector3 spawnPosition = transform.position + new Vector3(randomCircle.x, 0.5f, randomCircle.y);
        Instantiate(gemPrefab, spawnPosition, Quaternion.identity);
    }

    private void OnTriggerEnter(Collider other)
    {
        // verifica colision con la espada del player
        AttackHitbox attackHitbox = other.GetComponentInParent<AttackHitbox>();
        if (attackHitbox == null) return;

        swordStunTimer = swordStunDuration; // aturdido: no ataca por un momento

        if (attackHitbox.esUpperCut) LiftIntoTheAir(); // uppercut: lo lanza
        else if (attackHitbox.esDiveAttack) DownFloor(); // ataque en picada: lo baja
        else KeepOnAir(); // golpe normal: si está en el aire, se queda arriba

        TakeDamage(swordDamage);
    }

    private void OnDrawGizmosSelected() // dibuja el radio de detección en la escena
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseRadius); // si el player sale de aquí, lo pierde
    }
}
