// Textos de la historia: escucha lo que pasa en la partida (inicio, plazos, cobro final, muerte y primera visita a la tienda) y lanza sus mensajes. Se editan en el Inspector.
using System.Collections;
using UnityEngine;

public class MensajesHistoria : MonoBehaviour
{
    [Header("Al empezar ({importe} = lo que cuesta el plazo actual)")]
    public float esperaInicial = 2f;
    public MensajeTexto[] bienvenida;

    [Header("Al pagar cada plazo (el primero es el del plazo 1)")]
    public MensajeTexto[] plazosPagados;

    [Header("Cobro final ({importe} = el importe final)")]
    public MensajeTexto[] cobroFinal;

    [Header("Al morir (se elige uno al azar)")]
    public MensajeTexto[] alMorir;

    [Header("Primera vez que abres la tienda")]
    public CuboCompra tienda;
    public MensajeTexto[] primeraTienda;

    private bool tiendaVista = false;

    // Empieza a escuchar los plazos y la muerte del jugador local
    void OnEnable()
    {
        GestorPlazos.AlCambiarCapitulo += AlPagarPlazo;
        GestorPlazos.AlLlegarCobroFinal += AlCobroFinal;
        MuerteJugador.AlMorirJugador += AlMorir;
    }

    // Deja de escuchar al salir de la escena
    void OnDisable()
    {
        GestorPlazos.AlCambiarCapitulo -= AlPagarPlazo;
        GestorPlazos.AlLlegarCobroFinal -= AlCobroFinal;
        MuerteJugador.AlMorirJugador -= AlMorir;
    }

    // Da la bienvenida un momento después de empezar la partida
    IEnumerator Start()
    {
        if (tienda == null) tienda = FindFirstObjectByType<CuboCompra>();

        yield return new WaitForSecondsRealtime(esperaInicial);
        MostrarTodos(bienvenida);
    }

    // Detecta la primera vez que se abre el panel de compra en este ordenador
    void Update()
    {
        if (tiendaVista || tienda == null || tienda.panelComprar == null) return;
        if (!tienda.panelComprar.activeInHierarchy) return;

        tiendaVista = true;
        MostrarTodos(primeraTienda);
    }

    // Enseña el mensaje del plazo que se acaba de pagar
    private void AlPagarPlazo(int capitulo)
    {
        int plazo = capitulo - 2;
        if (plazosPagados != null && plazo >= 0 && plazo < plazosPagados.Length) Lanzar(plazosPagados[plazo], false);
    }

    // Enseña las exigencias del cobro final
    private void AlCobroFinal()
    {
        MostrarTodos(cobroFinal);
    }

    // Enseña ya mismo una frase de muerte al azar
    private void AlMorir()
    {
        if (alMorir != null && alMorir.Length > 0) Lanzar(alMorir[Random.Range(0, alMorir.Length)], true);
    }

    // Pone en cola una lista entera de mensajes
    private void MostrarTodos(MensajeTexto[] mensajes)
    {
        if (mensajes == null) return;
        foreach (MensajeTexto mensaje in mensajes) Lanzar(mensaje, false);
    }

    // Cambia {importe} por el importe del plazo actual y manda el mensaje
    private void Lanzar(MensajeTexto mensaje, bool urgente)
    {
        int importe = GestorPlazos.Instancia != null ? GestorPlazos.Instancia.ObtenerImportePlazoActual() : 0;
        GestorMensajes.Mostrar(mensaje.quien, mensaje.texto.Replace("{importe}", importe.ToString()), urgente);
    }
}
