// Hace aparecer un objeto cuando la partida llega al capítulo necesario (lo contrario de BarreraZona). Va en un padre siempre activo, no en el objeto que aparece, y funciona igual en los dos jugadores porque el capítulo ya se sincroniza.
using UnityEngine;

public class AparecerPorCapitulo : MonoBehaviour
{
    [Header("Aparición")]
    [Tooltip("Objeto hijo que está apagado hasta llegar al capítulo")]
    public GameObject objeto;
    public int capituloNecesario = 2;

    [Header("Aviso al aparecer")]
    public MensajeTexto mensaje = new MensajeTexto("Comerciante", "Ha abierto un puesto avanzado junto a la cueva.");
    [Tooltip("Si aparece antes de estos segundos no avisa: es alguien que entra en una partida ya avanzada")]
    public float esperaAviso = 3f;

    private float momentoInicio;

    // Empieza a escuchar los cambios de capítulo
    void OnEnable()
    {
        GestorPlazos.AlCambiarCapitulo += AlCambiarCapitulo;
    }

    // Deja de escuchar los cambios de capítulo
    void OnDisable()
    {
        GestorPlazos.AlCambiarCapitulo -= AlCambiarCapitulo;
    }

    // Comprueba al empezar si el objeto ya debe estar visible, sin avisar
    void Start()
    {
        momentoInicio = Time.time;
        if (objeto != null) objeto.SetActive(GestorPlazos.CapituloEnCurso() >= capituloNecesario);
    }

    // Activa el objeto al llegar al capítulo y avisa solo la primera vez
    private void AlCambiarCapitulo(int capitulo)
    {
        if (objeto == null || objeto.activeSelf || capitulo < capituloNecesario) return;

        objeto.SetActive(true);
        if (momentoInicio > 0f && Time.time - momentoInicio >= esperaAviso) mensaje.Mostrar();
    }
}
