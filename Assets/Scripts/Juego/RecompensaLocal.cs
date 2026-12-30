// Da dinero al jugador de este ordenador y enseña el texto "+X$" con la misma plantilla que usa la tienda al vender.
using UnityEngine;

public static class RecompensaLocal
{
    // Suma el dinero y hace aparecer el texto flotante
    public static void Dar(int cantidad)
    {
        if (cantidad <= 0) return;
        Dinero.Sumar(cantidad);

        CuboVenta tienda = Object.FindFirstObjectByType<CuboVenta>();
        if (tienda == null || tienda.plantillaTextoVenta == null) return;

        TextoFlotante copia = Object.Instantiate(tienda.plantillaTextoVenta, tienda.plantillaTextoVenta.transform.parent);
        copia.gameObject.SetActive(true);
        copia.Mostrar("+" + cantidad + "$");
    }
}
