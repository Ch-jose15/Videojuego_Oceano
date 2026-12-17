// Efecto visual local: hace temblar un poco la cámara del jugador local si está cerca de una explosión, más fuerte cuanto más cerca.
using UnityEngine;

public class TemblorCamara : MonoBehaviour
{
    public float intensidadMaxima = 0.12f;
    public float distanciaMaxima = 15f;
    public float duracion = 0.3f;
    public float frecuencia = 30f;

    private Transform camara;
    private Vector3 desplazamientoAplicado;
    private float fuerza;
    private float tiempo;
    private float semilla;

    // Busca la cámara del jugador local y calcula la fuerza del temblor según la distancia
    private void Start()
    {
        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        if (jugador == null || EstadoJugadorRed.JugadorCaido(jugador)) { enabled = false; return; }

        Camera cam = jugador.GetComponentInChildren<Camera>();
        if (cam == null) { enabled = false; return; }

        float distancia = Vector3.Distance(transform.position, cam.transform.position);
        fuerza = intensidadMaxima * Mathf.Clamp01(1f - distancia / distanciaMaxima);
        if (fuerza <= 0.001f) { enabled = false; return; }

        camara = cam.transform;
        semilla = Random.value * 100f;
    }

    // Mueve la cámara con ruido que se va apagando y quita el desplazamiento del frame anterior
    private void LateUpdate()
    {
        if (camara == null) { enabled = false; return; }

        camara.localPosition -= desplazamientoAplicado;
        desplazamientoAplicado = Vector3.zero;

        tiempo += Time.deltaTime;
        if (tiempo >= duracion) { enabled = false; return; }

        float caida = 1f - tiempo / duracion;
        float t = tiempo * frecuencia;
        Vector3 ruido = new Vector3(
            Mathf.PerlinNoise(semilla, t) - 0.5f,
            Mathf.PerlinNoise(semilla + 10f, t) - 0.5f,
            0f) * 2f;

        desplazamientoAplicado = ruido * fuerza * caida;
        camara.localPosition += desplazamientoAplicado;
    }

    // Deja la cámara en su sitio si el efecto se apaga o se destruye a mitad de temblor
    private void OnDisable()
    {
        if (camara != null) camara.localPosition -= desplazamientoAplicado;
        desplazamientoAplicado = Vector3.zero;
    }
}
