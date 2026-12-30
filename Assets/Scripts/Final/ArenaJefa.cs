// Arena de la orca jefa: el host empieza el combate cuando entra un jugador con el artefacto, cierra las salidas con rocas, llama a los secuaces, lo reinicia si no queda nadie vivo dentro y avisa de la victoria a todos.
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ArenaJefa : NetworkBehaviour
{
    [Header("Zona de combate (caja en coordenadas del mundo)")]
    public Vector3 centro;
    public Vector3 tamaño = new Vector3(100f, 45f, 100f);

    [Header("Jefa")]
    public OrcaJefaRed prefabJefa;
    public Transform puntoAparicion;

    [Header("Cierres de las salidas")]
    [Tooltip("Cada cierre tiene su collider y un primer hijo con las rocas que suben del suelo")]
    public GameObject[] cierres;
    public float hundimientoRocas = 16f;
    public float duracionCierre = 1.2f;

    [Header("Inicio y reinicio")]
    [Tooltip("Si el compañero está vivo y cerca pero aún fuera, se le espera este tiempo antes de cerrar")]
    public float esperaCompañero = 6f;
    public float distanciaCompañero = 70f;
    public float esperaReinicio = 1f;

    [Header("Secuaces (un valor por fase de la jefa)")]
    public EnemigoRed[] prefabsSecuaces;
    public Transform[] puntosSecuaces;
    public float[] segundosEntreOleadas = { 14f, 10f, 7f };
    public int[] secuacesPorOleada = { 1, 2, 2 };
    public int[] maximoVivos = { 3, 4, 6 };

    [Header("Victoria")]
    public float esperaVictoria = 7f;

    [Header("Mensajes")]
    public MensajeTexto[] alEmpezar;
    public MensajeTexto alReiniciar = new MensajeTexto("Orca jefa", "¿Ya está? Volved cuando queráis. La deuda no caduca.");

    private readonly NetworkVariable<bool> enCombate = new NetworkVariable<bool>(false);
    private readonly NetworkVariable<bool> ganado = new NetworkVariable<bool>(false);

    private readonly List<EnemigoRed> secuaces = new List<EnemigoRed>();
    private OrcaJefaRed jefa;
    private float proximaRevision;
    private float limiteEspera = -1f;
    private float momentoVacia = -1f;
    private float proximaOleada;
    private Coroutine animacionCierre;

    // Indica si hay combate ahora mismo
    public bool EnCombate { get { return IsSpawned && enCombate.Value; } }

    // Límites de la zona de combate
    public Bounds Limites { get { return new Bounds(centro, tamaño); } }

    // Empieza con las salidas abiertas
    void Awake()
    {
        foreach (GameObject cierre in cierres) cierre.SetActive(false);
    }

    // Escucha el combate; quien se conecta a mitad ve ya las rocas puestas
    public override void OnNetworkSpawn()
    {
        enCombate.OnValueChanged += AlCambiarCombate;
        if (enCombate.Value) CambiarCierres(true);
    }

    // Deja de escuchar al retirarse de la red
    public override void OnNetworkDespawn()
    {
        enCombate.OnValueChanged -= AlCambiarCombate;
    }

    // El host revisa varias veces por segundo quién está dentro
    void Update()
    {
        if (!IsSpawned || !IsServer || ganado.Value || Time.time < proximaRevision) return;
        proximaRevision = Time.time + 0.2f;

        if (enCombate.Value) RevisarCombate();
        else RevisarEntrada();
    }

    // Empieza el combate si hay dentro alguien vivo con el artefacto, esperando un poco al compañero si viene detrás
    private void RevisarEntrada()
    {
        bool hayArtefacto = false;
        bool faltaCompañero = false;

        foreach (VidaJugador vida in VidaJugador.Todos)
        {
            if (!EstaVivo(vida)) continue;

            if (Limites.Contains(vida.transform.position))
            {
                ArtefactoRed artefacto = vida.GetComponent<ArtefactoRed>();
                if (artefacto != null && artefacto.Tiene) hayArtefacto = true;
            }
            else if (Limites.SqrDistance(vida.transform.position) < distanciaCompañero * distanciaCompañero) faltaCompañero = true;
        }

        if (!hayArtefacto)
        {
            limiteEspera = -1f;
            return;
        }

        if (limiteEspera < 0f) limiteEspera = Time.time + esperaCompañero;
        if (faltaCompañero && Time.time < limiteEspera) return;

        Empezar();
    }

    // Cierra las salidas y hace aparecer a la jefa con la vida completa
    private void Empezar()
    {
        limiteEspera = -1f;
        momentoVacia = -1f;
        proximaOleada = Time.time + ValorFase(segundosEntreOleadas, 0);

        jefa = Instantiate(prefabJefa, puntoAparicion.position, puntoAparicion.rotation);
        jefa.Preparar(this, ContarVivosDentro());
        jefa.NetworkObject.Spawn(true);
        enCombate.Value = true;
    }

    // Durante el combate comprueba si queda alguien vivo y llama a los secuaces
    private void RevisarCombate()
    {
        if (ContarVivosDentro() == 0)
        {
            if (momentoVacia < 0f) momentoVacia = Time.time;
            if (Time.time - momentoVacia >= esperaReinicio) ReiniciarCombate();
            return;
        }
        momentoVacia = -1f;

        if (Time.time >= proximaOleada) LlamarSecuaces();
    }

    // Retira a la jefa y a los secuaces y abre la arena para volver a intentarlo
    private void ReiniciarCombate()
    {
        if (jefa != null && jefa.IsSpawned) jefa.NetworkObject.Despawn(true);
        jefa = null;
        RetirarSecuaces();
        enCombate.Value = false;
        ReinicioRpc();
    }

    // Todos leen la burla de la jefa cuando el combate se reinicia
    [Rpc(SendTo.Everyone)]
    private void ReinicioRpc()
    {
        alReiniciar.Mostrar();
    }

    // Hace aparecer una oleada según la fase, sin pasar del máximo de vivos
    private void LlamarSecuaces()
    {
        int fase = jefa != null ? jefa.Fase : 0;
        proximaOleada = Time.time + ValorFase(segundosEntreOleadas, fase);
        secuaces.RemoveAll(s => s == null || !s.IsSpawned);

        int cantidad = Mathf.Min(ValorFase(secuacesPorOleada, fase), ValorFase(maximoVivos, fase) - secuaces.Count);
        for (int i = 0; i < cantidad; i++)
        {
            Transform punto = puntosSecuaces[Random.Range(0, puntosSecuaces.Length)];
            EnemigoRed prefab = prefabsSecuaces[Random.Range(0, prefabsSecuaces.Length)];
            EnemigoRed secuaz = Instantiate(prefab, punto.position + Random.insideUnitSphere * 2f, punto.rotation);
            secuaz.NetworkObject.Spawn(true);
            secuaces.Add(secuaz);
        }
    }

    // Quita de la red a todos los secuaces que sigan vivos
    private void RetirarSecuaces()
    {
        foreach (EnemigoRed secuaz in secuaces)
        {
            if (secuaz != null && secuaz.IsSpawned) secuaz.NetworkObject.Despawn(true);
        }
        secuaces.Clear();
    }

    // La jefa avisa al host de que ha caído: se retiran los secuaces, se abre la arena y ganan todos
    public void JefaDerrotada()
    {
        if (!IsServer || ganado.Value) return;

        ganado.Value = true;
        RetirarSecuaces();
        enCombate.Value = false;
        VictoriaRpc();
    }

    // Empieza la victoria en todos los ordenadores
    [Rpc(SendTo.Everyone)]
    private void VictoriaRpc()
    {
        if (PantallaVictoria.Instancia != null) PantallaVictoria.Instancia.Empezar(esperaVictoria);
    }

    // En todos los ordenadores se mueven las rocas y, al empezar, habla la jefa
    private void AlCambiarCombate(bool anterior, bool actual)
    {
        CambiarCierres(actual);
        if (!actual) return;
        for (int i = alEmpezar.Length - 1; i >= 0; i--) alEmpezar[i].Mostrar(true);
    }

    // Cierra o abre las salidas con su animación
    private void CambiarCierres(bool cerrar)
    {
        if (animacionCierre != null) StopCoroutine(animacionCierre);
        animacionCierre = StartCoroutine(MoverRocas(cerrar));
    }

    // Las rocas suben del suelo al cerrar y se hunden al abrir; el collider actúa desde el primer momento
    private IEnumerator MoverRocas(bool cerrar)
    {
        foreach (GameObject cierre in cierres)
        {
            cierre.SetActive(true);
            cierre.GetComponent<Collider>().enabled = cerrar;
        }

        for (float t = 0f; t < duracionCierre; t += Time.deltaTime)
        {
            float avance = Mathf.SmoothStep(0f, 1f, t / duracionCierre);
            ColocarRocas(cerrar ? 1f - avance : avance);
            yield return null;
        }

        ColocarRocas(cerrar ? 0f : 1f);
        if (!cerrar)
        {
            foreach (GameObject cierre in cierres) cierre.SetActive(false);
        }
        animacionCierre = null;
    }

    // Coloca las rocas de cada cierre: 0 = arriba del todo, 1 = hundidas
    private void ColocarRocas(float hundidas)
    {
        foreach (GameObject cierre in cierres)
            cierre.transform.GetChild(0).position = cierre.transform.position + Vector3.down * hundimientoRocas * hundidas;
    }

    // Cuenta los jugadores vivos que están dentro de la arena
    public int ContarVivosDentro()
    {
        int vivos = 0;
        foreach (VidaJugador vida in VidaJugador.Todos)
        {
            if (EstaVivoDentro(vida)) vivos++;
        }
        return vivos;
    }

    // Indica si un jugador está vivo y dentro de la arena
    public bool EstaVivoDentro(VidaJugador vida)
    {
        return EstaVivo(vida) && Limites.Contains(vida.transform.position);
    }

    // Indica si un jugador está vivo (del jugador local se sabe al instante; del compañero, cuando cae)
    private static bool EstaVivo(VidaJugador vida)
    {
        if (vida == null || !vida.gameObject.activeInHierarchy || EstadoJugadorRed.JugadorCaido(vida)) return false;
        return !JugadorLocal.EsLocal(vida) || vida.ObtenerVida() > 0f;
    }

    // Devuelve el valor de una lista que toca en una fase, o el último si faltan
    private static T ValorFase<T>(T[] valores, int fase)
    {
        return valores[Mathf.Clamp(fase, 0, valores.Length - 1)];
    }

    // Dibuja la zona de combate en la vista Scene
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(centro, tamaño);
    }
}
