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
            ? T($"Cover makes Ballistic Skill one worse, so {skill}+ becomes {needed}+.", $"La cobertura empeora en uno la Habilidad de Proyectiles, así que {skill}+ pasa a {needed}+.")
            : T($"Nothing changes the shot, so you need the Ballistic Skill itself: {needed}+.", $"Nada cambia el disparo, así que necesitas la Habilidad de Proyectiles tal cual: {needed}+.");

        return new Card(
            $"hit-{skill}-{(cover ? "cover" : "open")}",
            "hit",
            T("What do you need to hit?", "¿Qué necesitas para impactar?"),
            [new(Casting.Skill, $"{skill}+"), new(T("Target", "Blanco"), cover ? T("In cover", "En cobertura") : T("In the open", "Al descubierto"))],
            Dice.Targets, $"{needed}+", why, cover ? "13.08" : "05.01");
    }
}
