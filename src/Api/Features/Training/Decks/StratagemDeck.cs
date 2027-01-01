using Api.Features.Stratagems;
using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>Which trick fits the moment, and in whose turn. Built from the list of stratagems.</summary>
public static class StratagemDeck
{
    /// <summary>Yours, theirs, either: in the order of the list.</summary>
    private static IReadOnlyList<string> Turns =>
        [.. new[] { Stratagem.YourTurn, Stratagem.TheirTurn, Stratagem.EitherTurn }.Select(t => Stratagem.All.First(s => s.Turn == t).TurnName)];

    private static Call[] Calls =>
    [
        new("one-unit", T("You used a stratagem on your squad this phase", "Usaste una estratagema en tu escuadra en esta fase"), T("May you use a different one on the same squad now?", "¿Puedes usar otra distinta en la misma escuadra ahora?"), YesNo, No, T("A unit can only get one stratagem in a phase.", "Una unidad solo puede recibir una estratagema por fase."), "15.01"),
        new("shocked", T("Your squad is battle-shocked", "Tu escuadra está acobardada"), T("May you use a stratagem on it?", "¿Puedes usar una estratagema en ella?"), YesNo, No, T("You cannot use stratagems on a battle-shocked unit. Another reason to pass that roll.", "No puedes usar estratagemas en una unidad acobardada. Otra razón para superar esa tirada."), "01.07"),
        new("bravery-late", T("Your unit has just failed its battle-shock roll", "Tu unidad acaba de fallar su tirada de acobardamiento"), T("Can Insane Bravery still save it?", "¿Todavía puede salvarla Insane Bravery?"), YesNo, No, T("You must use Insane Bravery before you roll. Decide first, then roll.", "Debes usar Insane Bravery antes de tirar. Primero decide, después tira."), "15.04"),
        new("next-phase", T("You used Command Re-roll in your Shooting phase", "Usaste Command Re-roll en tu fase de Disparo"), T("May you use it again in your Charge phase?", "¿Puedes usarla otra vez en tu fase de Carga?"), YesNo, Yes, T("Each stratagem works once in every phase, as long as you can pay.", "Cada estratagema funciona una vez en cada fase, mientras puedas pagar."), "15.01"),
    ];

    public static IEnumerable<Card> Cards() =>
        Stratagem.All.Select(BuildMoment).Concat(Stratagem.All.Select(BuildTurn)).Concat(Calls.Select(c => c.ToCard("stratagem")));

    /// <summary>
    /// The wrong options belong to another phase, so only one can be right. Command Re-roll works everywhere
    /// and is never offered as a wrong option.
    /// </summary>
    private static Card BuildMoment(Stratagem right)
    {
        var others = Stratagem.All.Where(s => s.Phase != right.Phase && s.Phase != Stratagem.AnyPhase && s.Turn != right.Turn).Take(2)
            .Concat(Stratagem.All.Where(s => s.Phase != right.Phase && s.Phase != Stratagem.AnyPhase))
            .Distinct().Take(2);

        return new Card(
            $"stratagem-moment-{right.Id}", "stratagem", T("Which stratagem fits?", "¿Qué estratagema sirve aquí?"),
            [new(T("Situation", "Situación"), right.Moment)],
            [.. others.Append(right).Select(s => s.Name).Order()], right.Name, T($"{right.Does} It costs {right.Cost} CP.", $"{right.Does} Cuesta {right.Cost} CP."), right.Rule);
    }

    private static Card BuildTurn(Stratagem stratagem) =>
        new($"stratagem-turn-{stratagem.Id}", "stratagem", T("When can you use it?", "¿Cuándo puedes usarla?"),
            [new(T("Stratagem", "Estratagema"), stratagem.Name)], Turns, stratagem.TurnName,
            $"{stratagem.Name}: {stratagem.When}.", stratagem.Rule);
}
