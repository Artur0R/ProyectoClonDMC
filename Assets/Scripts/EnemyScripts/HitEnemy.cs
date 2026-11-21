using UnityEngine;
using UnityEngine.AI;

public class HitEnemy : MonoBehaviour
{
    [SerializeField] private Transform player;
     private NavMeshAgent agent;
    public float hitDistance = 1.8f;
    private float damage = 0;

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

    void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
    }

    void Update()
    {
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
        }
    }

    private void Chase()
    {
        agent.destination = player.position;
        agent.isStopped = false;
    }

    private void Attack()
    {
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

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            damage++;

            if (damage == 5f)
            {
                Destroy(gameObject);
            }
        }
    }
}
