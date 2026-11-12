using UnityEngine;

public class EnemigoBangBang : MonoBehaviour
{
    [SerializeField] private GameObject enemyBullet;
    public Transform spawnBulletPoint;
    private Transform playerPosition;
    
    public float bulletSpeed = 150f;
    public float fireRate = 1.2f;
    public float maxShootRange = 20f;
    private float nextFireTime = 0f;
    
    public int damage = 1;
    
    void Start()
    {
        playerPosition = GameObject.FindGameObjectWithTag("Player").transform;
    }

    // Update is called once per frame
    void Update()
    {
        
    }


    void TryShootPlayer()
    {
        Vector3 origin = spawnBulletPoint != null ? spawnBulletPoint.position : transform.position + Vector3.up * 1.3f;
        Vector3 direction = (playerPosition.position - origin).normalized;
        
        float distance = Vector3.Distance(transform.position, playerPosition.position);

        if (distance <= maxShootRange)
        {
            if (Physics.Raycast(transform.position, direction, out RaycastHit hit, maxShootRange))
            {
                if (hit.transform.CompareTag("Player"))
                {
                    if (Time.time >= nextFireTime)
                    {
                        Shootplayer(direction);
                    }
                }
            }
        }
        
    }

    void Shootplayer(Vector3 direction)
    {
        GameObject newBullet = Instantiate(enemyBullet, spawnBulletPoint.position, spawnBulletPoint.rotation);

        EnemyBullet bulletScript = newBullet.GetComponent<EnemyBullet>();
        bulletScript.SetDirection(direction);
        bulletScript.bulletSpeed = bulletSpeed;
        bulletScript.damage = damage;

    }
}
