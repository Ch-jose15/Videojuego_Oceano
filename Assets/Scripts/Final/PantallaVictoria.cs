// Victoria: tras la derrota de la jefa funde a negro, enseña el mensaje final y los créditos (editables en el Inspector) y vuelve al Lobby limpiando la partida. Cada ordenador va a su ritmo.
using System;
using System.Collections;
using System.Text;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PantallaVictoria : MonoBehaviour
{
    public static PantallaVictoria Instancia { get; private set; }

    [Serializable]
    public class LineaCredito
    {
        public string cargo;
        public string nombre;
    }

    [Header("Referencias")]
    public CanvasGroup grupo;
    public CanvasGroup grupoMensaje;
    public TextMeshProUGUI textoTitulo;
    public TextMeshProUGUI textoMensaje;
    public TextMeshProUGUI textoCreditos;
    public Button botonSaltar;

    [Header("Textos")]
    public string titulo = "¡LIBRE DE DEUDAS!";
    [TextArea(3, 8)] public string mensajeFinal = "";
    public string tituloCreditos = "DEEP TREASURE";
    public LineaCredito[] creditos;
    [TextArea(2, 4)] public string despedida = "Gracias por jugar";

    [Header("Tiempos (en segundos)")]
    public float duracionFundido = 2f;
    public float duracionMensaje = 7f;
    [Tooltip("Píxeles por segundo (la pantalla mide 1080 de alto)")]
    public float velocidadCreditos = 90f;

    [Header("Salida")]
    public KeyCode teclaSaltar = KeyCode.Space;
    public string escenaLobby = "Lobby";

    private bool enCurso;
    private bool saltar;

    // Se registra como la pantalla de victoria de esta escena y empieza oculta
    void Awake()
    {
        Instancia = this;
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        grupoMensaje.alpha = 0f;
        textoCreditos.gameObject.SetActive(false);
        botonSaltar.gameObject.SetActive(false);
        botonSaltar.onClick.AddListener(PedirSaltar);
    }

    // Deja de ser la pantalla activa al destruirse
    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // Empieza la victoria tras una espera para ver caer a la jefa; ya nadie puede morir
    public void Empezar(float espera)
    {
        if (enCurso) return;
        enCurso = true;

        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        VidaJugador vida = jugador != null ? jugador.GetComponent<VidaJugador>() : null;
        if (vida != null) vida.invulnerable = true;

        StartCoroutine(Secuencia(espera));
    }

    // Fundido, mensaje, créditos y vuelta al Lobby
    private IEnumerator Secuencia(float espera)
    {
        yield return new WaitForSecondsRealtime(espera);

        LevantarCaido();
        EstadoJuego.AbrirMenu();
        grupo.blocksRaycasts = true;
        grupo.interactable = true;
        yield return Fundir(grupo, 1f, duracionFundido);
        botonSaltar.gameObject.SetActive(true);

        textoTitulo.text = titulo;
        textoMensaje.text = mensajeFinal;
        yield return Fundir(grupoMensaje, 1f, 1f);
        yield return Esperar(duracionMensaje);
        yield return Fundir(grupoMensaje, 0f, 0.6f);

        yield return SubirCreditos();
        yield return VolverAlLobby();
    }

    // Si este jugador estaba caído deja de contar como tal, para que no salte el Game Over cuando su compañero salga de la partida
    private void LevantarCaido()
    {
        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        EstadoJugadorRed estado = jugador != null ? jugador.GetComponent<EstadoJugadorRed>() : null;
        if (estado != null && EstadoJugadorRed.JugadorCaido(estado)) estado.MarcarCaido(false);
    }

    // Permite saltar con la tecla y mantiene el ratón libre para poder pulsar el botón
    void Update()
    {
        if (!botonSaltar.gameObject.activeSelf) return;

        if (Input.GetKeyDown(teclaSaltar)) PedirSaltar();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Salta el mensaje y los créditos
    public void PedirSaltar()
    {
        saltar = true;
    }

    // Espera unos segundos, o nada si se salta
    private IEnumerator Esperar(float segundos)
    {
        for (float t = 0f; t < segundos && !saltar; t += Time.unscaledDeltaTime) yield return null;
    }

    // Los créditos entran por abajo y salen por arriba
    private IEnumerator SubirCreditos()
    {
        if (saltar) yield break;

        textoCreditos.text = TextoCreditos();
        textoCreditos.gameObject.SetActive(true);
        textoCreditos.ForceMeshUpdate();

        RectTransform rect = textoCreditos.rectTransform;
        float alto = textoCreditos.preferredHeight;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, alto);

        float limite = (((RectTransform)transform).rect.height + alto) * 0.5f;
        for (float y = -limite; y < limite && !saltar; y += velocidadCreditos * Time.unscaledDeltaTime)
        {
            rect.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
        textoCreditos.gameObject.SetActive(false);
    }

    // Junta los créditos del Inspector en un solo texto
    private string TextoCreditos()
    {
        StringBuilder texto = new StringBuilder("<size=170%><b>" + tituloCreditos + "</b></size>\n\n\n");
        foreach (LineaCredito linea in creditos)
            texto.Append("<size=70%><color=#8FD8E8>" + linea.cargo + "</color></size>\n" + linea.nombre + "\n\n");
        texto.Append("\n\n" + despedida);
        return texto.ToString();
    }

    // Cambia la opacidad poco a poco, aunque el juego esté en pausa
    private IEnumerator Fundir(CanvasGroup destino, float opacidad, float duracion)
    {
        while (!Mathf.Approximately(destino.alpha, opacidad))
        {
            destino.alpha = Mathf.MoveTowards(destino.alpha, opacidad, Time.unscaledDeltaTime / duracion);
            yield return null;
        }
    }

    // Cierra la red, pone a cero el dinero y el estado y carga el Lobby. Es la misma limpieza que FinPartida, pero sin su Game Over y yendo siempre al Lobby aunque el host ya se haya ido
    private IEnumerator VolverAlLobby()
    {
        botonSaltar.gameObject.SetActive(false);
        DontDestroyOnLoad(gameObject);

        NetworkManager red = NetworkManager.Singleton;
        if (red != null)
        {
            red.Shutdown();
            while (red != null && red.ShutdownInProgress) yield return null;
            if (red != null) Destroy(red.gameObject);
            yield return null;
        }

        Dinero.Reiniciar();
        EstadoJuego.Reiniciar();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        yield return SceneManager.LoadSceneAsync(escenaLobby);
        yield return Fundir(grupo, 0f, 0.6f);
        Destroy(gameObject);
    }

    // Olvida la pantalla anterior cada vez que se pulsa Play en el editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Instancia = null;
    }
}
