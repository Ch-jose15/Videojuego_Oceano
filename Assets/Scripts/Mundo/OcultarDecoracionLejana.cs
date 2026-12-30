// Deja de dibujar la decoración que está tan lejos que apenas se vería. Es local y solo afecta al dibujado: las colisiones siguen activas.
using System.Collections.Generic;
using UnityEngine;

public class OcultarDecoracionLejana : MonoBehaviour
{
    [Header("Qué se oculta")]
    public Transform[] raices;

    [Header("Distancia")]
    public float metrosPorTamaño = 45f;
    public float distanciaMinima = 90f;
    public float distanciaMaxima = 1000f;
    public float margen = 8f;

    [Header("Reparto del trabajo")]
    public int gruposPorFrame = 150;

    private class Grupo
    {
        public Vector3 centro;
        public float distancia;
        public Renderer[] renderers;
        public bool oculto;
    }

    private readonly List<Grupo> grupos = new List<Grupo>();
    private Transform camara;
    private int siguiente;

    // Prepara los grupos de decoración a partir de las raíces asignadas
    void Start()
    {
        if (raices == null) return;
        foreach (Transform raiz in raices)
        {
            if (raiz == null) continue;
            foreach (Transform hijo in raiz) CrearGrupo(hijo);
        }
    }

    // Guarda el centro de un grupo y la distancia a la que deja de dibujarse según su pieza más grande
    private void CrearGrupo(Transform hijo)
    {
        Renderer[] encontrados = hijo.GetComponentsInChildren<Renderer>();
        if (encontrados.Length == 0) return;

        Bounds volumen = encontrados[0].bounds;
        float tamaño = 0f;
        foreach (Renderer r in encontrados)
        {
            volumen.Encapsulate(r.bounds);
            tamaño = Mathf.Max(tamaño, r.bounds.size.magnitude);
        }

        Grupo grupo = new Grupo();
        grupo.centro = volumen.center;
        grupo.distancia = Mathf.Clamp(tamaño * metrosPorTamaño, distanciaMinima, distanciaMaxima) + volumen.extents.magnitude;
        grupo.renderers = encontrados;
        grupos.Add(grupo);
    }

    // Revisa unos cuantos grupos por frame para repartir el coste
    void Update()
    {
        if (camara == null)
        {
            if (Camera.main == null) return;
            camara = Camera.main.transform;
        }

        int revisiones = Mathf.Min(gruposPorFrame, grupos.Count);
        for (int i = 0; i < revisiones; i++)
        {
            siguiente = (siguiente + 1) % grupos.Count;
            Revisar(grupos[siguiente]);
        }
    }

    // Muestra u oculta un grupo, con un margen para que no parpadee en el límite
    private void Revisar(Grupo grupo)
    {
        float distancia = Vector3.Distance(camara.position, grupo.centro);
        bool ocultar = distancia > grupo.distancia + (grupo.oculto ? -margen : margen);
        if (ocultar != grupo.oculto) Dibujar(grupo, !ocultar);
    }

    // Activa o desactiva el dibujado de todas las piezas de un grupo
    private void Dibujar(Grupo grupo, bool visible)
    {
        grupo.oculto = !visible;
        foreach (Renderer r in grupo.renderers)
        {
            if (r != null) r.forceRenderingOff = !visible;
        }
    }

    // Vuelve a dibujar todo si se desactiva este componente
    void OnDisable()
    {
        foreach (Grupo grupo in grupos)
        {
            if (grupo.oculto) Dibujar(grupo, true);
        }
    }
}
