using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

public static class ChargeDeck
{
    /// <summary>The longest charge, in inches: two sixes.</summary>
    public const int Farthest = 12;

    private static readonly double[] Distances = [3, 5.5, 8, 10];

    private static readonly int[] Rolls = [4, 6, 7, 9, 11];

    private static Call[] Calls =>
    [
        new("fights-first", T("Your unit made its charge", "Tu unidad logró su carga"), T("What does it gain this turn?", "¿Qué gana en este turno?"), [T("It fights first", "Combate primero"), T("An extra attack", "Un ataque extra"), T("A better save", "Una mejor salvación")], T("It fights first", "Combate primero"), T("Units that charged fight before units that did not. That is the reward for the risk.", "Las unidades que cargaron combaten antes que las que no cargaron. Ese es el premio por el riesgo."), "11.04"),
        new("failed", T("The charge roll is too low to reach the enemy", "La tirada de carga no alcanza para llegar al enemigo"), T("What happens to your unit?", "¿Qué le pasa a tu unidad?"), [T("It stays where it is", "Se queda donde está"), T("It moves halfway", "Mueve la mitad del camino"), T("It is battle-shocked", "Queda acobardada")], T("It stays where it is", "Se queda donde está"), T("If a charge fails, your unit does not move at all. Think about where it will stay if you miss.", "Si la carga falla, tu unidad no se mueve nada. Piensa dónde quedará si fallas."), "11.02"),
        new("engaged", T("Your unit is already in combat", "Tu unidad ya está en combate"), T("Can it declare a charge?", "¿Puede declarar una carga?"), YesNo, No, T("Only units that are free of the enemy can charge.", "Solo pueden cargar las unidades que no están trabadas con el enemigo."), "11.02"),
    ];

    public static IEnumerable<Card> Cards() =>
        Distances.Select(BuildDistance).Concat(Rolls.Select(BuildOdds)).Concat(Calls.Select(c => c.ToCard("charge")));

    /// <summary>The roll must cover the whole gap to the target. Ending within 2" of it is not enough.</summary>
    public static int Needed(double distance) => (int)Math.Ceiling(distance);

    /// <summary>The chance, in whole percent, that two dice add up to at least <paramref name="needed"/>.</summary>
    public static int Odds(int needed)
    {
        var good = Enumerable.Range(1, 6).Sum(first => Enumerable.Range(1, 6).Count(second => first + second >= needed));
        return (int)Math.Round(good * 100 / 36.0);
    }

    private static Card BuildDistance(double distance)
    {
        var needed = Needed(distance);
        var text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{distance}");

        return new Card(
            $"charge-distance-{text.Replace('.', '_')}", "charge", T("What must your two dice add up to?", "¿Cuánto deben sumar tus dos dados?"),
            [new(T("Enemy is", "El enemigo está"), T($"{text}\" away", $"a {text}\""))],
            [.. new[] { needed - 2, needed - 1, needed, needed + 1 }.Where(n => n > 0).Select(n => T($"{n} or more", $"{n} o más"))], T($"{needed} or more", $"{needed} o más"),
            T($"The roll has to cover the whole gap, so {text}\" needs {needed}. That works about {Odds(needed)}% of the time.", $"La tirada debe cubrir toda la distancia, así que para {text}\" necesitas {needed}. Funciona más o menos el {Odds(needed)}% de las veces."), "11.04");
    }

    private static Card BuildOdds(int needed)
    {
        int[] others = needed > 7 ? [needed - 4, needed - 2] : [needed + 2, needed + 4];

        return new Card(
            $"charge-odds-{needed}", "charge", T("How often does this charge work?", "¿Con qué frecuencia funciona esta carga?"),
            [new(T("You need", "Necesitas"), $"{needed}+"), new(T("Dice", "Dados"), "2")],
            [.. others.Append(needed).Order().Select(n => T($"About {Odds(n)}%", $"Cerca del {Odds(n)}%"))], T($"About {Odds(needed)}%", $"Cerca del {Odds(needed)}%"),
            T($"Two dice reach {needed} about {Odds(needed)}% of the time. Seven is the tipping point, at {Odds(7)}%.", $"Dos dados llegan a {needed} cerca del {Odds(needed)}% de las veces. El siete es el punto de equilibrio, con {Odds(7)}%."), "11.02");
    }
}
