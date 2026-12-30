namespace Api.Common;

/// <summary>The five phases of a turn. Code compares the English names; players read <see cref="Name"/>.</summary>
public static class Phases
{
    public static readonly IReadOnlyList<string> All = ["Command", "Movement", "Shooting", "Charge", "Fight"];

    public static string Name(string phase) => phase switch
    {
        "Command" => T("Command", "Mando"),
        "Movement" => T("Movement", "Movimiento"),
        "Shooting" => T("Shooting", "Disparo"),
        "Charge" => T("Charge", "Carga"),
        "Fight" => T("Fight", "Combate"),
        _ => phase,
    };
}
