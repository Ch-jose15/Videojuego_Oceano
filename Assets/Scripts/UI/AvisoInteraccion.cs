// Aviso local en pantalla: enseña el texto del objeto interactuable que mira el jugador (por ejemplo, "Pulsa E para liberar").
using TMPro;
using UnityEngine;

public class AvisoInteraccion : MonoBehaviour
{
    public TextMeshProUGUI textoAviso;

    private InteracciónAgarrar jugador;

    // Actualiza el aviso cada frame según lo que mira el jugador local
    void Update()
    {
        if (textoAviso == null) return;
        if (jugador == null) jugador = JugadorLocal.Agarrar();

        IInteractuable mirado = jugador != null && !EstadoJuego.ControlesBloqueados ? jugador.InteractuableMirado : null;
        bool visible = mirado != null;

        if (visible) textoAviso.text = mirado.TextoAviso;
        if (textoAviso.enabled != visible) textoAviso.enabled = visible;
    }
}
