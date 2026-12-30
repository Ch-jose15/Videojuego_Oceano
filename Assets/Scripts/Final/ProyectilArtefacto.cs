// Proyectil del artefacto: grande y brillante. Es lo único que hiere a la orca jefa; también daña a los demás enemigos y explota barriles. Sin daño es solo la copia que ve el compañero.
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ProyectilArtefacto : MonoBehaviour
{
    [Header("Efectos")]
    public GameObject prefabImpacto;
    public float duracionImpacto = 3f;
    [Tooltip("Estela que se queda un momento en el agua al desaparecer el proyectil")]
    public TrailRenderer estela;

    private float daño;
    private bool impactado;

    // Sale disparado en línea recta y desaparece solo pasado un tiempo
    public void Lanzar(Vector3 velocidad, float dañoAlImpactar, float tiempoVida)
    {
        daño = dañoAlImpactar;
        if (estela != null) estela.widthMultiplier = transform.localScale.x * 0.8f;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 0f;
        rb.linearVelocity = velocidad;

        Destroy(gameObject, tiempoVida);
    }

    // Al chocar aplica el daño una sola vez y deja el efecto de impacto
    private void OnCollisionEnter(Collision choque)
    {
        if (impactado) return;
        impactado = true;

        if (daño > 0f) AplicarDaño(choque);

        if (prefabImpacto != null) Destroy(Instantiate(prefabImpacto, transform.position, Quaternion.identity), duracionImpacto);

        if (estela != null)
        {
            estela.transform.SetParent(null);
            Destroy(estela.gameObject, estela.time);
        }
        Destroy(gameObject);
    }

    // Reparte el daño según contra qué ha chocado
    private void AplicarDaño(Collision choque)
    {
        OrcaJefaRed jefa = choque.collider.GetComponentInParent<OrcaJefaRed>();
        if (jefa != null) jefa.RecibirArtefacto(daño, transform.position);

        EnemigoSimple enemigo = choque.collider.GetComponentInParent<EnemigoSimple>();
        if (enemigo != null) enemigo.RecibirDaño(daño);

        BarrilExplosivo barril = choque.collider.GetComponentInParent<BarrilExplosivo>();
        if (barril != null) barril.Disparo();
    }
}
