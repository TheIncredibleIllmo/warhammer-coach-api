using Api.Common;

namespace Api.Data;

public sealed class Player
{
    /// <summary>The single local player. Real accounts arrive with auth in phase 2.</summary>
    public const int LocalId = 1;

    public static Error Missing => Error.NotFound("player", T("There is no player yet.", "Todavía no hay un jugador."));

    public int Id { get; set; }
    public required string Callsign { get; set; }
    public required string Faction { get; set; }
    public int CardsPerSession { get; set; }
    public int Xp { get; set; }
    public int Streak { get; set; }
    public int BestStreak { get; set; }

    /// <summary>Ids of the lessons the player has finished.</summary>
    public List<string> LessonsDone { get; set; } = [];

    /// <summary>Updates streak and XP, and returns the XP earned.</summary>
    public int Score(bool correct)
    {
        Streak = correct ? Streak + 1 : 0;
        BestStreak = Math.Max(BestStreak, Streak);

        var earned = correct ? 10 + Math.Min(Streak, 10) : 2;
        Xp += earned;
        return earned;
    }
}
