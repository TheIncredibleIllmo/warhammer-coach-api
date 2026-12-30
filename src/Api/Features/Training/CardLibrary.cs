using Api.Common;
using System.Collections.Frozen;
using Api.Features.Training.Decks;

namespace Api.Features.Training;

public static class CardLibrary
{
    /// <summary>The same keys and the same right answers in every language, or progress would get lost.</summary>
    public static FrozenDictionary<string, Card> Cards => Decks.Value;

    private static readonly PerLanguage<FrozenDictionary<string, Card>> Decks = new(() =>
        TurnDeck.Cards()
            .Concat(MoveDeck.Cards())
            .Concat(HitDeck.Cards())
            .Concat(WoundDeck.Cards())
            .Concat(SaveDeck.Cards())
            .Concat(ChargeDeck.Cards())
            .Concat(FightDeck.Cards())
            .Concat(ControlDeck.Cards())
            .Concat(StratagemDeck.Cards())
            .Concat(OpeningDeck.Cards())
            .ToFrozenDictionary(c => c.Key));
}
