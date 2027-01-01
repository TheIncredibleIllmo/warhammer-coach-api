using Api.Common;

namespace Api.Features.Stratagems;

/// <summary>
/// The stratagems every army has, in our own words. <paramref name="Level"/> is the coach's advice on when to
/// learn it: 1 first, 3 last. Turn, phase and source are English keys in every language: players read
/// <see cref="When"/>. The name stays as it is printed on the English cards.
/// </summary>
public sealed record Stratagem(string Id, string Name, int Cost, string Turn, string Phase, int Level, string Rule)
{
    public const string YourTurn = "Your turn";
    public const string TheirTurn = "Opponent's turn";
    public const string EitherTurn = "Either turn";
    public const string Core = "Core";
    public const string AnyPhase = "Any";

    public string TurnName => Turn switch
    {
        YourTurn => T("Your turn", "Tu turno"),
        TheirTurn => T("Opponent's turn", "Turno del rival"),
        _ => T("Either turn", "Cualquier turno"),
    };

    /// <summary>"Your turn, Shooting phase". A phase may also be two: "Shooting or Fight".</summary>
    public string When
    {
        get
        {
            var phase = string.Join(T(" or ", " o "), Phase.Split(" or ").Select(Phases.Name));
            return $"{TurnName}, {(Phase == AnyPhase ? T("any phase", "cualquier fase") : T($"{phase} phase", $"fase de {phase}"))}";
        }
    }

    public required string Does { get; init; }

    /// <summary>A moment on the table where this is the right one.</summary>
    public required string Moment { get; init; }

    public required string Tip { get; init; }

    /// <summary>Keywords of which the unit must have one.</summary>
    public IReadOnlyList<string> Needs { get; init; } = [];

    /// <summary>Where it comes from: every army has the core ones, the others belong to one detachment.</summary>
    public string Source { get; init; } = Core;

    private static readonly PerLanguage<IReadOnlyList<Stratagem>> Lists = new(() =>
    [
        new("command-reroll", "Command Re-roll", 1, EitherTurn, AnyPhase, 1, "15.02")
        {
            Does = T("Roll 1 dice again. For a charge, roll both dice.", "Vuelve a tirar 1 dado. En una carga, vuelve a tirar los dos."),
            Moment = T("Your best unit rolls too low for its charge", "Tu mejor unidad saca muy poco en su carga"),
            Tip = T("The most useful one. Save it for a roll that really matters: a charge, or a save on your best unit.", "La más útil. Guárdala para una tirada que de verdad importe: una carga, o una salvación de tu mejor unidad."),
        },
        new("explosives", "Explosives", 1, YourTurn, "Shooting", 1, "15.05")
        {
            Does = T("Roll 6 dice at an enemy you see within 8\". Each 4 or more deals 1 wound that no armor can stop.", "Tira 6 dados contra un enemigo que veas a 8\" o menos. Cada 4 o más hace 1 herida que ninguna armadura detiene."),
            Moment = T("It is your Shooting phase and a very tough enemy stands 7\" from your squad", "Es tu fase de Disparo y hay un enemigo muy resistente a 7\" de tu escuadra"),
            Tip = T("About three wounds for one point. Great against tough units. Your squad must not have advanced, and neither side may be in combat.", "Unas tres heridas por un punto. Excelente contra unidades duras. Tu escuadra no debe haber avanzado, y ninguno de los dos bandos puede estar en combate."),
            Needs = ["EXPLOSIVES", "GRENADES"],
        },
        new("insane-bravery", "Insane Bravery", 1, YourTurn, "Command", 1, "15.04")
        {
            Does = T("One unit passes its battle-shock roll without rolling.", "Una unidad supera su tirada de acobardamiento sin tirar."),
            Moment = T("The unit on your main objective must take a battle-shock roll", "La unidad que está en tu objetivo principal debe hacer una tirada de acobardamiento"),
            Tip = T("Only once per battle, and before you roll. It cannot help a unit that is already battle-shocked.", "Solo una vez por batalla, y antes de tirar. No ayuda a una unidad que ya está acobardada."),
        },
        new("smokescreen", "Smokescreen", 1, TheirTurn, "Shooting", 2, "15.10")
        {
            Does = T("A unit with smoke, and units it hides, are harder to hit for the whole phase.", "Es más difícil impactar a una unidad con humo, y a las que quedan ocultas detrás, durante toda la fase."),
            Moment = T("Your opponent starts the Shooting phase and your tank stands in the open", "Tu rival empieza su fase de Disparo y tu tanque está al descubierto"),
            Tip = T("Use it at the start of their Shooting phase, before they pick a target.", "Úsala al inicio de su fase de Disparo, antes de que elija un blanco."),
            Needs = ["SMOKE"],
        },
        new("fire-overwatch", "Fire Overwatch", 1, TheirTurn, "Movement", 2, "15.08")
        {
            Does = T("One of your units shoots at an enemy within 24\", but only a 6 hits.", "Una de tus unidades dispara a un enemigo a 24\" o menos, pero solo impacta con 6."),
            Moment = T("Your opponent has finished moving and a weak unit stands close to your guns", "Tu rival terminó de mover y una unidad débil quedó cerca de tus armas"),
            Tip = T("Best with many dice. The rules are not clear about flamers here, so agree with your opponent first.", "Mejor con muchos dados. Las reglas no son claras con los lanzallamas aquí, así que ponte de acuerdo antes con tu rival."),
        },
        new("crushing-impact", "Crushing Impact", 1, YourTurn, "Charge", 2, "15.06")
        {
            Does = T("After a charge, your vehicle or monster rolls dice equal to its Toughness. Each 5 or more wounds the enemy. Each 1 wounds your unit.", "Después de cargar, tu vehículo o monstruo tira tantos dados como su Resistencia. Cada 5 o más hiere al enemigo. Cada 1 hiere a tu unidad."),
            Moment = T("Your walker has just finished its charge", "Tu caminante acaba de terminar su carga"),
            Tip = T("Tougher machines roll more dice, up to 6 wounds. Be careful when it has few wounds left.", "Entre más resistente la máquina, más dados tiras, hasta 6 heridas. Ten cuidado si le quedan pocas heridas."),
            Needs = ["VEHICLE", "MONSTER"],
        },
        new("rapid-ingress", "Rapid Ingress", 1, TheirTurn, "Movement", 3, "15.07")
        {
            Does = T("A unit in reserve arrives at the end of your opponent's Movement phase.", "Una unidad en reserva llega al final de la fase de Movimiento de tu rival."),
            Moment = T("Your opponent has moved and left a gap where your reserves could land", "Tu rival movió y dejó un hueco donde tus reservas podrían llegar"),
            Tip = T("Not in the first round. Your unit is then ready to move and charge in your own turn.", "No en la primera ronda. Después, tu unidad queda lista para mover y cargar en tu propio turno."),
        },
        new("heroic-intervention", "Heroic Intervention", 1, TheirTurn, "Charge", 3, "15.11")
        {
            Does = T("A unit close by charges an enemy that has just charged.", "Una unidad cercana carga contra un enemigo que acaba de cargar."),
            Moment = T("Your opponent has charged your weakest squad and your best fighters stand beside it", "Tu rival cargó contra tu escuadra más débil y tus mejores luchadores están al lado"),
            Tip = T("Your unit must be within 12\" and not in combat. Of your vehicles, only walkers and characters can do it.", "Tu unidad debe estar a 12\" o menos y fuera de combate. De tus vehículos, solo los caminantes y los personajes pueden hacerlo."),
        },
        new("epic-challenge", "Epic Challenge", 1, EitherTurn, "Fight", 3, "15.03")
        {
            Does = T("Your character can aim its attacks at the enemy character inside a squad.", "Los ataques de tu personaje pueden ir directo al personaje enemigo de una escuadra."),
            Moment = T("Your hero is about to fight a squad that hides its leader", "Tu héroe está por combatir contra una escuadra que esconde a su líder"),
            Tip = T("Only worth it when their leader matters more than the squad.", "Solo vale la pena cuando su líder importa más que la escuadra."),
            Needs = ["CHARACTER"],
        },
        new("counteroffensive", "Counteroffensive", 2, TheirTurn, "Fight", 3, "15.12")
        {
            Does = T("After an enemy unit fights, one of your units fights next. It goes before their other chargers.", "Después de que combate una unidad enemiga, una tuya combate enseguida. Va antes que sus otras unidades que cargaron."),
            Moment = T("Two enemy units charged. The first has fought and the second is about to", "Dos unidades enemigas cargaron. La primera ya combatió y la segunda está por hacerlo"),
            Tip = T("Costs two points, so plan ahead. It can save your best unit.", "Cuesta dos puntos, así que planea con tiempo. Puede salvar a tu mejor unidad."),
        },
    ]);

    public static IReadOnlyList<Stratagem> All => Lists.Value;
}
