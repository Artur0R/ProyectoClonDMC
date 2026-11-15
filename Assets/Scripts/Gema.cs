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
        // 1. Verifica si lo que tocó la gema es el jugador
        if (other.CompareTag("Player"))
        {
            PlayerStats stats = other.GetComponent<PlayerStats>();
            
            if (stats != null)
            {
                // 2. Suma el puntaje o efecto dependiendo del color
                switch (tipoDeGema)
                {
                    case TipoGema.Roja:
                        stats.Heal(valor); // Cura vida
                        break;
                    case TipoGema.Verde:
                        stats.AddCoins(valor); // Suma puntaje/monedas/orbes
                        break;
                    case TipoGema.Azul:
                        stats.TryUpgradeMaxHealth(); // Aumenta vida máxima
                        break;
                }

                // 3. Se destruye inmediatamente para desaparecer de la escena
                Destroy(gameObject);
            }
        }
    }
}
