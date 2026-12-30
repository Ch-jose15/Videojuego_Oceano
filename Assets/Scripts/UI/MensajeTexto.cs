// Un mensaje editable desde el Inspector: quién habla (vacío = el entorno) y qué dice.
using System;
using UnityEngine;

[Serializable]
public class MensajeTexto
{
    public string quien = "";
    [TextArea(2, 5)] public string texto = "";

    // Crea un mensaje vacío (lo necesita el Inspector)
    public MensajeTexto() { }

    // Crea un mensaje con su autor y su texto
    public MensajeTexto(string quien, string texto)
    {
        this.quien = quien;
        this.texto = texto;
    }

    // Lo manda a la caja de mensajes de este ordenador; si es urgente, se cuela el primero
    public void Mostrar(bool urgente = false)
    {
        GestorMensajes.Mostrar(quien, texto, urgente);
    }
}
