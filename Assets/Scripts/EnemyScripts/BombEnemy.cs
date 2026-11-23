using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class BombEnemy : MonoBehaviour
{
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private Transform shootPosition;
    [SerializeField] private Transform player;
    [SerializeField] private NavMeshAgent agent;
    public float viewDistance = 12f;
    public float detectionRadius = 15f; // distancia a la que detecta al player
    public float loseRadius = 20f; // si el player se aleja más que esto, lo pierde y se queda quieto
    public enum EnemyState { Chase, Still, AirBorne, Idle }
    public EnemyState currentState = EnemyState.Chase;
    private float initialInstantiationTime = 0f;
    private float repetitionInstantiationTime = 2f;

    [Header("Uppercut")]
    private float airTime = 0f;
    private Coroutine liftRoutine;
    private Coroutine fallRoutine;

    [Header("Health")]
    public int maxHealth = 2;
    public int currentHealth;
    public int swordDamage = 1; // daño que recibe por cada espadazo

    [Header("Sword stun")]
    public float swordStunDuration = 0.5f; // tiempo sin poder lanzar bombas después de un espadazo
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

        if (currentState == EnemyState.AirBorne) // en el aire no persigue ni lanza bombas
        {
            airTime -= Time.deltaTime;
            if (airTime <= 0f && airTime > -1f)
            {
                DownFloor();
            }
            return;
        }

        if (currentState == EnemyState.Idle && Vector3.Distance(transform.position, player.position) <= detectionRadius)
        {
            currentState = EnemyState.Chase; // detectó al player: lo persigue
        }
        else if ((currentState == EnemyState.Chase || currentState == EnemyState.Still) && Vector3.Distance(transform.position, player.position) > loseRadius)
        {
            currentState = EnemyState.Idle; // perdió al player: se queda quieto
            CancelInvoke("LaunchBomb"); // y deja de lanzar bombas
        }

        if (currentState == EnemyState.Chase && Vector3.Distance(transform.position, player.position) <= viewDistance)
        {
            currentState = EnemyState.Still;
            InvokeRepeating("LaunchBomb", initialInstantiationTime, repetitionInstantiationTime);
        }

        if (currentState == EnemyState.Still && Vector3.Distance(transform.position, player.position) >= viewDistance)
        {
            currentState = EnemyState.Chase;
            CancelInvoke("LaunchBomb");
        }

        switch (currentState)
        {
            case EnemyState.Idle:
                Idle();
                break;

            case EnemyState.Chase:
                Chase();
                break;

            case EnemyState.Still:
                Still();
                break;
        }
    }

    private void LaunchBomb()
    {
        if (swordStunTimer > 0f) return; // no puede atacar mientras recibe espadazos

        Instantiate(bombPrefab, shootPosition.position, transform.rotation); // Lanzar Bomba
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

    private void Still()
    {
        agent.isStopped = true; // para de moverse
    }

    public void LiftIntoTheAir()
    {
        CancelInvoke("LaunchBomb"); // deja de lanzar bombas mientras vuela

        if (agent != null && agent.enabled) agent.enabled = false;

        currentState = EnemyState.AirBorne;
        airTime = 1f;

        if (fallRoutine != null) StopCoroutine(fallRoutine);
        if (liftRoutine != null) StopCoroutine(liftRoutine);
        liftRoutine = StartCoroutine(SoftAscent());
    }

    public void KeepOnAir() // si le pegas mientras está en el aire, se queda arriba un poco más
    {
        if (currentState == EnemyState.AirBorne) airTime = 1f;
    }

    public void DownFloor()
    {
        if (currentState != EnemyState.AirBorne) return; // si ya está en el suelo no hace nada

        if (liftRoutine != null) StopCoroutine(liftRoutine);
        if (fallRoutine != null) StopCoroutine(fallRoutine);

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
        currentState = EnemyState.Chase; // vuelve a perseguir (y a lanzar bombas si estás cerca)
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
        // verifica colisión con la espada del player
        AttackHitbox attackHitbox = other.GetComponentInParent<AttackHitbox>();
        if (attackHitbox == null) return;

        swordStunTimer = swordStunDuration; // aturdido: no lanza bombas por un momento

        if (attackHitbox.esUpperCut) LiftIntoTheAir(); // uppercut: lo lanza
        else if (attackHitbox.esDiveAttack) DownFloor(); // ataque en picada: lo baja
        else KeepOnAir(); // golpe normal: lo mantiene arriba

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
