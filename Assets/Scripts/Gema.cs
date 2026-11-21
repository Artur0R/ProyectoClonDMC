using UnityEngine;

public class Gema : MonoBehaviour
{
    public enum TipoGema
    {
        Roja,
        Verde,
        Azul,
    }

    public TipoGema tipoDeGema;
    public int valor = 1;

    void Update()
    {
        transform.Rotate(Vector3.up * 100f * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("Player"))
        {
            PlayerStats stats = other.GetComponent<PlayerStats>();
            
            if (stats != null)
            {

                switch (tipoDeGema)
                {
                    case TipoGema.Roja:
                        stats.AddCoins(valor); 
                        break;
                    case TipoGema.Verde:
                        stats.Heal(valor);
                        break;
                    case TipoGema.Azul:
                        stats.TryUpgradeMaxHealth(); 
                        break;
                }


                Destroy(gameObject);
            }
        }
    }
}
