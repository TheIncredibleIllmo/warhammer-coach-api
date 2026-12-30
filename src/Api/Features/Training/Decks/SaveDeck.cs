namespace Api.Features.Training.Decks;

public static class SaveDeck
{
    private static readonly SaveProfile[] Profiles =
    [
        new(2, 0, null), new(2, 1, null), new(2, 4, null), new(3, 0, null), new(3, 1, null), new(3, 2, null),
        new(3, 3, null), new(3, 4, null), new(4, 1, null), new(4, 3, null), new(5, 2, null), new(6, 0, null),
        new(2, 0, 4), new(2, 1, 4), new(2, 3, 4), new(2, 4, 4), new(4, 2, 5), new(6, 0, 5),
    ];

    public sealed record SaveProfile(int Save, int Ap, int? Invulnerable);

    public static IEnumerable<Card> Cards() => Profiles.Select(Build);

    /// <summary>The roll needed, or null when no roll can save the model.</summary>
    public static int? Needed(SaveProfile profile)
    {
        var best = Math.Min(profile.Save + profile.Ap, profile.Invulnerable ?? int.MaxValue);
        return best > 6 ? null : best;
    }

    private static Card Build(SaveProfile profile)
    {
        var needed = Needed(profile);
        List<Fact> facts = [new("Save", $"{profile.Save}+"), new("AP", profile.Ap == 0 ? "0" : $"-{profile.Ap}")];
        if (profile.Invulnerable is { } invulnerable) facts.Add(new("Invulnerable", $"{invulnerable}+"));

        return new Card(
            $"save-{profile.Save}-{profile.Ap}-{profile.Invulnerable ?? 0}",
            "save",
            "What do you need to save?",
            facts,
            Dice.SaveTargets, needed is null ? Dice.NoSave : $"{needed}+", Explain(profile), "05.04");
    }

    private static string Explain(SaveProfile profile)
    {
        var armour = profile.Save + profile.Ap;
        var worn = armour > 6
            ? $"AP -{profile.Ap} pushes the {profile.Save}+ armour past 6, so it cannot help"
            : $"Armour {profile.Save}+ against AP {(profile.Ap == 0 ? "0" : $"-{profile.Ap}")} needs {armour}+";

        return profile.Invulnerable is not { } invulnerable
            ? $"{worn}."
            : $"{worn}. The invulnerable save ignores AP and stays {invulnerable}+. Use the better one.";
    }
}
