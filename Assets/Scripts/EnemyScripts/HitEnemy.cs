using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class HitEnemy : MonoBehaviour
{
    [SerializeField] private Transform player;
     private NavMeshAgent agent;
    public float hitDistance = 1.8f;

    public enum EnemyState
    {
        Chase, 
        Attack, 
        AirBorne
        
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

    [Header("Uppercut")]
    private float tiempoEnAire = 0f;
    private Coroutine rutinaElevacion;
    private Coroutine rutinaCaida;

    [Header("Health")]
    public int maxHealth = 5;
    public int currentHealth;
    public int swordDamage = 1; // daño que recibe por cada espadazo

    [Header("Sword stun")]
    public float swordStunDuration = 0.5f; // tiempo sin poder atacar después de un espadazo
    private float swordStunTimer = 0f;

    [Header("Gem drop")]
    public GameObject redGemPrefab;
    public int redGemCount = 5;
    [Range(0f, 1f)] public float greenGemChance = 0.3f; // probabilidad de soltar una gema verde
    public float gemSpawnRadius = 1f;

    void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        currentHealth = maxHealth;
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

        if (currentState == EnemyState.Chase && Vector3.Distance(transform.position, player.position) <= hitDistance)
        {
            currentState = EnemyState.Attack;
            damageTimer = 0f; // en 0 para que el primer golpe sea de inmediato
        }

        switch (currentState)
        {
            case EnemyState.Chase:
                Chase();
                break;

            case EnemyState.Attack:
                Attack();
                break;
            case EnemyState.AirBorne:
                if (tiempoEnAire > 0f)
                {
                    tiempoEnAire -= Time.deltaTime;
                    if (tiempoEnAire <= 0f)
                    {
                        DownFloor();
                    }
                }
                break;
        }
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
        tiempoEnAire = 1f;

        if (rutinaElevacion != null) StopCoroutine(rutinaElevacion);
        rutinaElevacion = StartCoroutine(SoftAscent());
    }

    public void KeepOnAir() // si le pegas mientras está en el aire, se queda arriba un poco más
    {
        if (currentState == EnemyState.AirBorne) tiempoEnAire = 1f;
    }

    public void DownFloor()
    {
        if (rutinaElevacion != null) StopCoroutine(rutinaElevacion);
        if (rutinaCaida != null) StopCoroutine(rutinaCaida);

        tiempoEnAire = -1f;
        rutinaCaida = StartCoroutine(SoftFall());
    }

    private IEnumerator SoftAscent()
    {
        Vector3 posInicial = transform.position;
        Vector3 posFinal = transform.position + (Vector3.up * 3f);
        float duracionSubida = 0.3f;
        float tiempo = 0f;

        while (tiempo < duracionSubida)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Sin((tiempo / duracionSubida) * Mathf.PI * 0.5f);
            transform.position = Vector3.Lerp(posInicial, posFinal, t);
            yield return null;
        }
        transform.position = posFinal;
    }

    private IEnumerator SoftFall()
    {
        Vector3 posInicial = transform.position;
        Vector3 posFinal = posInicial - (Vector3.up * 3f);

        Collider miCollider = GetComponent<Collider>();
        if (miCollider != null) miCollider.enabled = false;

        if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hitFisico, 10f))
            posFinal = hitFisico.point;
        else if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 10f, NavMesh.AllAreas))
            posFinal = navHit.position;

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

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(posFinal);
            agent.isStopped = false;
        }
        currentState = EnemyState.Chase; // vuelve a perseguir al player
    }

    public void TakeDamage(int amount) // público para que también lo usen los disparos
    {
        currentHealth -= amount;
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
}
