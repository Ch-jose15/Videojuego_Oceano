// Efecto visual local: hace latir la emisión de los materiales de un objeto (por ejemplo, el barril rojo para avisar de peligro).
using UnityEngine;

public class BrilloPulsante : MonoBehaviour
{
    public string propiedadEmision = "_Emissive_Color";
    public Color colorMinimo = new Color(0.3f, 0.02f, 0f);
    public Color colorMaximo = new Color(1.5f, 0.1f, 0f);
    public float velocidad = 2.5f;

    private Renderer[] renderers;
    private MaterialPropertyBlock bloque;
    private int idPropiedad;
    private float desfase;

    // Busca los renderers del objeto y prepara el bloque de propiedades
    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        idPropiedad = Shader.PropertyToID(propiedadEmision);
        desfase = Random.value * 10f;
    }

    // Cambia la emisión con una onda suave para que el brillo lata
    private void Update()
    {
        float t = (Mathf.Sin((Time.time + desfase) * velocidad) + 1f) * 0.5f;
        Color color = Color.Lerp(colorMinimo, colorMaximo, t * t);

        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled) continue;
            r.GetPropertyBlock(bloque);
            bloque.SetColor(idPropiedad, color);
            r.SetPropertyBlock(bloque);
        }
    }
}
