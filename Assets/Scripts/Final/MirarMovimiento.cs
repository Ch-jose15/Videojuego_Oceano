// Gira el modelo hacia donde se mueve el objeto (para los secuaces con forma de pez). Es local: cada ordenador lo calcula con lo que ve.
using UnityEngine;

public class MirarMovimiento : MonoBehaviour
{
    public Transform modelo;
    public float suavizado = 6f;

    private Vector3 anterior;

    // Guarda la posición inicial
    void OnEnable()
    {
        anterior = transform.position;
    }

    // Orienta el modelo según lo que se ha movido desde el frame anterior
    void LateUpdate()
    {
        Vector3 movimiento = transform.position - anterior;
        anterior = transform.position;
        if (movimiento.sqrMagnitude < 0.000001f) return;
        modelo.rotation = Quaternion.Slerp(modelo.rotation, Quaternion.LookRotation(movimiento), 1f - Mathf.Exp(-suavizado * Time.deltaTime));
    }
}
