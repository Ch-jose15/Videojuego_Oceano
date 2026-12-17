using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class BarrilExplosivo : NetworkBehaviour
{
    [Header("Explosión")]
    public float daño = 40f;
    public float radio = 5f;
    public float fuerzaOnda = 8f;
    [Range(0f, 1f)] public float dañoMinimoEnBorde = 0.2f;

    [Header("Reacción en cadena")]
    public float retrasoCadena = 0.2f;

    [Header("Botín: objetos vendibles")]
    public GameObject[] objetosBotin;
    [Range(0f, 1f)] public float probabilidadObjetos = 0.6f;
    public int minObjetos = 1;
    public int maxObjetos = 1;

    [Header("Botín: monedas")]
    public GameObject prefabMoneda;
    [Range(0f, 1f)] public float probabilidadMoneda = 0f;
    public int cantidadMonedas = 1;

    [Header("Botín: lanzamiento")]
    public float fuerzaBotin = 2f;

    [Header("Efecto y sonido")]
    public GameObject prefabEfecto;
    public float duracionEfecto = 3f;
    public AudioClip sonidoExplosion;

    private bool explotado = false;

    /*---------------------------------------------------------------------------------------*/

    public void Disparo()
    {
        if (explotado) return;

        if (!IsSpawned) Explotar();
        else if (IsServer) Explotar();
        else PedirExplotarRpc();
    }

    /*---------------------------------------------------------------------------------------*/

    [Rpc(SendTo.Server)]
    private void PedirExplotarRpc()
    {
        Explotar();
    }

    /*---------------------------------------------------------------------------------------*/

    public void ExplotarConRetraso(float retraso)
    {
        if (explotado) return;
        StartCoroutine(EsperarYExplotar(retraso));
    }

    /*---------------------------------------------------------------------------------------*/

    private IEnumerator EsperarYExplotar(float retraso)
    {
        yield return new WaitForSeconds(retraso);
        Explotar();
    }

    /*---------------------------------------------------------------------------------------*/

    private void Explotar()
    {
        if (explotado) return;
        explotado = true;

        Vector3 centro = transform.position;

        DañarEnemigos(centro);
        EncenderCadena(centro);
        SoltarBotin(centro);

        if (IsSpawned)
        {
            ExplosionRpc(centro);
            NetworkObject.Despawn(!NetworkObject.InScenePlaced);
        }
        else
        {
            MostrarExplosion(centro);
            Destroy(gameObject);
        }
    }

    /*---------------------------------------------------------------------------------------*/

    private void DañarEnemigos(Vector3 centro)
    {
        foreach (EnemigoSimple enemigo in FindObjectsByType<EnemigoSimple>(FindObjectsSortMode.None))
        {
            float factor = Factor(centro, enemigo.transform.position);
            if (factor <= 0f) continue;

            enemigo.RecibirDaño(daño * factor);

            Rigidbody rb = enemigo.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
                rb.AddForce(Direccion(centro, enemigo.transform.position) * fuerzaOnda * factor, ForceMode.VelocityChange);
        }
    }

    /*---------------------------------------------------------------------------------------*/

    private void EncenderCadena(Vector3 centro)
    {
        foreach (BarrilExplosivo otro in FindObjectsByType<BarrilExplosivo>(FindObjectsSortMode.None))
        {
            if (otro == this || otro.explotado) continue;
            if (Vector3.Distance(centro, otro.transform.position) <= radio) otro.ExplotarConRetraso(retrasoCadena);
        }
    }

    /*---------------------------------------------------------------------------------------*/

    private void SoltarBotin(Vector3 centro)
    {
        if (objetosBotin != null && objetosBotin.Length > 0 && Random.value <= probabilidadObjetos)
        {
            int cantidad = Random.Range(minObjetos, maxObjetos + 1);
            for (int i = 0; i < cantidad; i++)
                CrearBotin(objetosBotin[Random.Range(0, objetosBotin.Length)], centro);
        }

        if (prefabMoneda != null && Random.value <= probabilidadMoneda)
        {
            for (int i = 0; i < cantidadMonedas; i++)
                CrearBotin(prefabMoneda, centro);
        }
    }

    /*---------------------------------------------------------------------------------------*/

    private void CrearBotin(GameObject prefab, Vector3 centro)
    {
        if (prefab == null) return;

        Vector3 salida = Random.insideUnitSphere;
        salida.y = Mathf.Abs(salida.y) + 0.3f;
        salida.Normalize();

        GameObject nuevo = Instantiate(prefab, centro + salida * 0.6f, Random.rotation);

        NetworkObject objetoRed = nuevo.GetComponent<NetworkObject>();
        if (IsSpawned && objetoRed != null) objetoRed.Spawn(true);

        Rigidbody rb = nuevo.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) rb.AddForce(salida * fuerzaBotin, ForceMode.VelocityChange);
    }

    /*---------------------------------------------------------------------------------------*/

    [Rpc(SendTo.Everyone)]
    private void ExplosionRpc(Vector3 centro)
    {
        MostrarExplosion(centro);
    }

    /*---------------------------------------------------------------------------------------*/

    private void MostrarExplosion(Vector3 centro)
    {
        if (prefabEfecto != null)
        {
            GameObject efecto = Instantiate(prefabEfecto, centro, Quaternion.identity);
            Destroy(efecto, duracionEfecto);
        }

        if (sonidoExplosion != null) AudioSource.PlayClipAtPoint(sonidoExplosion, centro);

        GolpearJugadorLocal(centro);
        Ocultar();
    }

    /*---------------------------------------------------------------------------------------*/

    private void GolpearJugadorLocal(Vector3 centro)
    {
        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        if (jugador == null || EstadoJugadorRed.JugadorCaido(jugador)) return;

        float factor = Factor(centro, jugador.transform.position);
        if (factor <= 0f) return;

        VidaJugador vida = jugador.GetComponent<VidaJugador>();
        if (vida != null) vida.RecibirDaño(daño * factor);

        Rigidbody rb = jugador.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
            rb.AddForce(Direccion(centro, jugador.transform.position) * fuerzaOnda * factor, ForceMode.VelocityChange);
    }

    /*---------------------------------------------------------------------------------------*/

    private float Factor(Vector3 centro, Vector3 posicion)
    {
        float distancia = Vector3.Distance(centro, posicion);
        if (distancia > radio) return 0f;

        return Mathf.Lerp(1f, dañoMinimoEnBorde, distancia / radio);
    }

    /*---------------------------------------------------------------------------------------*/

    private Vector3 Direccion(Vector3 centro, Vector3 posicion)
    {
        Vector3 direccion = posicion - centro;
        if (direccion.sqrMagnitude < 0.01f) direccion = Vector3.up;
        return direccion.normalized;
    }

    /*---------------------------------------------------------------------------------------*/

    public override void OnNetworkDespawn()
    {
        Ocultar();
    }

    /*---------------------------------------------------------------------------------------*/

    private void Ocultar()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    /*---------------------------------------------------------------------------------------*/

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, radio);
    }
}
