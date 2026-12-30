// Efecto local: atenúa el sol mientras la cámara del jugador local está dentro del Volume de la cueva, porque su luz atraviesa la roca. Así la linterna hace falta.
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Volume))]
public class OscuridadCueva : MonoBehaviour
{
    [Header("Luces que se atenúan dentro")]
    public Light[] luces;
    [Range(0.0001f, 1f)] public float luzDentro = 0.02f;

    private Volume volumen;
    private Collider[] cajas;
    private InteracciónAgarrar jugador;
    private float[] intensidades;

    // Guarda la intensidad normal de cada luz
    void Awake()
    {
        volumen = GetComponent<Volume>();
        cajas = GetComponents<Collider>();

        intensidades = new float[luces.Length];
        for (int i = 0; i < luces.Length; i++)
            if (luces[i] != null) intensidades[i] = luces[i].intensity;
    }

    // Atenúa las luces con la misma transición que el Volume (su Blend Distance)
    void Update()
    {
        if (jugador == null) jugador = JugadorLocal.Agarrar();
        if (jugador == null || jugador.camara == null) return;

        Vector3 punto = jugador.camara.position;
        float distancia = float.MaxValue;
        foreach (Collider caja in cajas) distancia = Mathf.Min(distancia, Vector3.Distance(punto, caja.ClosestPoint(punto)));

        float dentro = 1f - Mathf.Clamp01(distancia / Mathf.Max(0.01f, volumen.blendDistance));
        AplicarLuz(Mathf.Pow(luzDentro, dentro));
    }

    // Devuelve las luces a su intensidad normal al apagarse el efecto
    void OnDisable()
    {
        AplicarLuz(1f);
    }

    // Multiplica la intensidad normal de cada luz
    private void AplicarLuz(float factor)
    {
        for (int i = 0; i < luces.Length; i++)
            if (luces[i] != null) luces[i].intensity = intensidades[i] * factor;
    }
}
