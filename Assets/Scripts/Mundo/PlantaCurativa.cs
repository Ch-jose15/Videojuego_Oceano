// Planta que cura al jugador al usarla con E; después queda como un brote y, pasado un tiempo, vuelve a crecer. En red el host decide quién la usa y su estado.
using Unity.Netcode;
using UnityEngine;

public class PlantaCurativa : NetworkBehaviour
{
    private enum Estado : byte { Crecida, Gastada, Creciendo }

    [Header("Curación")]
    public float cantidadCuracion = 25f;

    [Header("Rebrote")]
    public float tiempoRebrote = 60f;
    [Range(0.05f, 1f)] public float escalaBrote = 0.25f;
    public float duracionCrecimiento = 2f;

    private readonly NetworkVariable<Estado> estadoRed = new NetworkVariable<Estado>(Estado.Crecida);

    private Vector3 escalaOriginal;
    private Estado estado = Estado.Crecida;
    private float tiempoParaRebrotar = 0f;
    private float tiempoCreciendo = 0f;

    // Guarda el tamaño original de la planta
    void Awake()
    {
        escalaOriginal = transform.localScale;
    }

    // Al aparecer en red escucha el estado que decide el host y se pone como esté
    public override void OnNetworkSpawn()
    {
        estadoRed.OnValueChanged += AlCambiarEstado;
        AplicarEstado(estadoRed.Value);
    }

    // Al salir de la red deja de escuchar
    public override void OnNetworkDespawn()
    {
        estadoRed.OnValueChanged -= AlCambiarEstado;
    }

    // Cura al jugador si la planta está disponible y le falta vida; en red se lo pide al host. Devuelve true si se ha usado o pedido
    public bool Usar(VidaJugador vidaJugador)
    {
        if (!EstaDisponible() || vidaJugador == null) return false;
        if (vidaJugador.ObtenerVida() >= vidaJugador.vidaMaxima) return false;

        if (IsSpawned)
        {
            PedirUsarRpc();
            return true;
        }

        vidaJugador.Curar(cantidadCuracion);
        AplicarEstado(Estado.Gastada);
        return true;
    }

    // Indica si la planta se puede usar ahora mismo
    public bool EstaDisponible()
    {
        return estado == Estado.Crecida;
    }

    // El host la gasta solo con la primera petición y cura a quien la hizo
    [Rpc(SendTo.Server)]
    private void PedirUsarRpc(RpcParams parametros = default)
    {
        if (estadoRed.Value != Estado.Crecida) return;

        estadoRed.Value = Estado.Gastada;
        CurarRpc(RpcTarget.Single(parametros.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    // El jugador que la usó se cura en su ordenador, si sigue vivo
    [Rpc(SendTo.SpecifiedInParams)]
    private void CurarRpc(RpcParams parametros)
    {
        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        VidaJugador vida = jugador != null ? jugador.GetComponent<VidaJugador>() : null;
        if (vida != null && vida.ObtenerVida() > 0f) vida.Curar(cantidadCuracion);
    }

    // Todos los ordenadores aplican el estado que ha decidido el host
    private void AlCambiarEstado(Estado anterior, Estado actual)
    {
        AplicarEstado(actual);
    }

    // Pone el tamaño y los tiempos que tocan en cada estado
    private void AplicarEstado(Estado nuevo)
    {
        estado = nuevo;
        tiempoCreciendo = 0f;
        if (nuevo == Estado.Gastada) tiempoParaRebrotar = tiempoRebrote;
        transform.localScale = nuevo == Estado.Crecida ? escalaOriginal : escalaOriginal * escalaBrote;
    }

    // Pasa a otro estado: en red lo publica el host, y sin red se aplica directamente
    private void PasarA(Estado nuevo)
    {
        if (!IsSpawned) AplicarEstado(nuevo);
        else if (IsServer) estadoRed.Value = nuevo;
    }

    // Espera el tiempo de rebrote y después hace crecer la planta suavemente hasta su tamaño original
    void Update()
    {
        if (estado == Estado.Crecida) return;

        if (estado == Estado.Gastada)
        {
            tiempoParaRebrotar -= Time.deltaTime;
            if (tiempoParaRebrotar <= 0f) PasarA(Estado.Creciendo);
            return;
        }

        tiempoCreciendo += Time.deltaTime;
        float t = Mathf.Clamp01(tiempoCreciendo / duracionCrecimiento);
        transform.localScale = Vector3.Lerp(escalaOriginal * escalaBrote, escalaOriginal, Mathf.SmoothStep(0f, 1f, t));

        if (t >= 1f) PasarA(Estado.Crecida);
    }
}
