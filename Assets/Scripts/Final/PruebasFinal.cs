// Herramienta de pruebas del final: solo hace algo en el editor o en una Development Build. Teclas para llegar al cobro final, conseguir el artefacto, ir a la guarida y probar el disparo normal.
using Unity.Netcode.Components;
using UnityEngine;

public class PruebasFinal : MonoBehaviour
{
    [Header("Teclas")]
    public KeyCode teclaCobroFinal = KeyCode.F6;
    public KeyCode teclaArtefacto = KeyCode.F7;
    public KeyCode teclaTeletransporte = KeyCode.F8;
    [Tooltip("Cambia entre el artefacto y el disparo normal, para ver que la jefa es inmune")]
    public KeyCode teclaDisparoNormal = KeyCode.F9;

    [Header("Referencias")]
    public Transform entradaGuarida;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Mira las teclas de prueba
    void Update()
    {
        if (Input.GetKeyDown(teclaCobroFinal)) SaltarAlCobroFinal();
        if (Input.GetKeyDown(teclaArtefacto)) DarArtefacto();
        if (Input.GetKeyDown(teclaTeletransporte)) IrALaGuarida();
        if (Input.GetKeyDown(teclaDisparoNormal)) CambiarDisparo();
    }

    // Paga de golpe todos los plazos que faltan, para los dos jugadores
    public void SaltarAlCobroFinal()
    {
        GestorPlazos gestor = GestorPlazos.Instancia;
        if (gestor == null) return;

        GestorPlazosRed red = gestor.GetComponent<GestorPlazosRed>();
        int primero = gestor.capituloActual - 1;
        int aportado = gestor.aportadoActual;
        for (int i = primero; i < gestor.importesPlazos.Count; i++)
        {
            int falta = gestor.importesPlazos[i] - (i == primero ? aportado : 0);
            if (red != null && red.IsSpawned) red.EnviarAportacion(falta);
            else gestor.RegistrarAportacion(falta);
        }
    }

    // Da el artefacto al jugador de este ordenador
    public void DarArtefacto()
    {
        ArtefactoRed artefacto = ArtefactoLocal();
        if (artefacto != null) artefacto.PedirParaPruebasRpc(true);
    }

    // Lleva al jugador de este ordenador a la entrada de la guarida
    public void IrALaGuarida()
    {
        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        if (jugador == null || entradaGuarida == null) return;

        NetworkTransform transformRed = jugador.GetComponent<NetworkTransform>();
        if (transformRed != null && transformRed.IsSpawned) transformRed.Teleport(entradaGuarida.position, entradaGuarida.rotation, jugador.transform.localScale);
        else jugador.transform.SetPositionAndRotation(entradaGuarida.position, entradaGuarida.rotation);

        Rigidbody rb = jugador.GetComponent<Rigidbody>();
        if (rb == null || rb.isKinematic) return;
        rb.position = entradaGuarida.position;
        rb.rotation = entradaGuarida.rotation;
        rb.linearVelocity = Vector3.zero;
    }

    // Guarda el artefacto y desbloquea el disparo normal, o al revés
    public void CambiarDisparo()
    {
        ArtefactoRed artefacto = ArtefactoLocal();
        if (artefacto == null) return;
        artefacto.GetComponent<DisparoJugador>().Desbloquear();
        artefacto.PedirParaPruebasRpc(!artefacto.Tiene);
    }

    // Busca el artefacto del jugador de este ordenador
    private ArtefactoRed ArtefactoLocal()
    {
        InteracciónAgarrar jugador = JugadorLocal.Agarrar();
        return jugador != null ? jugador.GetComponent<ArtefactoRed>() : null;
    }
#endif
}
