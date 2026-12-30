// Zona invisible del mapa con nombre: UIZona pregunta en cuál está el jugador local para enseñarlo. Si se solapan, gana la de mayor prioridad.
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZonaNombre : MonoBehaviour
{
    public string nombreZona = "Zona";
    public int prioridad = 0;
    public Color colorGizmo = new Color(0.2f, 0.8f, 1f, 0.6f);

    private static readonly List<ZonaNombre> zonas = new List<ZonaNombre>();

    private BoxCollider caja;

    // Prepara la caja como trigger para que no estorbe a nadie
    void Awake()
    {
        caja = GetComponent<BoxCollider>();
        caja.isTrigger = true;
    }

    // Se apunta en la lista de zonas activas
    void OnEnable()
    {
        zonas.Add(this);
    }

    // Se borra de la lista de zonas activas
    void OnDisable()
    {
        zonas.Remove(this);
    }

    // Devuelve la zona de mayor prioridad que contiene un punto, o null si no hay ninguna
    public static ZonaNombre ZonaEn(Vector3 punto)
    {
        ZonaNombre mejor = null;
        foreach (ZonaNombre zona in zonas)
        {
            if (mejor != null && zona.prioridad <= mejor.prioridad) continue;
            if (zona.Contiene(punto)) mejor = zona;
        }
        return mejor;
    }

    // Indica si un punto está dentro de la caja, aunque esté girada
    private bool Contiene(Vector3 punto)
    {
        Vector3 local = transform.InverseTransformPoint(punto) - caja.center;
        Vector3 mitad = caja.size * 0.5f;
        return Mathf.Abs(local.x) <= mitad.x && Mathf.Abs(local.y) <= mitad.y && Mathf.Abs(local.z) <= mitad.z;
    }

    // Dibuja la zona en la vista Scene para poder ajustarla
    void OnDrawGizmos()
    {
        BoxCollider propia = GetComponent<BoxCollider>();
        if (propia == null) return;

        Gizmos.color = colorGizmo;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(propia.center, propia.size);
    }

    // Vacía la lista cada vez que se pulsa Play en el editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        zonas.Clear();
    }
}
