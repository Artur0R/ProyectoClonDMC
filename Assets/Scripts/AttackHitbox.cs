using System.Collections.Generic;
using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    [SerializeField] private string enemyTag = "Enemy";

    private int damage = 1;
    public bool esUpperCut = false;
    public bool esDiveAttack = false;
    private readonly HashSet<Collider> hitThisSwing = new();

    public void SetDamage(int value)
    {
        damage = Mathf.Max(1, value);
        hitThisSwing.Clear();
    }

    private void OnEnable()
    {
        hitThisSwing.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(enemyTag)) return;
        if (hitThisSwing.Contains(other)) return;

        hitThisSwing.Add(other);

        EnemigoA enemigo = other.GetComponent<EnemigoA>();
        if (enemigo != null)
            
        {
         enemigo.TakeDamage(damage);

         if (esUpperCut)
         {
             enemigo.ElevarEnAire();
         }
         else if (esDiveAttack)
         {
             enemigo.BajarAlSuelo();
             enemigo.RecibirGolpeEspada();
         }
         else
         {
             enemigo.RecibirGolpeEspada();
         }
        }
            
    }
}