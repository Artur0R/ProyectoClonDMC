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
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.Rotate(Vector3.up * 100f * Time.deltaTime);
    }

    private void OnTriggetEnter(Collider other)
    {
        //FALTA PLAYERSTATS
        Debug.Log("Gema obtenida");
        Destroy(gameObject);

    }
    
}
