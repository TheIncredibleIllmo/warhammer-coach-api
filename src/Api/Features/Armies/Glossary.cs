using System.Text.RegularExpressions;
using Api.Common;

namespace Api.Features.Armies;

/// <summary>Game words that our explanations use. Each explanation carries the ones it needs, so the page can open them.</summary>
public static class Glossary
{
    /// <param name="Forms">How the word appears in a text, in both languages: a text without our own words is shown in English. Forms in capitals, such as "AP", only match in capitals.</param>
    public sealed record Entry(string Name, string Means, IReadOnlyList<string> Forms)
    {
        public IReadOnlyList<GetUnit.WordChoice> Choices { get; init; } = [];
    }

    private static readonly PerLanguage<IReadOnlyList<Entry>> Entries = new(() =>
    [
        new(T("Mortal wounds", "Heridas mortales"), T("Wounds that no save can stop. Your opponent skips the save roll, and the unit loses 1 wound for each.", "Heridas que ninguna salvación detiene. Tu rival se salta la tirada de salvación, y la unidad pierde 1 herida por cada una."),
            "mortal wound|mortal wounds|herida mortal|heridas mortales".Split('|')),
        new(T("Critical hit", "Impacto crítico"), T("Your best hit: normally a 6 on the hit roll. It always hits, and some weapons do something extra with it.", "Tu mejor impacto: normalmente un 6 al tirar para impactar. Siempre impacta, y algunas armas hacen algo extra con él."),
            "critical hit|critical hits|impacto crítico|impactos críticos".Split('|')),
        new(T("Critical wound", "Herida crítica"), T("Your best wound roll: normally a 6. It always wounds, and some weapons do something extra with it.", "Tu mejor tirada para herir: normalmente un 6. Siempre hiere, y algunas armas hacen algo extra con ella."),
            "critical wound|critical wounds|herida crítica|heridas críticas".Split('|')),
        new("D3", T("A number from 1 to 3. Roll 1 normal dice: 1 or 2 counts as 1, 3 or 4 counts as 2, and 5 or 6 counts as 3.", "Un número del 1 al 3. Tira 1 dado normal: 1 o 2 cuenta como 1, 3 o 4 cuenta como 2, y 5 o 6 cuenta como 3."), ["D3"]),
        new("D6", T("A number from 1 to 6: roll 1 normal dice.", "Un número del 1 al 6: tira 1 dado normal."), ["D6"]),
        new("AP", T("Armor penetration: how much a weapon weakens armor. With AP -1, a save of 3+ needs a 4 or more.", "Penetración de armadura: cuánto debilita un arma la armadura. Con AP -1, una salvación de 3+ necesita un 4 o más."), ["AP"]),
        new("OC", T("Objective control: how much each model counts on an objective. The side with the higher total holds it.", "Control de objetivo: cuánto cuenta cada miniatura en un objetivo. Lo controla el bando que suma más."), ["OC"]),
        new(T("Battle-shocked", "Acobardada"), T("The unit lost its nerve. Its models do not count on objectives, and you cannot use stratagems on it.", "La unidad perdió el valor. Sus miniaturas no cuentan en los objetivos, y no puedes usar estratagemas con ella."),
            "battle-shock|battle-shocked|acobardada|acobardadas".Split('|')),
        // 11th edition, section 13.08: cover makes the shooter hit worse by 1. The +1 to the save was the 10th edition.
        new(T("Cover", "Cobertura"), T("Terrain that protects a unit. Shots at it need 1 more on the hit roll.", "Terreno que protege a una unidad. Para impactarle al disparar se necesita 1 más en la tirada."),
            "cover|cobertura".Split('|')),
        new(T("Reserve", "Reserva"), T("Units in reserve wait off the table. They normally arrive from round 2. A unit that is still waiting at the end of round 3 is destroyed.", "Las unidades en reserva esperan fuera de la mesa. Normalmente llegan desde la ronda 2. Si una sigue esperando al final de la ronda 3, queda destruida."),
            "reserve|reserves|reserva|reservas".Split('|')),
        new(T("Advance", "Avanzar"), T("A longer move: roll 1 dice and add it to the distance. After it, the unit normally cannot shoot or charge this turn.", "Un movimiento más largo: tira 1 dado y súmalo a la distancia. Después, la unidad normalmente no puede disparar ni cargar este turno."),
            "advance|advances|advanced|avanzar|avanza|avanzan|avanzó|avance|avanzado".Split('|')),
    ]);

    /// <summary>The words that stand in these texts, each once, in the order of the glossary. Those of the army come first.</summary>
    public static IReadOnlyList<GetUnit.Word> In(ArmyNotes notes, params string?[] texts) =>
        [.. notes.Words.Concat(Entries.Value)
            .Where(entry => entry.Forms.Any(form => texts.Any(text => text is not null && Stands(form, text))))
            .Select(entry => new GetUnit.Word(entry.Name, entry.Means) { Choices = entry.Choices })];

    private static bool Stands(string form, string text) =>
        form.Length > 0 && Regex.IsMatch(text, $@"(?<!\p{{L}}){Regex.Escape(form)}(?![\p{{L}}\p{{N}}])",
            form == form.ToUpperInvariant() ? RegexOptions.CultureInvariant : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
