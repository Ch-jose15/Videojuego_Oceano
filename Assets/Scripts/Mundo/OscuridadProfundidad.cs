// Efecto local: sube el peso de un Volume global cuanto más hondo está la cámara del jugador local, para que el fondo sea más oscuro y con más niebla.
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Volume))]
public class OscuridadProfundidad : MonoBehaviour
{
    [Header("Alturas (Y del mundo)")]
    public float alturaInicio = -112f;
    public float alturaFondo = -185f;

    [Header("Ajustes")]
    [Range(0f, 1f)] public float pesoMaximo = 1f;
    public float suavizado = 2f;
    [Tooltip("El peso cambia en saltos de 1/pasos: cada cambio obliga a HDRP a recalcular el cielo, y hacerlo en cada frame es muy caro")]
    public int pasos = 64;

    private Volume volumen;
    private InteracciónAgarrar jugador;
    private float peso;

    // Empieza sin oscurecer nada
    void Awake()
    {
        volumen = GetComponent<Volume>();
        volumen.weight = 0f;
    }

    // Acerca el peso del Volume al que toca por la altura de la cámara (también en modo espectador)
    void Update()
    {
        if (jugador == null) jugador = JugadorLocal.Agarrar();
        if (jugador == null || jugador.camara == null) return;

        float profundidad = Mathf.InverseLerp(alturaInicio, alturaFondo, jugador.camara.position.y);
        float destino = Mathf.SmoothStep(0f, 1f, profundidad) * pesoMaximo;
        peso = Mathf.Lerp(peso, destino, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

        float escalonado = Mathf.Round(peso * pasos) / Mathf.Max(1, pasos);
        if (!Mathf.Approximately(volumen.weight, escalonado)) volumen.weight = escalonado;
    }
}
