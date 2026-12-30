// Caja de mensajes local: enseña en orden los mensajes que le llegan, letra a letra, y los cierra solos o con una tecla, sin pausar el juego.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GestorMensajes : MonoBehaviour
{
    public static GestorMensajes Instancia { get; private set; }

    [Header("Referencias")]
    public CanvasGroup grupo;
    public RectTransform caja;
    public GameObject cajaNombre;
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoMensaje;
    public TextMeshProUGUI textoTecla;

    [Header("Tiempos (en segundos)")]
    public float letrasPorSegundo = 45f;
    public float esperaMinima = 2.5f;
    public float esperaPorLetra = 0.04f;
    public float duracionFundido = 0.2f;

    [Header("Control")]
    public KeyCode teclaCerrar = KeyCode.Return;

    [Header("Altura de la caja")]
    public GameObject panelInventario;
    public float alturaNormal = 20f;
    public float alturaElevada = 225f;

    private readonly List<MensajeTexto> cola = new List<MensajeTexto>();
    private MensajeTexto actual;
    private float letrasVisibles;
    private float tiempoCompleto;
    private int totalLetras;

    // Se registra como la caja de mensajes de este ordenador y empieza oculta
    void Awake()
    {
        Instancia = this;
        if (grupo != null) grupo.alpha = 0f;
        if (textoTecla != null) textoTecla.text = NombreTecla();
    }

    // Deja de ser la caja activa al cambiar de escena
    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // Pone un mensaje en la cola; si es urgente se enseña ya y el que hubiera en pantalla se repite después
    public static void Mostrar(string quien, string texto, bool urgente = false)
    {
        if (Instancia == null || string.IsNullOrEmpty(texto)) return;

        MensajeTexto nuevo = new MensajeTexto(quien, texto);
        if (urgente) Instancia.Colar(nuevo);
        else Instancia.cola.Add(nuevo);
    }

    // Mete un mensaje el primero y devuelve el actual a la cola justo detrás
    private void Colar(MensajeTexto nuevo)
    {
        if (actual != null) cola.Insert(0, actual);
        cola.Insert(0, nuevo);
        actual = null;
    }

    // Avanza las letras, los cierres y el fundido aunque el juego esté en pausa
    void Update()
    {
        ColocarCaja();

        if (actual == null && cola.Count > 0) Empezar();

        float destino = actual != null ? 1f : 0f;
        if (grupo != null) grupo.alpha = Mathf.MoveTowards(grupo.alpha, destino, Time.unscaledDeltaTime / Mathf.Max(0.01f, duracionFundido));

        if (actual == null) return;

        if (Input.GetKeyDown(teclaCerrar))
        {
            actual = null;
            return;
        }

        if (letrasVisibles < totalLetras)
        {
            letrasVisibles += letrasPorSegundo * Time.unscaledDeltaTime;
            textoMensaje.maxVisibleCharacters = Mathf.Min(totalLetras, Mathf.FloorToInt(letrasVisibles));
            return;
        }

        tiempoCompleto += Time.unscaledDeltaTime;
        if (tiempoCompleto >= esperaMinima + totalLetras * esperaPorLetra) actual = null;
    }

    // Saca el siguiente mensaje de la cola y lo prepara sin letras visibles
    private void Empezar()
    {
        actual = cola[0];
        cola.RemoveAt(0);

        bool hayNombre = !string.IsNullOrEmpty(actual.quien);
        if (cajaNombre != null) cajaNombre.SetActive(hayNombre);
        if (textoNombre != null) textoNombre.text = actual.quien;

        textoMensaje.text = actual.texto;
        textoMensaje.maxVisibleCharacters = 0;
        textoMensaje.ForceMeshUpdate();
        totalLetras = textoMensaje.textInfo.characterCount;
        letrasVisibles = 0f;
        tiempoCompleto = 0f;
    }

    // Sube la caja cuando abajo están el inventario o el aviso de espectador
    private void ColocarCaja()
    {
        if (caja == null) return;

        bool ocupado = EstadoJuego.JugadorMuerto || (panelInventario != null && panelInventario.activeInHierarchy);
        caja.anchoredPosition = new Vector2(caja.anchoredPosition.x, ocupado ? alturaElevada : alturaNormal);
    }

    // Devuelve el nombre de la tecla de cerrar para enseñarlo en la caja
    private string NombreTecla()
    {
        return teclaCerrar == KeyCode.Return ? "Enter" : teclaCerrar.ToString();
    }

    // Olvida la caja anterior cada vez que se pulsa Play en el editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Instancia = null;
    }
}
