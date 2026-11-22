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
    public enum EnemyState { Chase, Still, AirBorne }
    public EnemyState currentState = EnemyState.Chase;
    private float initialInstantiationTime = 0f;
    private float repetitionInstantiationTime = 2f;
    private float damage = 0;

    [Header("Uppercut")]
    private float airTime = 0f;
    private Coroutine liftRoutine;
    private Coroutine fallRoutine;

    void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
    }

    void Update()
    {
        if (currentState == EnemyState.AirBorne) // en el aire no persigue ni lanza bombas
        {
            airTime -= Time.deltaTime;
            if (airTime <= 0f && airTime > -1f)
            {
                DownFloor();
            }
            return;
        }

        Chase();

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
        Instantiate(bombPrefab, shootPosition.position, transform.rotation); // Lanzar Bomba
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

    private void OnTriggerEnter(Collider other)
    {
        // verifica colisión con la espada del player
        AttackHitbox attackHitbox = other.GetComponentInParent<AttackHitbox>();
        if (attackHitbox != null)
        {
            if (attackHitbox.esUpperCut) LiftIntoTheAir(); // uppercut: lo lanza
            else if (attackHitbox.esDiveAttack) DownFloor(); // ataque en picada: lo baja
            else KeepOnAir(); // golpe normal: lo mantiene arriba
            return;
        }

        if (other.gameObject.CompareTag("Player"))
        {
            damage++;

            if (damage == 2)
            {
                Destroy(gameObject);
            }
        }
    }
}
