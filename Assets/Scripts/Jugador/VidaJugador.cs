// Guarda la vida del jugador, la actualiza en su barra y permite recibir daño, curarse, rellenarse y subir el máximo; avisa cuando llega a cero.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class VidaJugador : MonoBehaviour
{
    [Header("Vida")]
    public float vidaMaxima = 100f;

    [Header("UI")]
    public Image rellenoBarraVida;
    public RectTransform barraVida;

    [Header("Estado")]
    public bool invulnerable = false;

    public event Action AlQuedarseSinVida;

    // Todos los jugadores que existen ahora mismo, para que los enemigos no tengan que buscarlos por la escena
    public static readonly List<VidaJugador> Todos = new List<VidaJugador>();

    private float vidaActual;
    private float vidaMaximaInicial;
    private float anchoInicialBarra;

    // Empieza con la vida llena y guarda los valores iniciales de la barra
    void Awake()
    {
        Todos.Add(this);

        vidaActual = vidaMaxima;
        ActualizarBarra();

        vidaMaximaInicial = vidaMaxima;
        if (barraVida != null) anchoInicialBarra = barraVida.sizeDelta.x;
    }

    // Se borra de la lista de jugadores al destruirse
    void OnDestroy()
    {
        Todos.Remove(this);
    }

    // Vacía la lista cada vez que se pulsa Play en el editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Todos.Clear();
    }

    // Resta vida al jugador, salvo si es invulnerable o ya está a cero, y avisa si llega a cero
    public void RecibirDaño(float cantidad)
    {
        if (cantidad <= 0f || invulnerable || vidaActual <= 0f) return;

        vidaActual = Mathf.Clamp(vidaActual - cantidad, 0f, vidaMaxima);
        ActualizarBarra();

        if (vidaActual <= 0f) AlQuedarseSinVida?.Invoke();
    }

    // Rellena la vida hasta el máximo actual
    public void RellenarVida()
    {
        vidaActual = vidaMaxima;
        ActualizarBarra();
    }

    // Suma vida al jugador sin pasar del máximo
    public void Curar(float cantidad)
    {
        if (cantidad <= 0f) return;

        vidaActual = Mathf.Clamp(vidaActual + cantidad, 0f, vidaMaxima);
        ActualizarBarra();
    }

    // Devuelve la vida actual del jugador
    public float ObtenerVida()
    {
        return vidaActual;
    }

    // Sube la vida máxima, cura hasta el nuevo máximo y ensancha la barra en proporción
    public void AumentarVidaMaxima(float cantidad)
    {
        if (cantidad <= 0f) return;

        vidaMaxima += cantidad;
        vidaActual = vidaMaxima;
        ActualizarBarra();

        if (barraVida != null)
        {
            float nuevoAncho = anchoInicialBarra * (vidaMaxima / vidaMaximaInicial);
            barraVida.sizeDelta = new Vector2(nuevoAncho, barraVida.sizeDelta.y);
        }
    }

    // Ajusta el relleno de la barra a la vida actual
    private void ActualizarBarra()
    {
        if (rellenoBarraVida != null) rellenoBarraVida.fillAmount = vidaActual / vidaMaxima;
    }

    /*========================================================================================*/

    public void ConectarBarra(Image relleno, RectTransform barra)
    {
        if (barra != barraVida)
        {
            barraVida = barra;
            if (barraVida != null)
            {
                anchoInicialBarra = barraVida.sizeDelta.x;
                float nuevoAncho = anchoInicialBarra * (vidaMaxima / vidaMaximaInicial);
                barraVida.sizeDelta = new Vector2(nuevoAncho, barraVida.sizeDelta.y);
            }
        }

        rellenoBarraVida = relleno;
        ActualizarBarra();
    }

    /*----------------------------------------------------------------------------*/

    public bool ReducirVidaMaxima(float cantidad)
    {
        if (cantidad <= 0f || vidaMaxima <= vidaMaximaInicial) return false;

        vidaMaxima = Mathf.Max(vidaMaximaInicial, vidaMaxima - cantidad);
        vidaActual = Mathf.Min(vidaActual, vidaMaxima);
        ActualizarBarra();

        if (barraVida != null)
        {
            float nuevoAncho = anchoInicialBarra * (vidaMaxima / vidaMaximaInicial);
            barraVida.sizeDelta = new Vector2(nuevoAncho, barraVida.sizeDelta.y);
        }
        return true;
    }
}
