using System.Collections.Frozen;
using Api.Features.Training.Decks;

namespace Api.Features.Training;

public static class CardLibrary
{
    public static readonly FrozenDictionary<string, Card> Cards =
        TurnDeck.Cards()
            .Concat(HitDeck.Cards())
            .Concat(WoundDeck.Cards())
            .Concat(SaveDeck.Cards())
            .Concat(ControlDeck.Cards())
            .ToFrozenDictionary(c => c.Key);
}
