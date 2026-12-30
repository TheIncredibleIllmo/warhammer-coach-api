namespace Api.Features.Training.Decks;

public static class WoundDeck
{
    private static readonly (int Strength, int Toughness)[] Matchups =
    [
        (3, 4), (3, 6), (4, 3), (4, 4), (4, 5), (4, 8), (4, 10), (5, 4), (5, 5), (5, 6),
        (5, 10), (6, 6), (6, 10), (8, 4), (8, 6), (8, 10), (9, 10), (10, 5), (12, 6), (12, 10),
    ];

    public static IEnumerable<Card> Cards() => Matchups.Select(m => Build(m.Strength, m.Toughness));

    public static int Needed(int strength, int toughness)
    {
        if (strength >= toughness * 2) return 2;
        if (strength > toughness) return 3;
        if (strength == toughness) return 4;
        return strength * 2 <= toughness ? 6 : 5;
    }

    private static Card Build(int strength, int toughness)
    {
        var needed = Needed(strength, toughness);
        var comparison = needed switch
        {
            2 => T("is at least double", "es al menos el doble de"),
            3 => T("beats", "supera a"),
            4 => T("matches", "iguala a"),
            5 => T("is lower than", "es menor que"),
            _ => T("is half or less of", "es la mitad o menos de"),
        };

        return new Card(
            $"wound-{strength}-{toughness}",
            "wound",
            T("What do you need to wound?", "¿Qué necesitas para herir?"),
            [new(Casting.Strength, $"{strength}"), new(Casting.Toughness, $"{toughness}")],
            Dice.Targets, $"{needed}+", T($"Strength {strength} {comparison} Toughness {toughness}, so you need {needed}+.", $"Fuerza {strength} {comparison} Resistencia {toughness}, así que necesitas {needed}+."), "05.02");
    }
}
