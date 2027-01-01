using Api.Common;
using Api.Features.Armies;

namespace Api.Features.Opponents;

/// <summary>Invented enemies for tests, demos and players without datasheets. None of them exists in the real game.</summary>
public static class PracticeOpponent
{
    private static readonly PerLanguage<Opponent> Opponents = new(() => new("practice", T("Practice opponent", "Rival de práctica"), new Unit[]
    {
        new("Old Captain", 1, new(6, 4, 4, 5, 7, 1))
        {
            Weapons = [new("Rusty Saber", 0, 4, 3, 5, 1, 1)],
            Keywords = ["INFANTRY", "CHARACTER"],
            Sheet = Sheet.Empty with { Core = ["Leader"] },
        },
        new("Tide Crew", 20, new(6, 3, 6, 1, 7, 2))
        {
            Weapons = [new("Boat Hook", 0, 2, 4, 3, 0, 1) { Count = 20 }],
            Keywords = ["INFANTRY"],
            Sheet = Sheet.Empty with { Abilities = [new("Sea Legs", T("This unit never slips.", "Esta unidad nunca resbala."))] },
        },
        new("Harbor Crane", 1, new(8, 10, 3, 12, 7, 4))
        {
            Weapons = [new("Iron Hook", 0, 4, 4, 12, 3, 3)],
            Keywords = ["VEHICLE"],
        },
        new("Lamp Gunners", 5, new(5, 4, 4, 2, 7, 1))
        {
            Weapons = [new("Lamp Cannon", 48, 1, 4, 9, 2, 3) { Count = 5 }],
            Keywords = ["INFANTRY"],
        },
        new("Gull Riders", 3, new(12, 4, 4, 2, 7, 1))
        {
            Weapons = [new("Beak", 0, 3, 3, 4, 1, 1) { Count = 3 }],
            Keywords = ["MOUNTED"],
        },
        new("Anchor Guard", 5, new(5, 5, 2, 3, 6, 1, Invulnerable: 4))
        {
            Weapons = [new("Chained Anchor", 0, 3, 3, 8, 2, 2) { Count = 5 }],
            Keywords = ["INFANTRY"],
        },
    })
    {
        IsReal = false,
        Plays = T("An invented army with one unit of each kind. Use it to learn what to look for.",
            "Un ejército inventado con una unidad de cada tipo. Úsalo para aprender en qué fijarte."),
    });

    public static Opponent Opponent => Opponents.Value;
}
