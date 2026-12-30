// Orca jefa: el host la mueve, decide sus ataques y lleva su vida; persigue al jugador vivo más cercano, avisa, muerde y se aparta. Al 66 % y al 33 % se enfurece. Solo la hiere el artefacto.
using System.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class OrcaJefaRed : NetworkBehaviour
{
    public static OrcaJefaRed Instancia { get; private set; }

    [Header("Referencias")]
    [Tooltip("Hijo con el modelo; se balancea en cada ordenador")]
    public Transform visual;
    public Transform boca;
    public Light luzFuria;

    [Header("Vida")]
    public string nombre = "Orca jefa";
    public float vidaBase = 1500f;
    [Tooltip("Con dos jugadores dentro, la vida se multiplica por esto")]
    public float multiplicadorDosJugadores = 1.6f;

    [Header("Movimiento (un valor por fase)")]
    public float[] velocidad = { 6f, 7.5f, 9f };
    public float[] giroPorSegundo = { 70f, 95f, 125f };
    public float margenSuelo = 5f;
    public float margenBorde = 8f;

    [Header("Mordisco (un valor por fase)")]
    public float[] daño = { 20f, 25f, 30f };
    public float[] segundosEntreAtaques = { 3.2f, 2.3f, 1.4f };
    public float[] tiempoAviso = { 0.75f, 0.6f, 0.45f };
    public float velocidadMordisco = 24f;
    public float duracionMordisco = 0.6f;
    public float distanciaParaMorder = 11f;
    public float radioMordisco = 4.5f;

    [Header("Efectos")]
    public GameObject prefabRugido;
    public AudioClip sonidoRugido;
    public Color colorHerida = new Color(1f, 0.35f, 0.3f);
    public Color colorInmune = new Color(0.45f, 0.75f, 1f);

    [Header("Mensajes al enfurecerse (fase 2 y fase 3)")]
    public MensajeTexto[] mensajesFase;

    [Header("Derrota")]
    public float duracionDerrota = 6f;
    public MensajeTexto mensajeDerrota = new MensajeTexto("Orca jefa", "Imposible... Deuda... saldada...");

    private enum Estado { Perseguir, Avisar, Morder, Apartarse }

    private readonly NetworkVariable<float> vida = new NetworkVariable<float>(1f);
    private readonly NetworkVariable<float> vidaMaxima = new NetworkVariable<float>(1f);
    private readonly NetworkVariable<int> fase = new NetworkVariable<int>(0);
    private readonly NetworkVariable<bool> avisando = new NetworkVariable<bool>(false);
    private readonly NetworkVariable<bool> derrotada = new NetworkVariable<bool>(false);

    private static readonly int IdColor = Shader.PropertyToID("_BaseColor");

    private Rigidbody rb;
    private Terrain terreno;
    private ArenaJefa arena;
    private int jugadoresIniciales = 1;
    private Estado estado = Estado.Perseguir;
    private float finEstado;
    private Vector3 direccionMordisco;
    private bool haMordido;
    private VidaJugador objetivo;

    private Renderer[] renderers;
    private MaterialPropertyBlock bloque;
    private Color colorDestello;
    private float finDestello;
    private float intensidadLuz;
    private Vector3 escalaVisual;
    private float proximoAvisoInmune;

    // Datos que leen la barra de vida y la arena
    public int Fase { get { return fase.Value; } }
    public bool Derrotada { get { return derrotada.Value; } }
    public float VidaActual { get { return vida.Value; } }
    public float ProporcionVida { get { return Mathf.Clamp01(vida.Value / Mathf.Max(1f, vidaMaxima.Value)); } }

    // Guarda las referencias y deja el cuerpo sin física propia (se mueve por código)
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        terreno = Terrain.activeTerrain;

        renderers = visual.GetComponentsInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        escalaVisual = visual.localScale;
        if (luzFuria != null) intensidadLuz = luzFuria.intensity;
    }

    // El host le dice a qué arena pertenece y cuántos jugadores luchan
    public void Preparar(ArenaJefa nuevaArena, int jugadores)
    {
        arena = nuevaArena;
        jugadoresIniciales = jugadores;
    }

    // Al aparecer en red se pone la vida completa y ruge
    public override void OnNetworkSpawn()
    {
        Instancia = this;
        fase.OnValueChanged += AlCambiarFase;
        derrotada.OnValueChanged += AlCambiarDerrotada;

        if (IsServer)
        {
            vidaMaxima.Value = vidaBase * (jugadoresIniciales >= 2 ? multiplicadorDosJugadores : 1f);
            vida.Value = vidaMaxima.Value;
            CambiarEstado(Estado.Apartarse, 2.5f);
        }
        Rugir();
    }

    // Al retirarse deja de verse en todas las pantallas
    public override void OnNetworkDespawn()
    {
        fase.OnValueChanged -= AlCambiarFase;
        derrotada.OnValueChanged -= AlCambiarDerrotada;
        if (Instancia == this) Instancia = null;
        foreach (Renderer r in renderers) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    /*----------------------------------- COMPORTAMIENTO (HOST) -----------------------------------*/

    // En cada paso de física el host decide y mueve a la jefa
    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || derrotada.Value || arena == null) return;

        BuscarObjetivo();
        if (objetivo == null) return;

        Vector3 haciaObjetivo = objetivo.transform.position - transform.position;
        int f = fase.Value;

        switch (estado)
        {
            case Estado.Perseguir:
                Nadar(haciaObjetivo, Mathf.Min(Valor(velocidad, f), haciaObjetivo.magnitude * 2f), 1f);
                bool deFrente = Vector3.Angle(transform.forward, haciaObjetivo) < 35f;
                if (deFrente && Vector3.Distance(boca.position, objetivo.transform.position) < distanciaParaMorder)
                {
                    avisando.Value = true;
                    CambiarEstado(Estado.Avisar, Valor(tiempoAviso, f));
                }
                break;

            case Estado.Avisar:
                Girar(haciaObjetivo, 1.5f);
                Desplazar(-transform.forward * 3f);
                if (Time.time < finEstado) break;
                direccionMordisco = haciaObjetivo.normalized;
                haMordido = false;
                CambiarEstado(Estado.Morder, duracionMordisco);
                break;

            case Estado.Morder:
                Girar(direccionMordisco, 3f);
                Desplazar(direccionMordisco * velocidadMordisco);
                IntentarMorder();
                if (Time.time < finEstado && !haMordido) break;
                avisando.Value = false;
                CambiarEstado(Estado.Apartarse, Valor(segundosEntreAtaques, f));
                break;

            case Estado.Apartarse:
                Nadar(DireccionApartarse(haciaObjetivo), Valor(velocidad, f), 0.8f);
                if (Time.time >= finEstado) CambiarEstado(Estado.Perseguir, 0f);
                break;
        }
    }

    // Elige al jugador vivo más cercano dentro de la arena
    private void BuscarObjetivo()
    {
        objetivo = null;
        float mejor = float.MaxValue;
        foreach (VidaJugador candidato in VidaJugador.Todos)
        {
            if (!arena.EstaVivoDentro(candidato)) continue;
            float distancia = Vector3.Distance(transform.position, candidato.transform.position);
            if (distancia >= mejor) continue;
            mejor = distancia;
            objetivo = candidato;
        }
    }

    // Pasa a otro estado durante unos segundos
    private void CambiarEstado(Estado nuevo, float segundos)
    {
        estado = nuevo;
        finEstado = Time.time + segundos;
    }

    // Nada alrededor del jugador, alejándose si está muy cerca y acercándose si está lejos
    private Vector3 DireccionApartarse(Vector3 haciaObjetivo)
    {
        Vector3 plano = new Vector3(haciaObjetivo.x, 0f, haciaObjetivo.z);
        Vector3 lado = Vector3.Cross(Vector3.up, plano.normalized);
        if (Vector3.Dot(lado, transform.forward) < 0f) lado = -lado;
        float acercarse = Mathf.Clamp((plano.magnitude - 26f) / 15f, -1f, 1f);
        return lado + plano.normalized * acercarse + Vector3.up * Mathf.Clamp(haciaObjetivo.y / 20f, -0.4f, 0.4f);
    }

    // Gira hacia una dirección y avanza hacia donde mira
    private void Nadar(Vector3 direccion, float metrosPorSegundo, float factorGiro)
    {
        Girar(direccion, factorGiro);
        Desplazar(transform.forward * metrosPorSegundo);
    }

    // Gira poco a poco sin ponerse nunca en vertical
    private void Girar(Vector3 direccion, float factor)
    {
        if (direccion.sqrMagnitude < 0.01f) return;
        direccion.Normalize();
        direccion.y = Mathf.Clamp(direccion.y, -0.7f, 0.7f);
        Quaternion destino = Quaternion.LookRotation(direccion);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, destino, Valor(giroPorSegundo, fase.Value) * factor * Time.fixedDeltaTime));
    }

    // Avanza sin salirse de la arena ni atravesar el suelo o el techo
    private void Desplazar(Vector3 velocidadActual)
    {
        Vector3 posicion = rb.position + velocidadActual * Time.fixedDeltaTime;
        Bounds limites = arena.Limites;

        posicion.x = Mathf.Clamp(posicion.x, limites.min.x + margenBorde, limites.max.x - margenBorde);
        posicion.z = Mathf.Clamp(posicion.z, limites.min.z + margenBorde, limites.max.z - margenBorde);

        float techo = limites.max.y - margenSuelo;
        float suelo = AlturaSuelo(posicion) + margenSuelo;
        if (suelo > techo)
        {
            // Aquí la ladera no deja hueco: vuelve hacia el centro
            Vector3 alCentro = limites.center - posicion;
            alCentro.y = 0f;
            posicion += alCentro.normalized * Mathf.Max(velocidadActual.magnitude * 1.5f, 4f) * Time.fixedDeltaTime;
            suelo = Mathf.Min(AlturaSuelo(posicion) + margenSuelo, techo);
        }
        posicion.y = Mathf.Clamp(posicion.y, suelo, techo);
        rb.MovePosition(posicion);
    }

    // Altura del fondo marino en un punto
    private float AlturaSuelo(Vector3 punto)
    {
        return terreno.SampleHeight(punto) + terreno.transform.position.y;
    }

    // Muerde una sola vez por embestida a quien tenga delante de la boca
    private void IntentarMorder()
    {
        if (haMordido) return;
        foreach (VidaJugador candidato in VidaJugador.Todos)
        {
            if (!arena.EstaVivoDentro(candidato)) continue;
            if (Vector3.Distance(boca.position, candidato.transform.position) > radioMordisco) continue;

            haMordido = true;
            CombateRed combate = candidato.GetComponent<CombateRed>();
            if (combate != null && combate.IsSpawned) combate.AplicarDaño(Valor(daño, fase.Value));
            else candidato.RecibirDaño(Valor(daño, fase.Value));
        }
    }

    /*----------------------------------- DAÑO -----------------------------------*/

    // Quien dispara el artefacto ve el daño al momento y se lo comunica al host
    public void RecibirArtefacto(float cantidad, Vector3 punto)
    {
        if (!IsSpawned || derrotada.Value) return;
        TextoMundo.Crear("-" + Mathf.RoundToInt(cantidad), punto, new Color(1f, 0.85f, 0.25f), 9f);
        PedirDañoRpc(cantidad);
    }

    // El host resta la vida, cambia de fase y decide la derrota (no se gana si ya no queda nadie vivo dentro)
    [Rpc(SendTo.Server)]
    private void PedirDañoRpc(float cantidad)
    {
        if (cantidad <= 0f || derrotada.Value || arena == null || arena.ContarVivosDentro() == 0) return;

        vida.Value = Mathf.Max(0f, vida.Value - cantidad);
        DestelloRpc();

        if (vida.Value <= 0f)
        {
            Derrotar();
            return;
        }

        int nuevaFase = ProporcionVida <= 0.33f ? 2 : ProporcionVida <= 0.66f ? 1 : 0;
        if (nuevaFase > fase.Value) fase.Value = nuevaFase;
    }

    // Todos la ven encenderse en rojo al ser herida
    [Rpc(SendTo.Everyone)]
    private void DestelloRpc()
    {
        Destellar(colorHerida);
    }

    // El disparo normal no le hace nada: destello azul en todas las pantallas y texto para quien dispara
    public void MostrarInmune(Vector3 punto, bool esMio)
    {
        if (derrotada.Value) return;
        Destellar(colorInmune);
        if (!esMio || Time.time < proximoAvisoInmune) return;
        proximoAvisoInmune = Time.time + 0.4f;
        TextoMundo.Crear("¡Inmune!", punto, colorInmune, 8f);
    }

    // Tiñe el modelo un instante
    private void Destellar(Color color)
    {
        colorDestello = color;
        finDestello = Time.time + 0.18f;
    }

    /*----------------------------------- FASES Y DERROTA -----------------------------------*/

    // En todos los ordenadores ruge, tiembla la cámara y sale el mensaje de la fase
    private void AlCambiarFase(int anterior, int actual)
    {
        if (actual <= anterior) return;
        Rugir();
        if (actual - 1 < mensajesFase.Length) mensajesFase[actual - 1].Mostrar(true);
    }

    // Efecto de rugido con temblor de cámara
    private void Rugir()
    {
        if (prefabRugido != null) Destroy(Instantiate(prefabRugido, boca.position, transform.rotation), 4f);
        if (sonidoRugido != null) AudioSource.PlayClipAtPoint(sonidoRugido, transform.position);
    }

    // El host la marca como derrotada, avisa a la arena y la hunde
    private void Derrotar()
    {
        derrotada.Value = true;
        arena.JefaDerrotada();
        StartCoroutine(Hundir());
    }

    // El host la lleva al fondo y la retira de la red al acabar la animación
    private IEnumerator Hundir()
    {
        for (float t = 0f; t < duracionDerrota; t += Time.deltaTime)
        {
            Vector3 posicion = transform.position;
            posicion.y = Mathf.MoveTowards(posicion.y, AlturaSuelo(posicion) + 2f, 5f * Time.deltaTime);
            transform.position = posicion;
            yield return null;
        }
        if (IsSpawned) NetworkObject.Despawn(true);
    }

    // En todos los ordenadores deja de chocar y empieza la animación de derrota
    private void AlCambiarDerrotada(bool anterior, bool actual)
    {
        if (!actual) return;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        Rugir();
        mensajeDerrota.Mostrar(true);
        StartCoroutine(AnimarDerrota());
    }

    // Se da la vuelta despacio y al final encoge hasta desaparecer
    private IEnumerator AnimarDerrota()
    {
        Quaternion inicio = visual.localRotation;
        for (float t = 0f; t < duracionDerrota; t += Time.deltaTime)
        {
            float avance = t / duracionDerrota;
            visual.localRotation = inicio * Quaternion.Euler(0f, 0f, 180f * Mathf.SmoothStep(0f, 1f, avance * 1.5f));
            visual.localScale = escalaVisual * Mathf.Clamp01((1f - avance) * 4f);
            yield return null;
        }
        visual.localScale = Vector3.zero;
    }

    /*----------------------------------- ASPECTO (TODOS) -----------------------------------*/

    // En cada ordenador colea, levanta la cabeza antes de morder y muestra los destellos
    void Update()
    {
        if (!IsSpawned) return;

        if (!derrotada.Value)
        {
            float ritmo = 2.5f + fase.Value;
            float cabeceo = avisando.Value ? -14f : Mathf.Sin(Time.time * ritmo) * 4f;
            Quaternion destino = Quaternion.Euler(cabeceo, Mathf.Sin(Time.time * ritmo * 0.6f) * 5f, Mathf.Sin(Time.time * 0.8f) * 6f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, destino, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        if (luzFuria != null)
        {
            float fuerza = derrotada.Value ? 0f : avisando.Value ? 1f : 0.15f + 0.2f * fase.Value;
            luzFuria.intensity = Mathf.Lerp(luzFuria.intensity, intensidadLuz * fuerza, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        Color furia = Color.Lerp(Color.white, colorHerida, 0.18f * fase.Value + (avisando.Value ? 0.35f : 0f));
        bloque.SetColor(IdColor, Time.time < finDestello ? colorDestello : furia);
        foreach (Renderer r in renderers) r.SetPropertyBlock(bloque);
    }

    // Devuelve el valor de una lista que toca en una fase, o el último si faltan
    private static float Valor(float[] valores, int indice)
    {
        return valores[Mathf.Clamp(indice, 0, valores.Length - 1)];
    }

    // Olvida a la jefa anterior cada vez que se pulsa Play en el editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Instancia = null;
    }
}
