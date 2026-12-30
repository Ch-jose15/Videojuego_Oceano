// Efecto local: baja la luz del sol mientras la cámara está dentro del Volume de la guarida. Fuera no toca nada, para no pelearse con OscuridadCueva, que usa las mismas luces.
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Volume))]
public class AmbienteGuarida : MonoBehaviour
{
    [Header("Luces que se atenúan dentro")]
    public Light[] luces;
    [Range(0.0001f, 1f)] public float luzDentro = 0.05f;

    private Volume volumen;
    private Collider[] cajas;
    private InteracciónAgarrar jugador;
    private float[] intensidades;
    private bool aplicado;

    // Guarda la intensidad normal de cada luz
    void Awake()
    {
        volumen = GetComponent<Volume>();
        cajas = GetComponents<Collider>();
        intensidades = new float[luces.Length];
        for (int i = 0; i < luces.Length; i++) intensidades[i] = luces[i].intensity;
    }

    // Atenúa con la misma transición que el Volume y, al salir, devuelve la luz una sola vez
    void LateUpdate()
    {
        if (jugador == null) jugador = JugadorLocal.Agarrar();
        if (jugador == null || jugador.camara == null) return;

        Vector3 punto = jugador.camara.position;
        float distancia = float.MaxValue;
        foreach (Collider caja in cajas) distancia = Mathf.Min(distancia, Vector3.Distance(punto, caja.ClosestPoint(punto)));

        float dentro = 1f - Mathf.Clamp01(distancia / Mathf.Max(0.01f, volumen.blendDistance));
        if (dentro <= 0f && !aplicado) return;

        aplicado = dentro > 0f;
        AplicarLuz(Mathf.Pow(luzDentro, dentro));
    }

    // Devuelve la luz normal si se apaga el efecto
    void OnDisable()
    {
        if (aplicado) AplicarLuz(1f);
        aplicado = false;
    }

    // Multiplica la intensidad normal de cada luz
    private void AplicarLuz(float factor)
    {
        for (int i = 0; i < luces.Length; i++)
            if (luces[i] != null) luces[i].intensity = intensidades[i] * factor;
    }
}
