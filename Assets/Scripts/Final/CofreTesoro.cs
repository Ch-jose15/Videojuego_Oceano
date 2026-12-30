// Cofre del tesoro: se abre con E una sola vez, el host guarda que está abierto y da el artefacto a todos los jugadores, y la tapa, la luz y las partículas se ven en todas las pantallas.
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class CofreTesoro : NetworkBehaviour, IInteractuable
{
    [Header("Referencias")]
    public Transform tapa;
    public Light luz;
    public ParticleSystem particulas;
    [Tooltip("Copia del artefacto que sube del cofre al abrirlo")]
    public Transform artefactoVisual;

    [Header("Apertura")]
    public string textoAviso = "Pulsa <b>E</b> para abrir el tesoro";
    public float anguloAbierta = -105f;
    public float duracionTapa = 1.6f;
    public float alturaArtefacto = 3.5f;
    public float duracionArtefacto = 3.5f;

    [Header("Mensajes al abrirlo")]
    public MensajeTexto[] mensajes;

    private readonly NetworkVariable<bool> abierto = new NetworkVariable<bool>(false);
    private float proximoReparto;
    private float intensidadLuz;

    // Texto que ve el jugador al mirarlo
    public string TextoAviso { get { return textoAviso; } }

    // Empieza cerrado y sin luz
    void Awake()
    {
        intensidadLuz = luz.intensity;
        luz.enabled = false;
        artefactoVisual.gameObject.SetActive(false);
    }

    // Escucha la apertura; si ya estaba abierto se enseña abierto sin repetir los mensajes
    public override void OnNetworkSpawn()
    {
        abierto.OnValueChanged += AlCambiarAbierto;
        if (abierto.Value) MostrarAbierto();
    }

    // Deja de escuchar al retirarse de la red
    public override void OnNetworkDespawn()
    {
        abierto.OnValueChanged -= AlCambiarAbierto;
    }

    // Solo se puede abrir una vez
    public bool PuedeInteractuar()
    {
        return IsSpawned && !abierto.Value;
    }

    // El jugador local pide al host que lo abra
    public void Interactuar(InteracciónAgarrar jugador)
    {
        if (PuedeInteractuar()) PedirAbrirRpc();
    }

    // El host lo marca abierto (la primera petición gana)
    [Rpc(SendTo.Server)]
    private void PedirAbrirRpc()
    {
        abierto.Value = true;
    }

    // Con el cofre abierto, el host da el artefacto a todos, también a quien se conecte más tarde
    void Update()
    {
        if (!IsSpawned || !IsServer || !abierto.Value || Time.time < proximoReparto) return;

        proximoReparto = Time.time + 1f;
        ArtefactoRed.DarATodos();
    }

    // En todos los ordenadores se ve la apertura y salen los mensajes
    private void AlCambiarAbierto(bool anterior, bool actual)
    {
        if (!actual) return;

        StartCoroutine(Abrir());
        for (int i = mensajes.Length - 1; i >= 0; i--) mensajes[i].Mostrar(true);
    }

    // Levanta la tapa, enciende la luz y hace subir el artefacto girando
    private IEnumerator Abrir()
    {
        luz.enabled = true;
        if (particulas != null) particulas.Play();

        for (float t = 0f; t < duracionTapa; t += Time.deltaTime)
        {
            float avance = Mathf.SmoothStep(0f, 1f, t / duracionTapa);
            tapa.localRotation = Quaternion.Euler(anguloAbierta * avance, 0f, 0f);
            luz.intensity = intensidadLuz * avance;
            yield return null;
        }
        MostrarAbierto();

        artefactoVisual.gameObject.SetActive(true);
        Vector3 inicio = artefactoVisual.localPosition;
        Vector3 escala = artefactoVisual.localScale;
        for (float t = 0f; t < duracionArtefacto; t += Time.deltaTime)
        {
            float avance = t / duracionArtefacto;
            artefactoVisual.localPosition = inicio + Vector3.up * alturaArtefacto * Mathf.SmoothStep(0f, 1f, avance);
            artefactoVisual.Rotate(0f, 180f * Time.deltaTime, 0f, Space.World);
            artefactoVisual.localScale = escala * Mathf.Clamp01((1f - avance) * 4f);
            yield return null;
        }
        artefactoVisual.gameObject.SetActive(false);
    }

    // Deja la tapa abierta y la luz encendida
    private void MostrarAbierto()
    {
        tapa.localRotation = Quaternion.Euler(anguloAbierta, 0f, 0f);
        luz.enabled = true;
        luz.intensity = intensidadLuz;
    }
}
