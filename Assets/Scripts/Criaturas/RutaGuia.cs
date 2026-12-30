// Ruta de puntos en 3D para una criatura guía: sus hijos, en orden, son los waypoints. Se dibuja en la vista Scene para poder moverlos.
using UnityEngine;

public class RutaGuia : MonoBehaviour
{
    public Color colorGizmo = new Color(1f, 0.4f, 0.9f);
    public float radioGizmo = 1.2f;

    // Devuelve cuántos puntos tiene la ruta
    public int Cantidad()
    {
        return transform.childCount;
    }

    // Devuelve la posición de un punto de la ruta
    public Vector3 Punto(int indice)
    {
        return transform.GetChild(indice).position;
    }

    // Dibuja los puntos y las líneas que los unen
    void OnDrawGizmos()
    {
        Gizmos.color = colorGizmo;
        for (int i = 0; i < transform.childCount; i++)
        {
            Gizmos.DrawWireSphere(Punto(i), radioGizmo);
            if (i > 0) Gizmos.DrawLine(Punto(i - 1), Punto(i));
        }
    }
}
