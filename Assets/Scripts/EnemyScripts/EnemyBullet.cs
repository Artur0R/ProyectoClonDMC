using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public float bulletSpeed = 50f;
    public int damage = 10;
    private Vector3 direction;

    public void SetDirection(Vector3 dir)
    {
        direction = dir.normalized;
    }

    private void Start()
    {
        Destroy(gameObject, 5f);
    }

    private void Update()
    {
        transform.position += direction * bulletSpeed * Time.deltaTime;

        Ray ray = new Ray(transform.position, direction);
        if (Physics.Raycast(ray, out RaycastHit hit, 0.5f))
        {
            if (hit.transform.CompareTag("Player"))
            {
                PlayerStats stats = hit.transform.GetComponent<PlayerStats>();
                if (stats != null)
                {
                    stats.TakeDamage(damage);
                }

                Destroy(gameObject);
            }
            else if (hit.transform.CompareTag("Wall"))
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerStats stats = other.GetComponent<PlayerStats>();
            if (stats != null)
            {
                stats.TakeDamage(damage);
            }
        }

        Destroy(gameObject);
    }
}
