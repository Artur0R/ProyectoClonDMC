using UnityEngine;
using UnityEngine.AI;

public class HitEnemy : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private NavMeshAgent agent;
    public float hitDistance = 4f;
    public enum EnemyState { Chase, Attack }
    public EnemyState currentState = EnemyState.Chase;
    public float damageInterval = 1f; // cada cuántos segundos hace daño
    public float damageTimer; // tiempo que falta para el siguiente golpe
    public float bounceDistance = 3f;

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
            //player.GetComponent<PlayerMovement>().OnDamage(); // le pega al player
            // comento mientras aún no están las stats de daño

            Vector3 bounceDirection = transform.position - player.position; // dirección para alejarse del player
            bounceDirection.y = 0f; // solo por el suelo

            agent.Move(bounceDirection.normalized * bounceDistance); // se aleja de golpe

            damageTimer = damageInterval; // se reinicia el temporizador

            currentState = EnemyState.Chase; // lo vuelve a perseguir
        }
        else if (Vector3.Distance(transform.position, player.position) >= hitDistance) // si el player se aleja
        {
            currentState = EnemyState.Chase; // lo vuelve a perseguir
        }
    }
}
