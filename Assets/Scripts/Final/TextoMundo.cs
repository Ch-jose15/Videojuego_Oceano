// Texto que aparece en un punto del mundo, mira a la cámara, sube y se desvanece (daño del artefacto, "¡Inmune!"…). Es solo local.
using TMPro;
using UnityEngine;

public class TextoMundo : MonoBehaviour
{
    private const float Duracion = 1.1f;
    private const float Subida = 2.5f;

    private TextMeshPro texto;
    private float tiempo;

    // Crea un texto nuevo en un punto del mundo
    public static void Crear(string contenido, Vector3 punto, Color color, float tamaño)
    {
        GameObject objeto = new GameObject("TextoMundo");
        objeto.transform.position = punto;
        TextMeshPro nuevo = objeto.AddComponent<TextMeshPro>();
        nuevo.text = contenido;
        nuevo.color = color;
        nuevo.fontSize = tamaño;
        nuevo.fontStyle = FontStyles.Bold;
        nuevo.alignment = TextAlignmentOptions.Center;
        objeto.AddComponent<TextoMundo>().texto = nuevo;
    }

    // Sube, se gira hacia la cámara, crece con la distancia para poder leerse y se desvanece
    void LateUpdate()
    {
        tiempo += Time.deltaTime;
        if (tiempo >= Duracion)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += Vector3.up * Subida * Time.deltaTime / Duracion;
        texto.alpha = Mathf.Clamp01((Duracion - tiempo) / 0.4f);

        Camera camara = Camera.main;
        if (camara == null) return;
        transform.rotation = camara.transform.rotation;
        transform.localScale = Vector3.one * Mathf.Max(1f, Vector3.Distance(camara.transform.position, transform.position) / 14f);
    }
}
