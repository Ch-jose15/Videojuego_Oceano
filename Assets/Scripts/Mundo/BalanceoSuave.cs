// Mece suavemente un modelo decorativo como si flotara en el agua. Es solo visual y local, no usa la red.
using UnityEngine;

public class BalanceoSuave : MonoBehaviour
{
    [Header("Subir y bajar")]
    public float altura = 0.15f;
    public float velocidad = 0.8f;

    [Header("Inclinación (grados)")]
    public float inclinacion = 3f;
    public float giro = 4f;

    [Header("Desfase")]
    public float desfase = 0f;

    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;

    // Guarda la postura de partida del modelo
    void Start()
    {
        posicionInicial = transform.localPosition;
        rotacionInicial = transform.localRotation;
    }

    // Aplica el vaivén alrededor de la postura de partida
    void Update()
    {
        float t = Time.time * velocidad + desfase;
        transform.localPosition = posicionInicial + Vector3.up * Mathf.Sin(t) * altura;

        Quaternion vaiven = Quaternion.Euler(Mathf.Sin(t * 0.7f) * inclinacion, Mathf.Sin(t * 0.5f) * giro, Mathf.Cos(t * 0.6f) * inclinacion);
        transform.localRotation = vaiven * rotacionInicial;
    }
}
