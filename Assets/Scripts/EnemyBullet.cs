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
    void Start()
    {
        Destroy(gameObject, 5f);
    }

    // Update is called once per frame
    void Update()
    {
        transform.position += direction * bulletSpeed * Time.deltaTime;
        
        Ray ray = new Ray(transform.position, direction);
        if (Physics.Raycast(ray, out RaycastHit hit, 0.5f))
        {
            if (hit.transform.CompareTag("Player"))
            {
                PlayerMovement player = hit.transform.GetComponent<PlayerMovement>();

                if (player != null)
                {
                    Debug.Log("player alcanzado");
                    
                }
                
                else if (hit.transform.CompareTag("Wall"));
            }
        }
    }
}
