// Barra de vida de la orca jefa en el HUD: aparece en cada ordenador solo mientras hay combate y baja con suavidad.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BarraVidaJefa : MonoBehaviour
{
    [Header("Referencias")]
    public CanvasGroup grupo;
    public Image relleno;
    [Tooltip("Barra clara de detrás, que baja con retraso para que se note el golpe")]
    public Image rellenoRetrasado;
    public TextMeshProUGUI textoNombre;

    [Header("Ajustes")]
    public Color[] colorPorFase = { new Color(0.85f, 0.2f, 0.2f), new Color(1f, 0.45f, 0.1f), new Color(1f, 0.1f, 0.35f) };
    public float velocidadRetraso = 0.25f;
    public float duracionFundido = 0.4f;

    private float retraso = 1f;

    // Empieza oculta
    void Awake()
    {
        grupo.alpha = 0f;
    }

    // Sigue la vida de la jefa mientras exista
    void Update()
    {
        OrcaJefaRed jefa = OrcaJefaRed.Instancia;
        bool visible = jefa != null && jefa.IsSpawned && !jefa.Derrotada;

        if (visible && grupo.alpha <= 0f) retraso = 1f;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, visible ? 1f : 0f, Time.deltaTime / duracionFundido);
        if (jefa == null) return;

        Rellenar(relleno, jefa.ProporcionVida);
        relleno.color = colorPorFase[Mathf.Clamp(jefa.Fase, 0, colorPorFase.Length - 1)];
        retraso = Mathf.MoveTowards(retraso, jefa.ProporcionVida, velocidadRetraso * Time.deltaTime);
        Rellenar(rellenoRetrasado, retraso);
        textoNombre.text = jefa.nombre;
    }

    // Estira una barra (con el pivote a la izquierda) según la proporción
    private static void Rellenar(Image barra, float proporcion)
    {
        barra.rectTransform.localScale = new Vector3(proporcion, 1f, 1f);
    }
}
