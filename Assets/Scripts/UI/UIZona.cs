// Enseña en grande el nombre de la zona en la que entra el jugador local, con fundido de entrada y salida.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UIZona : MonoBehaviour
{
    [Header("Referencias")]
    public CanvasGroup grupo;
    public TextMeshProUGUI textoZona;

    [Header("Tiempos (en segundos)")]
    public float duracionFundido = 0.6f;
    public float duracionVisible = 1.6f;
    public float esperaParaRepetir = 30f;
    public float intervaloComprobar = 0.2f;

    private readonly Dictionary<string, float> ultimaSalida = new Dictionary<string, float>();
    private InteracciónAgarrar jugador;
    private string zonaActual = "";
    private float proximaComprobacion = 0f;
    private float tiempoMostrando = -1f;

    // Empieza sin enseñar nada
    void Awake()
    {
        if (grupo != null) grupo.alpha = 0f;
    }

    // Mira cada poco en qué zona está el jugador y anima el rótulo
    void Update()
    {
        if (Time.unscaledTime >= proximaComprobacion)
        {
            proximaComprobacion = Time.unscaledTime + intervaloComprobar;
            ComprobarZona();
        }

        Animar();
    }

    // Busca la zona del jugador local y, si ha cambiado, enseña su nombre
    private void ComprobarZona()
    {
        if (jugador == null) jugador = JugadorLocal.Agarrar();
        if (jugador == null || EstadoJuego.JugadorMuerto) return;

        ZonaNombre zona = ZonaNombre.ZonaEn(jugador.transform.position);
        string nombre = zona != null ? zona.nombreZona : "";

        if (zonaActual != "") ultimaSalida[zonaActual] = Time.unscaledTime;
        if (nombre == zonaActual) return;

        zonaActual = nombre;
        if (nombre == "") return;

        float salida;
        if (ultimaSalida.TryGetValue(nombre, out salida) && Time.unscaledTime - salida < esperaParaRepetir) return;

        if (textoZona != null) textoZona.text = nombre;
        tiempoMostrando = 0f;
    }

    // Funde el rótulo: aparece, se queda un momento y se va
    private void Animar()
    {
        if (tiempoMostrando < 0f || grupo == null) return;

        tiempoMostrando += Time.unscaledDeltaTime;
        float total = duracionFundido * 2f + duracionVisible;

        float entrada = Mathf.Clamp01(tiempoMostrando / duracionFundido);
        float salida = Mathf.Clamp01((total - tiempoMostrando) / duracionFundido);
        grupo.alpha = Mathf.Min(entrada, salida);

        if (tiempoMostrando >= total) tiempoMostrando = -1f;
    }
}
