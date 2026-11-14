using UnityEngine;
using UnityEngine.AI;

public class BombEnemy : MonoBehaviour
{
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private Transform shootPosition;
    [SerializeField] private Transform player;
    [SerializeField] private NavMeshAgent agent;
    public float viewDistance = 12f;
    public enum EnemyState { Chase, Still }
    public EnemyState currentState = EnemyState.Chase;
    private float initialInstantiationTime = 0f;
    private float repetitionInstantiationTime = 2f;
    private float damage = 0;

    void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
    }

    void Update()
    {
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

    private void OnTriggerEnter(Collider other)
    {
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
