// Medusa que guía a los jugadores por una ruta de puntos hasta la cueva: espera, guía (y se para si se quedan atrás) y se queda en la llegada. En red solo piensa y se mueve en el host.
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class MedusaGuia : NetworkBehaviour
{
    private enum Estado { Esperando, Guiando, Llegada }

    [Header("Referencias")]
    public RutaGuia ruta;
    public Transform visual;

    [Header("Cuándo guía")]
    public int capituloNecesario = 2;
    public float distanciaActivar = 12f;
    public float esperaRepetirAviso = 60f;

    [Header("Movimiento (en metros por segundo)")]
    public float velocidad = 6f;
    public float suavizado = 1.5f;
    public float velocidadGiro = 3f;
    public float distanciaPunto = 3f;

    [Header("Esperar al jugador")]
    public float distanciaParar = 22f;
    public float distanciaSeguir = 13f;

    [Header("Balanceo (visual)")]
    public float alturaBalanceo = 0.35f;
    public float velocidadBalanceo = 1.4f;
    [Range(0f, 0.3f)] public float pulso = 0.07f;

    [Header("Mensajes")]
    public MensajeTexto mensajeBloqueada = new MensajeTexto("Medusa", "Paga a las orcas y te enseñaré un sitio.");
    public MensajeTexto mensajeGuiar = new MensajeTexto("Medusa", "¡Sígueme!");
    public MensajeTexto mensajeLlegada = new MensajeTexto("Medusa", "Hemos llegado.");

    private readonly Dictionary<ulong, float> proximoAviso = new Dictionary<ulong, float>();
    private Estado estado = Estado.Esperando;
    private Vector3 velocidadActual;
    private Vector3 posicionVisual;
    private Vector3 escalaVisual;
    private int siguientePunto = 0;
    private bool parada = false;
    private InteracciónAgarrar cercano;
    private float proximaBusqueda = 0f;

    // Guarda la posición y el tamaño del modelo para el balanceo
    private void Awake()
    {
        if (visual == null) return;
        posicionVisual = visual.localPosition;
        escalaVisual = visual.localScale;
    }

    // Balancea el modelo en todos los ordenadores y, solo en el host, decide qué hacer
    private void Update()
    {
        Balancear();

        if (IsSpawned ? !IsServer : JugadorLocal.EnRed()) return;

        BuscarCercano();

        if (estado == Estado.Esperando) Esperar();
        else if (estado == Estado.Guiando) Guiar();
        else Mover(Vector3.zero);
    }

    // Busca cada poco al jugador vivo más cercano
    private void BuscarCercano()
    {
        if (Time.time < proximaBusqueda) return;
        proximaBusqueda = Time.time + 0.25f;

        cercano = null;
        float mejor = float.MaxValue;
        foreach (InteracciónAgarrar jugador in FindObjectsByType<InteracciónAgarrar>(FindObjectsSortMode.None))
        {
            if (EstadoJugadorRed.JugadorCaido(jugador)) continue;

            float distancia = Vector3.Distance(transform.position, jugador.transform.position);
            if (distancia >= mejor) continue;
            mejor = distancia;
            cercano = jugador;
        }
    }

    // Espera a que se acerque alguien: si la cueva ya está abierta empieza a guiar, y si no, le avisa
    private void Esperar()
    {
        Mover(Vector3.zero);
        if (cercano == null || DistanciaCercano() > distanciaActivar) return;

        if (GestorPlazos.CapituloEnCurso() < capituloNecesario)
        {
            AvisarBloqueada();
            return;
        }

        if (ruta == null || ruta.Cantidad() == 0) return;

        estado = Estado.Guiando;
        siguientePunto = 0;
        parada = false;
        if (IsSpawned) GuiarRpc();
        else mensajeGuiar.Mostrar();
    }

    // Avisa solo al jugador que se ha acercado, sin repetírselo hasta pasado un tiempo
    private void AvisarBloqueada()
    {
        NetworkObject objetoRed = cercano.GetComponentInParent<NetworkObject>();
        ulong id = IsSpawned && objetoRed != null ? objetoRed.OwnerClientId : 0;

        float proximo;
        if (proximoAviso.TryGetValue(id, out proximo) && Time.time < proximo) return;
        proximoAviso[id] = Time.time + esperaRepetirAviso;

        if (IsSpawned) BloqueadaRpc(RpcTarget.Single(id, RpcTargetUse.Temp));
        else mensajeBloqueada.Mostrar();
    }

    // Va de punto en punto y se para si el jugador más cercano se queda muy atrás
    private void Guiar()
    {
        Vector3 destino = ruta.Punto(siguientePunto);
        ActualizarParada(destino);

        if (parada)
        {
            Mover(Vector3.zero);
            return;
        }

        Vector3 camino = destino - transform.position;
        bool ultimo = siguientePunto == ruta.Cantidad() - 1;

        if (camino.magnitude <= (ultimo ? 0.5f : distanciaPunto))
        {
            if (ultimo) Llegar();
            else siguientePunto++;
            return;
        }

        float rapidez = ultimo ? Mathf.Min(velocidad, 0.5f + camino.magnitude) : velocidad;
        Mover(camino.normalized * rapidez);
    }

    // Decide si toca esperar: el jugador está lejos y además más lejos del siguiente punto que la medusa
    private void ActualizarParada(Vector3 destino)
    {
        if (cercano == null)
        {
            parada = true;
            return;
        }

        float distancia = DistanciaCercano();
        bool vaPorDelante = Vector3.Distance(cercano.transform.position, destino) < Vector3.Distance(transform.position, destino);

        if (vaPorDelante || distancia <= distanciaSeguir) parada = false;
        else if (distancia >= distanciaParar) parada = true;
    }

    // Termina la ruta y da la pista del tesoro a los dos jugadores
    private void Llegar()
    {
        estado = Estado.Llegada;
        if (IsSpawned) LlegadaRpc();
        else mensajeLlegada.Mostrar();
    }

    // Cambia la velocidad poco a poco, avanza y gira hacia donde nada (o hacia el jugador si está quieta)
    private void Mover(Vector3 velocidadDeseada)
    {
        velocidadActual = Vector3.Lerp(velocidadActual, velocidadDeseada, 1f - Mathf.Exp(-suavizado * Time.deltaTime));
        transform.position += velocidadActual * Time.deltaTime;

        Vector3 mirar = velocidadDeseada;
        if (mirar == Vector3.zero && cercano != null && DistanciaCercano() < distanciaParar * 2f) mirar = cercano.transform.position - transform.position;
        mirar.y = 0f;
        if (mirar.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirar), 1f - Mathf.Exp(-velocidadGiro * Time.deltaTime));
    }

    // Devuelve la distancia al jugador más cercano
    private float DistanciaCercano()
    {
        return Vector3.Distance(transform.position, cercano.transform.position);
    }

    // Sube y baja el modelo y lo hace latir como una medusa, sin tocar la posición de red
    private void Balancear()
    {
        if (visual == null) return;

        float onda = Mathf.Sin(Time.time * velocidadBalanceo);
        visual.localPosition = posicionVisual + Vector3.up * onda * alturaBalanceo;

        float latido = Mathf.Sin(Time.time * velocidadBalanceo * 2f) * pulso;
        visual.localScale = Vector3.Scale(escalaVisual, new Vector3(1f + latido, 1f - latido, 1f + latido));
    }

    // El jugador que se ha acercado ve que aún debe pagar
    [Rpc(SendTo.SpecifiedInParams)]
    private void BloqueadaRpc(RpcParams parametros)
    {
        mensajeBloqueada.Mostrar();
    }

    // Los dos jugadores ven que la medusa empieza a guiar
    [Rpc(SendTo.Everyone)]
    private void GuiarRpc()
    {
        mensajeGuiar.Mostrar();
    }

    // Los dos jugadores ven la pista de la llegada
    [Rpc(SendTo.Everyone)]
    private void LlegadaRpc()
    {
        mensajeLlegada.Mostrar();
    }

    // Dibuja en la vista Scene las distancias de activar y de esperar
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, distanciaActivar);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, distanciaParar);
    }
}
