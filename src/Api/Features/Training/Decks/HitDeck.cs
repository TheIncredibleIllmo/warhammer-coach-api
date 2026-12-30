namespace Api.Features.Training.Decks;

public static class HitDeck
{
    public static IEnumerable<Card> Cards() =>
        from skill in new[] { 2, 3, 4, 5 }
        from cover in new[] { false, true }
        select Build(skill, cover);

    /// <summary>Cover makes the shooter's Ballistic Skill one worse. A natural 6 always hits.</summary>
    public static int Needed(int skill, bool cover) => Math.Min(skill + (cover ? 1 : 0), 6);

    private static Card Build(int skill, bool cover)
    {
        var needed = Needed(skill, cover);
        var why = cover
            ? $"Cover makes Ballistic Skill one worse, so {skill}+ becomes {needed}+."
            : $"Nothing changes the shot, so you need the Ballistic Skill itself: {needed}+.";

        return new Card(
            $"hit-{skill}-{(cover ? "cover" : "open")}",
            "hit",
            "What do you need to hit?",
            [new("Ballistic Skill", $"{skill}+"), new("Target", cover ? "In cover" : "In the open")],
            Dice.Targets, $"{needed}+", why, cover ? "13.08" : "05.01");
    }
}
