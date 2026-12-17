// Efecto visual local: enciende una luz con fuerza al aparecer y la apaga rápidamente (destello de una explosión).
using UnityEngine;

[RequireComponent(typeof(Light))]
public class LuzExplosion : MonoBehaviour
{
    public float duracion = 0.3f;
    public float multiplicadorInicial = 1f;

    private Light luz;
    private float intensidadBase;
    private float tiempo;

    // Guarda la intensidad configurada en el Inspector como intensidad máxima
    private void Awake()
    {
        luz = GetComponent<Light>();
        intensidadBase = luz.intensity * multiplicadorInicial;
    }

    // Baja la intensidad con una curva rápida y apaga la luz al terminar
    private void Update()
    {
        tiempo += Time.deltaTime;
        float t = Mathf.Clamp01(tiempo / duracion);
        float caida = (1f - t) * (1f - t);

        luz.intensity = intensidadBase * caida;
        if (t >= 1f) luz.enabled = false;
    }
}
