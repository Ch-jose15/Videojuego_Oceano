using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Proyectil : MonoBehaviour
{
    private float daño;

    /*---------------------------------------------------------------------------------------*/

    public void Lanzar(Vector3 velocidad, float dañoAlImpactar, float tiempoVida)
    {
        daño = dañoAlImpactar;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 0f;
        rb.linearVelocity = velocidad;

        Destroy(gameObject, tiempoVida);
    }

    /*---------------------------------------------------------------------------------------*/

    private void OnCollisionEnter(Collision choque)
    {
        EnemigoSimple enemigo = choque.collider.GetComponentInParent<EnemigoSimple>();
        if (enemigo != null) enemigo.RecibirDaño(daño);

        BarrilExplosivo barril = choque.collider.GetComponentInParent<BarrilExplosivo>();
        if (barril != null && daño > 0f) barril.Disparo();

        OrcaJefaRed jefa = choque.collider.GetComponentInParent<OrcaJefaRed>();
        if (jefa != null) jefa.MostrarInmune(transform.position, daño > 0f);

        Destroy(gameObject);
    }
}
