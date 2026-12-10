// Moneda: al tocarla, el jugador la recoge, desaparece y le da su valor. En red, el host decide quién se la queda para que nunca se cobre dos veces.
using Unity.Netcode;
using UnityEngine;

public class Moneda : NetworkBehaviour
{
    [Header("Valor")]
    public int valor = 75;

    [Header("Animación")]
    public Transform visual;
    public float velocidadGiro = 90f;
    public float alturaFlotacion = 0.15f;
    public float velocidadFlotacion = 2f;

    [Header("Sonido")]
    public AudioClip sonidoRecoger;

    private bool recogidaLocal = false;
    private bool cobrada = false;
    private Vector3 posicionVisual;
    private float desfase;

    /*========================================================================================*/

    private void Awake()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) posicionVisual = visual.localPosition;
        desfase = Random.Range(0f, 10f);
    }

    /*========================================================================================*/

    private void Update()
    {
        if (visual == null) return;

        visual.Rotate(Vector3.up, velocidadGiro * Time.deltaTime, Space.World);
        float altura = Mathf.Sin((Time.time + desfase) * velocidadFlotacion) * alturaFlotacion;
        visual.localPosition = posicionVisual + Vector3.up * altura;
    }

    /*========================================================================================*/

    private void OnTriggerEnter(Collider other)
    {
        if (recogidaLocal) return;

        InteracciónAgarrar jugador = other.GetComponentInParent<InteracciónAgarrar>();
        if (jugador == null || !JugadorLocal.EsLocal(jugador)) return;
        if (EstadoJugadorRed.JugadorCaido(jugador)) return;

        recogidaLocal = true;
        Ocultar();

        if (IsSpawned)
        {
            PedirRecogerRpc();
        }
        else
        {
            Cobrar();
            Destroy(gameObject);
        }
    }

    /*========================================================================================*/

    [Rpc(SendTo.Server)]
    private void PedirRecogerRpc(RpcParams parametros = default)
    {
        if (cobrada) return;
        cobrada = true;

        CobrarRpc(RpcTarget.Single(parametros.Receive.SenderClientId, RpcTargetUse.Temp));
        NetworkObject.Despawn(!NetworkObject.InScenePlaced);
    }

    /*========================================================================================*/

    [Rpc(SendTo.SpecifiedInParams)]
    private void CobrarRpc(RpcParams parametros)
    {
        Cobrar();
    }

    /*========================================================================================*/

    public override void OnNetworkDespawn()
    {
        Ocultar();
    }

    /*========================================================================================*/

    private void Cobrar()
    {
        Dinero.Sumar(valor);
        if (sonidoRecoger != null) AudioSource.PlayClipAtPoint(sonidoRecoger, transform.position);

        CuboVenta tienda = FindFirstObjectByType<CuboVenta>();
        if (tienda == null || tienda.plantillaTextoVenta == null) return;

        TextoFlotante copia = Instantiate(tienda.plantillaTextoVenta, tienda.plantillaTextoVenta.transform.parent);
        copia.gameObject.SetActive(true);
        copia.Mostrar("+" + valor + "$");
    }

    /*========================================================================================*/

    private void Ocultar()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }
}
