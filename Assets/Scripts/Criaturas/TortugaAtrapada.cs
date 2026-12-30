// Tortuga atrapada en plástico: al liberarla con E, el host premia solo a quien la rescató, el plástico desaparece y la tortuga se va nadando. Una vez por partida.
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class TortugaAtrapada : NetworkBehaviour, IInteractuable
{
    [Header("Referencias")]
    public Transform visual;
    public GameObject plastico;

    [Header("Rescate")]
    public int recompensa = 300;
    public string textoAviso = "Pulsa <b>E</b> para liberar";
    public MensajeTexto mensajeGracias = new MensajeTexto("Tortuga", "¡Gracias!");

    [Header("Huida (la mueve el host)")]
    public Vector3 direccionHuida = new Vector3(1f, 0.35f, 0f);
    public float velocidadHuida = 4f;
    public float aceleracion = 1.5f;
    public float velocidadGiro = 60f;
    public float duracionHuida = 9f;

    [Header("Animación")]
    public float anguloForcejeo = 6f;
    public float velocidadForcejeo = 3f;

    private readonly NetworkVariable<bool> rescatadaRed = new NetworkVariable<bool>(false);
    private bool rescatada = false;

    // Texto que ve el jugador al mirarla
    public string TextoAviso { get { return textoAviso; } }

    // Al aparecer en red escucha el rescate, y si ya la habían liberado lo muestra
    public override void OnNetworkSpawn()
    {
        rescatadaRed.OnValueChanged += AlCambiarRescatada;
        if (rescatadaRed.Value) MostrarRescate();
    }

    // Al retirarse de la red desaparece en todas las pantallas
    public override void OnNetworkDespawn()
    {
        rescatadaRed.OnValueChanged -= AlCambiarRescatada;
        if (rescatada) Ocultar();
    }

    // Solo se puede liberar una vez
    public bool PuedeInteractuar()
    {
        return !rescatada;
    }

    // El jugador local la libera: en red se lo pide al host
    public void Interactuar(InteracciónAgarrar jugador)
    {
        if (rescatada) return;

        if (IsSpawned)
        {
            PedirRescateRpc();
            return;
        }

        MostrarRescate();
        RecompensaLocal.Dar(recompensa);
        mensajeGracias.Mostrar();
        StartCoroutine(Huir());
    }

    // El host acepta solo la primera petición, premia a quien la hizo y empieza la huida
    [Rpc(SendTo.Server)]
    private void PedirRescateRpc(RpcParams parametros = default)
    {
        if (rescatadaRed.Value) return;
        rescatadaRed.Value = true;

        RecompensaRpc(RpcTarget.Single(parametros.Receive.SenderClientId, RpcTargetUse.Temp));
        GraciasRpc();
        StartCoroutine(Huir());
    }

    // Solo el jugador que la liberó cobra la recompensa
    [Rpc(SendTo.SpecifiedInParams)]
    private void RecompensaRpc(RpcParams parametros)
    {
        RecompensaLocal.Dar(recompensa);
    }

    // Los dos jugadores ven el agradecimiento
    [Rpc(SendTo.Everyone)]
    private void GraciasRpc()
    {
        mensajeGracias.Mostrar();
    }

    // Cuando el host la marca como rescatada, todos la ven libre
    private void AlCambiarRescatada(bool anterior, bool actual)
    {
        if (actual) MostrarRescate();
    }

    // Quita el plástico y los colliders para que nadie choque con ella al irse
    private void MostrarRescate()
    {
        rescatada = true;
        if (plastico != null) plastico.SetActive(false);
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    // Nada cada vez más rápido en la dirección de huida, encoge al final y se retira
    private IEnumerator Huir()
    {
        Quaternion giroFinal = Quaternion.LookRotation(direccionHuida.normalized);
        Vector3 escala = transform.localScale;
        float velocidad = 0f;

        for (float tiempo = 0f; tiempo < duracionHuida; tiempo += Time.deltaTime)
        {
            velocidad = Mathf.MoveTowards(velocidad, velocidadHuida, aceleracion * Time.deltaTime);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, giroFinal, velocidadGiro * Time.deltaTime);
            transform.position += transform.forward * velocidad * Time.deltaTime;
            transform.localScale = escala * Mathf.Clamp01((duracionHuida - tiempo) / 1.5f);
            yield return null;
        }

        if (IsSpawned) NetworkObject.Despawn(!NetworkObject.InScenePlaced);
        else Destroy(gameObject);
    }

    // Balancea el modelo en cada ordenador mientras forcejea o nada
    private void Update()
    {
        if (visual == null) return;

        float onda = Mathf.Sin(Time.time * velocidadForcejeo);
        float lado = Mathf.Cos(Time.time * velocidadForcejeo * 0.7f);
        visual.localRotation = Quaternion.Euler(onda * anguloForcejeo, 0f, lado * anguloForcejeo);
    }

    // Deja de verse y de chocar
    private void Ocultar()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    // Dibuja hacia dónde huirá
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, direccionHuida.normalized * velocidadHuida * duracionHuida);
    }
}
