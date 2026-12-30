// Algo del mundo con lo que el jugador puede interactuar mirándolo y pulsando E (InteracciónAgarrar lo detecta).
public interface IInteractuable
{
    // Texto que se enseña al mirarlo
    string TextoAviso { get; }

    // Indica si se puede usar ahora mismo
    bool PuedeInteractuar();

    // Lo usa el jugador local
    void Interactuar(InteracciónAgarrar jugador);
}
