// Artefacto del tesoro en el jugador: el host decide quién lo tiene, el dueño lo carga con el clic izquierdo y dispara al soltar, y el compañero lo ve en la mano, cargando y disparando. No está en el inventario, así que no se pierde al morir.
using Unity.Netcode;
using UnityEngine;

public class ArtefactoRed : NetworkBehaviour
{
    [Header("Referencias")]
    public Transform camara;
    public Transform puntoMano;
    [Tooltip("Modelo que se ve en la mano, apagado hasta tener el artefacto")]
    public GameObject modelo;
    [Tooltip("Bola de energía que crece al cargar")]
    public Transform esferaCarga;
    public Light luzCarga;
    public ProyectilArtefacto prefabProyectil;

    [Header("Carga")]
    public float tiempoCargaCompleta = 1.4f;
    public float tiempoEntreDisparos = 0.4f;
    public float tamañoEsferaMaximo = 0.35f;

    [Header("Disparo (sin carga y con la carga completa)")]
    public float dañoMinimo = 20f;
    public float dañoMaximo = 100f;
    public float tamañoMinimo = 0.5f;
    public float tamañoMaximo = 1.4f;
    public float velocidadProyectil = 45f;
    public float tiempoVidaProyectil = 4f;
    public float distanciaSalida = 1.5f;

    private const float AlcanceApuntado = 200f;

    private readonly NetworkVariable<bool> tiene = new NetworkVariable<bool>(false);
    private readonly NetworkVariable<bool> cargandoRed = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private InteracciónAgarrar agarrar;
    private DisparoJugador disparoNormal;
    private Collider[] collidersJugador;
    private float carga;
    private bool cargando;
    private float tiempoProximoDisparo;
    private float intensidadLuz;

    // Indica si este jugador lleva el artefacto
    public bool Tiene { get { return IsSpawned && tiene.Value; } }

    // Guarda las referencias del jugador y empieza sin el modelo en la mano
    void Awake()
    {
        agarrar = GetComponent<InteracciónAgarrar>();
        disparoNormal = GetComponent<DisparoJugador>();
        collidersJugador = GetComponentsInChildren<Collider>();
        if (camara == null && agarrar != null) camara = agarrar.camara;
        if (puntoMano == null && agarrar != null) puntoMano = agarrar.puntoManoDerecha;
        if (luzCarga != null) intensidadLuz = luzCarga.intensity;
        if (modelo != null) modelo.SetActive(false);
    }

    // Escucha cuándo lo recibe y aplica el estado que ya hubiera
    public override void OnNetworkSpawn()
    {
        tiene.OnValueChanged += AlCambiarTiene;
        AplicarTiene();
    }

    // Deja de escuchar al retirarse de la red
    public override void OnNetworkDespawn()
    {
        tiene.OnValueChanged -= AlCambiarTiene;
    }

    // El host da el artefacto a todos los jugadores que aún no lo tengan
    public static void DarATodos()
    {
        foreach (VidaJugador vida in VidaJugador.Todos)
        {
            ArtefactoRed artefacto = vida.GetComponent<ArtefactoRed>();
            if (artefacto != null) artefacto.Cambiar(true);
        }
    }

    // Da o quita el artefacto a este jugador (solo tiene efecto en el host)
    public void Cambiar(bool valor)
    {
        if (IsServer && IsSpawned && tiene.Value != valor) tiene.Value = valor;
    }

    // En todos los ordenadores se actualiza lo que lleva en la mano
    private void AlCambiarTiene(bool anterior, bool actual)
    {
        AplicarTiene();
    }

    // Mientras lleva el artefacto, el disparo normal queda sustituido
    private void AplicarTiene()
    {
        if (disparoNormal != null) disparoNormal.sustituido = tiene.Value;
        if (!tiene.Value) Cancelar();
    }

    // El dueño controla la carga y todos ven crecer la bola de energía
    void Update()
    {
        if (!IsSpawned) return;

        if (IsOwner) ControlarDisparo();
        else carga = cargandoRed.Value ? Mathf.MoveTowards(carga, 1f, Time.deltaTime / tiempoCargaCompleta) : 0f;

        ActualizarModelo();
    }

    // Empieza a cargar al pulsar y dispara al soltar, si los controles y la mano están libres
    private void ControlarDisparo()
    {
        bool bloqueado = EstadoJuego.ControlesBloqueados || EstadoJuego.RatonLibre || EstadoJuego.JugadorEnZonaCompra;
        if (!tiene.Value || bloqueado || (agarrar != null && agarrar.TieneObjetoAgarrado()))
        {
            Cancelar();
            return;
        }

        ProcesarCarga(Input.GetMouseButtonDown(0), Input.GetMouseButton(0));
    }

    // Acumula carga mientras se mantiene pulsado y dispara al soltar
    private void ProcesarCarga(bool pulsa, bool mantiene)
    {
        if (pulsa && !cargando && Time.time >= tiempoProximoDisparo)
        {
            cargando = true;
            carga = 0f;
            cargandoRed.Value = true;
        }
        if (!cargando) return;

        carga = Mathf.MoveTowards(carga, 1f, Time.deltaTime / tiempoCargaCompleta);
        if (mantiene) return;

        float acumulada = carga;
        Cancelar();
        Disparar(acumulada);
    }

    // Olvida la carga sin disparar
    private void Cancelar()
    {
        if (cargando && IsSpawned && IsOwner) cargandoRed.Value = false;
        cargando = false;
        carga = 0f;
    }

    // Lanza el proyectil hacia el centro de la vista y avisa al compañero para que lo vea
    private void Disparar(float cargaUsada)
    {
        if (camara == null || prefabProyectil == null) return;
        tiempoProximoDisparo = Time.time + tiempoEntreDisparos;

        Vector3 origen = puntoMano != null ? puntoMano.position : camara.position;
        Vector3 direccion = (PuntoApuntado() - origen).normalized;
        Vector3 posicion = origen + direccion * distanciaSalida;

        CrearProyectil(posicion, direccion, cargaUsada, Mathf.Lerp(dañoMinimo, dañoMaximo, cargaUsada));
        MostrarDisparoRpc(posicion, direccion, cargaUsada);
    }

    // En las otras pantallas aparece el mismo proyectil sin daño (el daño ya lo cuenta quien dispara)
    [Rpc(SendTo.NotMe)]
    private void MostrarDisparoRpc(Vector3 posicion, Vector3 direccion, float cargaUsada)
    {
        CrearProyectil(posicion, direccion, cargaUsada, 0f);
    }

    // Crea el proyectil más grande cuanto mayor es la carga, sin que choque con quien lo lanza
    private void CrearProyectil(Vector3 posicion, Vector3 direccion, float cargaUsada, float daño)
    {
        ProyectilArtefacto proyectil = Instantiate(prefabProyectil, posicion, Quaternion.LookRotation(direccion));
        proyectil.transform.localScale = Vector3.one * Mathf.Lerp(tamañoMinimo, tamañoMaximo, cargaUsada);

        Collider colliderProyectil = proyectil.GetComponent<Collider>();
        foreach (Collider c in collidersJugador)
        {
            if (c != null) Physics.IgnoreCollision(colliderProyectil, c);
        }

        proyectil.Lanzar(direccion * velocidadProyectil, daño, tiempoVidaProyectil);
    }

    // Devuelve el punto del mundo que hay en el centro de la vista, o uno lejano si no se mira nada
    private Vector3 PuntoApuntado()
    {
        RaycastHit hit;
        if (Physics.Raycast(camara.position, camara.forward, out hit, AlcanceApuntado, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return hit.point;
        return camara.position + camara.forward * AlcanceApuntado;
    }

    // Enseña el artefacto si la mano está libre y hace crecer su energía con la carga
    private void ActualizarModelo()
    {
        if (modelo == null) return;

        bool manoOcupada = IsOwner && agarrar != null && agarrar.TieneObjetoAgarrado();
        bool visible = tiene.Value && !manoOcupada && !EstadoJugadorRed.JugadorCaido(this);
        if (modelo.activeSelf != visible) modelo.SetActive(visible);
        if (!visible) return;

        float temblor = carga >= 1f ? 1f + Mathf.Sin(Time.time * 30f) * 0.08f : 1f;
        if (esferaCarga != null) esferaCarga.localScale = Vector3.one * Mathf.Lerp(0.08f, tamañoEsferaMaximo, carga) * temblor;
        if (luzCarga != null) luzCarga.intensity = intensidadLuz * Mathf.Lerp(0.15f, 1f, carga);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Solo para pruebas: pide al host que le dé o le quite el artefacto
    [Rpc(SendTo.Server)]
    public void PedirParaPruebasRpc(bool valor)
    {
        Cambiar(valor);
    }
#endif
}
