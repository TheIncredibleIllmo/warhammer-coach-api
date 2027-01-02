namespace Api.Features.Armies;

/// <summary>The numbers on top of a datasheet. Move is in inches; a Save of 3 means 3+.</summary>
public sealed record Stats(int Move, int Toughness, int Save, int Wounds, int Leadership, int Control, int? Invulnerable = null);

/// <summary>One weapon profile. A Skill of 3 means 3+, an Ap of 2 means AP -2, a Range of 0 means melee.</summary>
public sealed record Weapon(string Name, int Range, int Attacks, int Skill, int Strength, int Ap, int Damage)
{
    /// <summary>How many of them the unit carries.</summary>
    public int Count { get; init; } = 1;

    /// <summary>Hits without a hit roll.</summary>
    public bool Torrent { get; init; }

    /// <summary>Failed wound rolls are rolled again.</summary>
    public bool TwinLinked { get; init; }

    /// <summary>Extra dice for every five models in the target.</summary>
    public int Blast { get; init; }

    /// <summary>Extra hits for each 6 to hit.</summary>
    public int SustainedHits { get; init; }

    /// <summary>A 6 to hit wounds by itself, without a wound roll.</summary>
    public bool Lethal { get; init; }

    /// <summary>A 6 to wound skips the save.</summary>
    public bool Devastating { get; init; }

    /// <summary>Extra dice within half range.</summary>
    public int RapidFire { get; init; }

    /// <summary>As printed, when it is rolled: "D6+2". Otherwise null, and <see cref="Attacks"/> counts.</summary>
    public string? RolledAttacks { get; init; }

    /// <summary>As printed, when it is rolled. Otherwise null, and <see cref="Damage"/> counts.</summary>
    public string? RolledDamage { get; init; }

    /// <summary>As printed: "RAPID FIRE 2", "ANTI-FLY 2+", "DEVASTATING WOUNDS: INFANTRY".</summary>
    public IReadOnlyList<string> Abilities { get; init; } = [];

    /// <summary>Why the lessons cannot use this weapon yet. Better no lesson than a wrong one.</summary>
    public string? Later { get; init; }

    public bool Melee => Range == 0;

    /// <summary>"Plasma Gun" and "Supercharge" for "Plasma Gun - Supercharge". Each time it attacks, the player picks one mode.</summary>
    public (string Name, string? Mode) Parts =>
        Name.Split(" - ", 2, StringSplitOptions.TrimEntries) is [var name, var mode] ? (name, mode) : (Name, null);
}

public sealed record Unit(string Name, int Models, Stats Stats)
{
    public string Id => Name.ToLowerInvariant().Replace(' ', '-');

    /// <summary>What it carries in this list.</summary>
    public IReadOnlyList<Weapon> Weapons { get; init; } = [];

    public Sheet Sheet { get; init; } = Sheet.Empty;

    /// <summary>Upper case, with core abilities such as DEEP STRIKE among them.</summary>
    public IReadOnlyList<string> Keywords { get; init; } = [];

    public int Control => Models * Stats.Control;

    /// <summary>Picks the drawing: our own silhouettes, never official art.</summary>
    public string Kind =>
        Has("WALKER") ? "walker"
        : IsBig ? "vehicle"
        : Stats.Save <= 2 ? "heavy"
        : "infantry";

    public bool IsBig => Has("VEHICLE") || Has("MONSTER");

    public bool Has(string keyword) => Keywords.Contains(keyword);

    /// <summary>Weapons the lessons can use, for shooting or for fighting.</summary>
    public IEnumerable<Weapon> Ready(bool melee) => Weapons.Where(w => w.Melee == melee && w.Later is null);
}

/// <param name="IsYours">False for the invented practice army.</param>
public sealed record Army(string Name, bool IsYours, IReadOnlyList<Unit> Units)
{
    public ArmyNotes Notes { get; init; } = ArmyNotes.None;

    /// <summary>The folder of the library the army comes from. Null for the practice army.</summary>
    public string? Faction { get; init; }

    /// <summary>The names in the list, in its order.</summary>
    public IReadOnlyList<string> Detachments { get; init; } = [];

    /// <summary>The plan the list was made for, as printed in it. Null when it names none.</summary>
    public string? Disposition { get; init; }

    public Unit? Find(string? id) => Units.FirstOrDefault(u => u.Id == id);

    public IReadOnlyList<Unit> With(params string[] keywords) => [.. Units.Where(u => keywords.Any(u.Has))];
}
