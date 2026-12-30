using System.Collections.Frozen;
using Api.Features.Training.Decks;

namespace Api.Features.Training;

public static class CardLibrary
{
    public static readonly FrozenDictionary<string, Card> Cards =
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
            .ToFrozenDictionary(c => c.Key);
}
