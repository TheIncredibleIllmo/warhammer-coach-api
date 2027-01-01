using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

public static class MoveDeck
{
    /// <summary>Enemies this close, in inches, are locked in combat with you.</summary>
    public const double EngagementRange = 2;

    private const double NearestMate = 2;
    private const double FarthestMate = 9;

    private static readonly Order[] Orders =
    [
        new(6, Kind.Normal, null), new(6, Kind.Advance, 4), new(5, Kind.Advance, 1), new(12, Kind.Advance, 6),
        new(5, Kind.Fall, null), new(6, Kind.Remain, null),
    ];

    private static readonly Spacing[] Spacings = [new(2, 8), new(3, 6), new(1, 10), new(2, 9)];

    private static readonly double[] Gaps = [1, 2, 2.5];

    private static Call[] Calls =>
    [
        new("through-friends", T("One of your own squads stands in the way", "Una de tus propias escuadras estorba el paso"), T("Can your unit move through it?", "¿Puede tu unidad pasar a través de ella?"), YesNo, Yes, T("Friendly models never block you. Enemy models do.", "Las miniaturas amigas nunca te bloquean. Las enemigas sí."), "03.01"),
        new("wall-infantry", T("A tall ruin wall is in front of your infantry", "Hay un muro alto de una ruina frente a tu infantería"), T("Can it walk through the wall?", "¿Puede atravesar el muro caminando?"), YesNo, Yes, T("Infantry may pass straight through dense terrain such as ruins.", "La infantería puede pasar a través de terreno denso, como las ruinas."), "13.06"),
        new("wall-vehicle", T("A 5\" high ruin wall is in front of your tank", "Hay un muro de una ruina de 5\" de alto frente a tu tanque"), T("Can it drive through the wall?", "¿Puede atravesar el muro?"), YesNo, No, T("Big models only drive through parts up to 2\" high. Your tank must go around or climb over, and climbing costs distance.", "Las miniaturas grandes solo atraviesan partes de hasta 2\" de alto. Tu tanque debe rodearlo o trepar, y trepar cuesta distancia."), "13.06"),
        new("normal-engaged", T("An enemy is locked in combat with your unit", "Un enemigo está trabado en combate con tu unidad"), T("Can your unit make a normal move?", "¿Puede tu unidad hacer un movimiento normal?"), YesNo, No, T("A unit in combat can only stay or fall back. A normal move is for units that are not in combat.", "Una unidad trabada en combate solo puede quedarse o retirarse. El movimiento normal es para unidades que no están en combate."), "09.05"),
        new("fallback-shocked", T("Your unit is battle-shocked and locked in combat. It falls back", "Tu unidad está acobardada y trabada en combate. Se retira"), T("What must you roll first?", "¿Qué debes tirar primero?"), [T("1 dice for each model", "1 dado por cada miniatura"), T("Two dice for the unit", "Dos dados por la unidad"), T("Nothing", "Nada")], T("1 dice for each model", "1 dado por cada miniatura"), T("A battle-shocked unit flees in panic. Roll 1 dice for each model: each 1 or 2 hurts the unit. Other units leave without rolling.", "Una unidad acobardada huye en pánico. Tira 1 dado por cada miniatura: cada 1 o 2 hiere a la unidad. Las demás unidades se van sin tirar."), "09.07"),
        new("measure", T("You are not sure an enemy is in range", "No sabes si un enemigo está al alcance"), T("May you measure before you decide?", "¿Puedes medir antes de decidir?"), YesNo, Yes, T("You can measure any distance at any time. Do it before every move.", "Puedes medir cualquier distancia en cualquier momento. Hazlo antes de cada movimiento."), "01.04"),
    ];

    /// <summary>The names are part of the card keys, so they never change.</summary>
    public enum Kind
    {
        Normal,
        Advance,
        Fall,
        Remain,
    }

    public sealed record Order(int Move, Kind Kind, int? Roll);

    public sealed record Spacing(double Nearest, double Farthest);

    public static IEnumerable<Card> Cards() =>
        Orders.Select(BuildOrder)
            .Concat(Spacings.Select(BuildSpacing))
            .Concat(Gaps.Select(BuildGap))
            .Concat(Calls.Select(c => c.ToCard("move")));

    /// <summary>The farthest each model may travel, in inches.</summary>
    public static int Reach(Order order) => order.Kind == Kind.Remain ? 0 : order.Move + (order.Roll ?? 0);

    /// <summary>Every model needs a mate close by, and nobody may be too far from anyone else.</summary>
    public static bool InCoherency(Spacing spacing) =>
        spacing.Nearest <= NearestMate && spacing.Farthest <= FarthestMate;

    public static bool Engaged(double gap) => gap <= EngagementRange;

    private static Card BuildOrder(Order order)
    {
        var name = order.Kind switch
        {
            Kind.Advance => T("Advance", "Avanzar"),
            Kind.Fall => T("Fall back", "Retirarse"),
            Kind.Normal => T("Normal move", "Movimiento normal"),
            _ => T("Remain stationary", "Quedarse quieta"),
        };
        List<Fact> facts = [new(T("Move", "Movimiento"), $"{order.Move}\""), new(T("You chose", "Elegiste"), name)];
        if (order.Roll is { } roll) facts.Add(new(T("Advance roll", "Tirada de avance"), $"{roll}"));

        var (why, rule) = order.Kind switch
        {
            Kind.Advance => (T($"Advancing adds the roll: {order.Move} + {order.Roll}. The price is your charge this turn.", $"Avanzar suma la tirada: {order.Move} + {order.Roll}. El precio es tu carga de este turno."), "09.06"),
            Kind.Fall => (T("Falling back uses your normal Move. The price is shooting and charging this turn.", "Retirarse usa tu Movimiento normal. El precio es disparar y cargar en este turno."), "09.07"),
            Kind.Normal => (T("A normal move is exactly the Move on the datasheet.", "Un movimiento normal es exactamente el Movimiento de la hoja de datos."), "09.05"),
            _ => (T("Standing still means no model moves at all.", "Quedarse quieta significa que no se mueve ninguna miniatura."), "09.04"),
        };
        int[] distances = [0, order.Move, order.Move + (order.Roll ?? 3), order.Move * 2];

        return new Card(
            $"move-{order.Kind.ToString().ToLowerInvariant()}-{order.Move}-{order.Roll ?? 0}", "move",
            T("How far can each model go?", "¿Cuánto puede mover cada miniatura?"), facts, [.. distances.Distinct().Select(d => $"{d}\"")], $"{Reach(order)}\"", why, rule);
    }

    private static Card BuildSpacing(Spacing spacing) =>
        new($"move-coherency-{spacing.Nearest}-{spacing.Farthest}", "move", T("Is the unit close enough together?", "¿Está la unidad lo bastante junta?"),
            [new(T("Nearest mate", "Compañera más cercana"), $"{spacing.Nearest}\""), new(T("Farthest mate", "Compañera más lejana"), $"{spacing.Farthest}\"")],
            YesNo, InCoherency(spacing) ? Yes : No,
            T("Each model needs a squadmate within 2\", and all of them must fit within 9\" of each other.", "Cada miniatura necesita una compañera a 2\" o menos, y todas deben caber dentro de 9\" entre sí."), "03.03");

    private static Card BuildGap(double gap) =>
        new($"move-engaged-{gap.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_')}", "move",
            T("Are the two units locked in combat?", "¿Están las dos unidades trabadas en combate?"),
            [new(T("Gap to the enemy", "Distancia al enemigo"), string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{gap}\""))],
            YesNo, Engaged(gap) ? Yes : No, T("Two units are locked in combat at 2\" or less. A normal move must end farther away than that.", "Dos unidades están trabadas en combate a 2\" o menos. Un movimiento normal debe terminar más lejos que eso."), "03.04");
}
