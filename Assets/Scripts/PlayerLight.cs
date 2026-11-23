using UnityEngine;
using UnityEngine.InputSystem;

// Mecánica propia: el player gasta gemas rojas para encender una luz temporal en los niveles oscuros
public class PlayerLight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light playerLight;       // la Point Light hija del Player
    [SerializeField] private PlayerStats playerStats;

    [Header("Settings")]
    public int lightCost = 200;         // monedas que cuesta encender la luz (una gema roja vale 100)
    public float lightDuration = 10f;   // segundos que dura encendida
    public float fadeDuration = 2f;     // los últimos segundos se va apagando de a poco
    public float maxIntensity = 5f;
    [Range(0f, 1f)]
    public float relightThreshold = 0.8f; // porcentaje de la duración tras el cual se puede volver a encender

    private float lightTimer = 0f;
    public bool IsLightOn => lightTimer > 0f;
    public bool CanRelight => !IsLightOn || lightTimer <= lightDuration * (1f - relightThreshold);

    void Start()
    {
        if (playerStats == null) playerStats = GetComponent<PlayerStats>();
        if (playerStats == null) playerStats = GetComponentInParent<PlayerStats>();

        if (playerLight != null)
        {
            playerLight.intensity = 0f;
            playerLight.enabled = false; // parte apagada
        }
    }

    public void OnLight(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        if (playerLight == null) return;
        if (!CanRelight) return;
        if (playerStats == null || !playerStats.TrySpendCoins(lightCost)) return;

        lightTimer = lightDuration;
        playerLight.enabled = true;
        playerLight.intensity = maxIntensity;
    }

    void Update()
    {
        if (!IsLightOn) return;

        lightTimer -= Time.deltaTime;

        if (lightTimer <= fadeDuration) // se apaga suavemente al final
        {
            playerLight.intensity = maxIntensity * Mathf.Clamp01(lightTimer / fadeDuration);
        }

        if (lightTimer <= 0f)
        {
            playerLight.enabled = false;
        }
    }
}
