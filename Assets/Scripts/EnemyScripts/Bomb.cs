using UnityEngine;

public class Bomb : MonoBehaviour
{
    [SerializeField] Rigidbody rb;
    public float flightTime = 1.2f; // segundos que tarda en llegar al player (más alto = arco más lento y alto)
    public int damage = 1; // daño que le hace al player
    public float detectionRadius = 3f;
    [SerializeField] private Transform player;

    void Start()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        LaunchTowardsPlayer();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            other.GetComponentInParent<PlayerStats>()?.TakeDamage(damage); // daña al player
            Destroy(gameObject);
        }
        else if (other.gameObject.CompareTag("Ground"))
        {
            Destroy(gameObject);
        }
    }

    private void LaunchTowardsPlayer()
    {
        Transform target = GameObject.FindGameObjectWithTag("Player").transform; // busca al player por su tag

        // calcula la velocidad exacta para que la bomba caiga donde está el player en flightTime segundos
        Vector3 toPlayer = target.position - transform.position;
        Vector3 horizontal = new Vector3(toPlayer.x, 0f, toPlayer.z);

        Vector3 velocity = horizontal / flightTime; // avanza parejo hacia el player
        velocity.y = toPlayer.y / flightTime + 0.5f * -Physics.gravity.y * flightTime; // sube lo justo para hacer el arco

        rb.AddForce(velocity, ForceMode.VelocityChange); // no depende de la masa
    }
}
