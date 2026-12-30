namespace Api.Features.Lessons;

/// <summary>Where the player is in a lesson, so they can go on later, also on another device.</summary>
/// <param name="Seed">The dice of this lesson. The same number rolls the same dice again.</param>
/// <param name="Step">The step on screen, from 0.</param>
/// <param name="Picks">The option picked at each step, from 0, and -1 where nothing was picked.</param>
public sealed record Place(int Seed, int Step, IReadOnlyList<int> Picks)
{
    /// <summary>The steps whose dice were rolled, from 0.</summary>
    public required IReadOnlyList<int> Rolled { get; init; }

    public static Place Start(int seed) => new(seed, 0, []) { Rolled = [] };

    /// <summary>
    /// False when the lesson has changed since, or when a step was skipped. Answers after <see cref="Step"/> are fine:
    /// a player who goes back keeps them. But every step before the farthest one must be complete.
    /// </summary>
    public bool Fits(IReadOnlyList<Step> steps)
    {
        if (Rolled is null) return false; // the JSON reader does not check a property that is not in the constructor

        if (Step < 0 || Step >= steps.Count || Picks.Count > steps.Count) return false;

        for (var i = 0; i < Picks.Count; i++)
        {
            var pick = Picks[i];
            if (pick < -1 || (pick != -1 && (steps[i].Ask is not { } ask || pick >= ask.Options.Count))) return false;
        }

        if (Rolled.Any(i => i < 0 || i >= steps.Count || steps[i].Roll is null)) return false;

        var farthest = Rolled.Append(Step).Append(Picks.ToList().FindLastIndex(p => p != -1)).Max();
        for (var i = 0; i < farthest; i++)
        {
            if (steps[i].Ask is not null && (i >= Picks.Count || Picks[i] == -1)) return false;
            if (steps[i].Roll is not null && !Rolled.Contains(i)) return false;
        }

        return true;
    }
}
