using Api.Common;

namespace Api.Features.Armies;

/// <summary>Invented units for tests, demos and players without datasheets. None of them exists in the real game.</summary>
public static class PracticeArmy
{
    private static readonly PerLanguage<Army> Armies = new(() => new(T("Practice army", "Ejército de práctica"), IsYours: false,
    new Unit[]
    {
        new("Line Squad", 5, new(6, 4, 3, 2, 6, 2))
        {
            Weapons = [new("Long Rifle", 24, 2, 3, 4, 1, 1) { Count = 5, RapidFire = 1, Abilities = ["RAPID FIRE 1"] }, new("Boots and Blades", 0, 3, 3, 4, 0, 1) { Count = 5 }],
            Keywords = ["INFANTRY", "EXPLOSIVES"],
        },
        new("Shield Squad", 5, new(5, 5, 2, 3, 6, 1, Invulnerable: 4))
        {
            Weapons = [new("Heavy Rifle", 24, 2, 3, 5, 1, 1) { Count = 5 }, new("Great Hammer", 0, 3, 3, 8, 2, 2) { Count = 5 }],
            Keywords = ["INFANTRY", "DEEP STRIKE"],
        },
        new("Flame Squad", 5, new(6, 4, 3, 2, 6, 1))
        {
            Weapons = [new("Flamer", 12, 3, 0, 5, 1, 1) { Count = 5, Torrent = true, Blast = 1, Abilities = ["BLAST 1", "TORRENT"] }, new("Gauntlets", 0, 3, 3, 4, 0, 1) { Count = 5 }],
            Keywords = ["INFANTRY", "EXPLOSIVES"],
        },
        new("Iron Walker", 1, new(8, 9, 3, 10, 6, 4))
        {
            Weapons =
            [
                new("Twin Cannon", 24, 8, 3, 6, 1, 1) { TwinLinked = true, SustainedHits = 1, Abilities = ["TWIN-LINKED", "SUSTAINED HITS 1"] },
                new("Crushing Claw", 0, 5, 3, 12, 2, 3),
                new("Fire Spout", 12, 0, 0, 5, 1, 1) { Torrent = true, RolledAttacks = "D6", Abilities = ["TORRENT"], Later = T("Its number of attacks is rolled, which has no lesson yet.", "Su número de ataques se tira con dados, y eso todavía no tiene lección.") },
            ],
            Keywords = ["VEHICLE", "WALKER", "SMOKE"],
        },
        new("Champion", 1, new(6, 4, 3, 5, 6, 1, Invulnerable: 4))
        {
            Weapons = [new("Side Arm", 12, 1, 2, 4, 1, 1), new("Long Sword", 0, 5, 2, 5, 2, 2)],
            Keywords = ["INFANTRY", "CHARACTER"],
        },
    }.Select(unit => unit with
    {
        Sheet = new Sheet(unit.Weapons)
        {
            Core = unit.Name == "Shield Squad" ? ["Deep Strike"] : unit.Name == "Iron Walker" ? ["Deadly Demise 1"] : [],
            Abilities = unit.Name == "Iron Walker" ? [new("Practice Repair", T("Once per battle, repair one wound.", "Una vez por partida, repara una herida."))] : [],
            Swaps = unit.Name == "Iron Walker" ? [T("Replace the Fire Spout with a spare tool.", "Cambia el Fire Spout por una herramienta de repuesto.")] : [],
        },
    }).ToArray()));

    public static Army Army => Armies.Value;
}
