using UnityEngine;

public class Bomb : MonoBehaviour
{
    [SerializeField] Rigidbody rb;
    public float force = 32f;
    public float detectionRadius = 3f;
    [SerializeField] private Transform player;

    void Start()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        Instanciacion();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            //other.gameObject.GetComponent<PlayerMovement>().OnDamage(); // daña al player
            // comento mientras aún no están las stats de daño
            Destroy(gameObject);
        }
        else if (other.gameObject.CompareTag("Ground"))
        {
            Destroy(gameObject);
        }
    }

    private void Instanciacion()
    {
        Transform player = GameObject.FindGameObjectWithTag("Player").transform; // busca al player por su tag

        Vector3 direccionPlayer = player.position - transform.position; // dirección de la bomba al player

        direccionPlayer.y = 0f; // ignora la altura (el arco lo da la fuerza hacia arriba)

        direccionPlayer.Normalize(); // largo 1, para que solo importe force

        rb.AddForce(direccionPlayer * force, ForceMode.Impulse);
        rb.AddForce(Vector3.up * force, ForceMode.Impulse);
    }
}
