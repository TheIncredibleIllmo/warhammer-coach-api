using System.Globalization;
using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Training.Decks;

namespace Api.Features.Armies;

/// <summary>Turns a datasheet into something a beginner can read.</summary>
public static partial class UnitGuide
{
    public static Error Missing => Error.NotFound("unit", T("Your army has no such unit.", "Tu ejército no tiene esa unidad."));

    private static readonly Stats Vehicle = new(0, 10, 3, 12, 0, 0);

    /// <summary>A typical enemy unit to measure damage against.</summary>
    public sealed record Target(string Name, int Models, Stats Stats);

    public static Target LightInfantry => new(T("Light infantry: T3 SV5+ W1, 10 models", "Infantería ligera: T3 SV5+ W1, 10 miniaturas"), 10, new(0, 3, 5, 1, 0, 0));
    public static Target ArmoredSquad => new(T("Armored squad: T4 SV3+ W2, 5 models", "Escuadra blindada: T4 SV3+ W2, 5 miniaturas"), 5, new(0, 4, 3, 2, 0, 0));
    public static Target BigVehicle => new(T("Big vehicle: T10 SV3+ W12, 1 model", "Vehículo grande: T10 SV3+ W12, 1 miniatura"), 1, Vehicle);

    private static readonly string[] Omitted = ["ANTI", "DEVASTATING WOUNDS", "LETHAL HITS", "LANCE", "HEAVY", "CLEAVE", "RAPID FIRE", "MELTA"];

    public static Result<GetUnit.Response> For(Army army, string id)
    {
        if (army.Find(id) is not { } unit) return Missing;
        var weapons = unit.Weapons.Concat(unit.Sheet.Weapons.Select(w => w with { Count = 0 }))
            .DistinctBy(w => (w.Name, w.Melee)).ToArray();
        if (weapons.Any(w => !Readable(w)))
            return new Error(ErrorKind.Unreadable, "weapon", T("A weapon's numbers could not be read. Check the datasheet.", "No se pudieron leer los números de un arma. Revisa la hoja de datos."));

        return new GetUnit.Response(unit.Id, unit.Name, unit.Kind)
        {
            Models = unit.Models,
            Stats = UnitStats(unit.Stats),
            Weapons = [.. weapons.Select(Profile)],
            Swaps = unit.Sheet.Swaps,
            Core = [.. unit.Sheet.Core.Select(KeywordLibrary.Explain)],
            Abilities = [.. unit.Sheet.Abilities.Select(a => new GetUnit.Ability(a.Name, a.Text, army.Notes.Abilities.GetValueOrDefault(a.Name)))],
        };
    }

    private static IReadOnlyList<GetUnit.StatLine> UnitStats(Stats stats)
    {
        List<GetUnit.StatLine> result =
        [
            new("M", $"{stats.Move}\"", T("How far it moves.", "Cuánto se mueve.")),
            new("T", $"{stats.Toughness}", T("How hard it is to wound.", "Qué tan difícil es herirla.")),
            new("SV", $"{stats.Save}+", T("The roll to stop a wound.", "La tirada para detener una herida.")),
        ];
        if (stats.Invulnerable is { } invulnerable)
            result.Add(new("INV", $"{invulnerable}+", T("A save that ignores AP.", "Una salvación que ignora el AP.")));
        result.AddRange([
            new("W", $"{stats.Wounds}", T("Wounds each model can lose.", "Heridas que puede perder cada miniatura.")),
            new("LD", $"{stats.Leadership}+", T("The roll to keep its nerve.", "La tirada para mantener la calma.")),
            new("OC", $"{stats.Control}", T("Its share of control over an objective.", "Su parte del control de un objetivo.")),
        ]);
        return result;
    }

    private static GetUnit.Profile Profile(Weapon weapon)
    {
        List<GetUnit.StatLine> stats = [];
        if (!weapon.Melee) stats.Add(new(T("Range", "Alcance"), $"{weapon.Range}\"", T("How far it can shoot.", "Hasta dónde puede disparar.")));
        stats.Add(new("A", weapon.RolledAttacks ?? $"{weapon.Attacks}", T("Attack dice per weapon.", "Dados de ataque por arma.")));
        if (!weapon.Torrent) stats.Add(new(weapon.Melee ? "WS" : "BS", $"{weapon.Skill}+", T("The roll needed to hit.", "La tirada necesaria para impactar.")));
        stats.AddRange([
            new("S", $"{weapon.Strength}", T("How easily it wounds.", "Qué tan fácil hiere.")),
            new("AP", weapon.Ap == 0 ? "0" : $"-{weapon.Ap}", T("How much it worsens armor saves.", "Cuánto empeora las salvaciones de armadura.")),
            new("D", weapon.RolledDamage ?? $"{weapon.Damage}", T("Wounds lost per attack that gets through.", "Heridas perdidas por ataque que pasa.")),
        ]);
        var attacks = weapon.RolledAttacks ?? $"{weapon.Attacks}";
        var dice = weapon switch
        {
            { Count: > 1, RolledAttacks: null, Attacks: 1 } => T($"{weapon.Count} of them roll 1 die each.", $"{weapon.Count} de ellas tiran 1 dado cada una."),
            { Count: > 1 } => T($"{weapon.Count} of them roll {attacks} dice each.", $"{weapon.Count} de ellas tiran {attacks} dados cada una."),
            { RolledAttacks: null, Attacks: 1 } => T("It rolls 1 die.", "Tira 1 dado."),
            _ => T($"It rolls {attacks} dice.", $"Tira {attacks} dados."),
        };
        var hits = weapon.Torrent ? T("Every attack hits", "Cada ataque impacta") : T($"A {weapon.Skill} or more hits", $"Un {weapon.Skill} o más impacta");
        var words = weapon.Melee ? T($"{dice} {hits}.", $"{dice} {hits}.") : T($"{dice} {hits}, up to {weapon.Range}\" away.", $"{dice} {hits}, hasta a {weapon.Range}\".");
        return new GetUnit.Profile(weapon.Name, weapon.Count, words)
        {
            Melee = weapon.Melee,
            Stats = stats,
            Keywords = [.. weapon.Abilities.Select(KeywordLibrary.Explain)],
            Against = Against(weapon),
            NotCounted = [.. weapon.Abilities.Where(a => Omitted.Any(o => a.Equals(o, StringComparison.OrdinalIgnoreCase)
                || a.StartsWith(o + " ", StringComparison.OrdinalIgnoreCase)
                || a.StartsWith(o + ":", StringComparison.OrdinalIgnoreCase)
                || (o == "ANTI" && a.Replace('‑', '-').StartsWith("ANTI-", StringComparison.OrdinalIgnoreCase))))],
        };
    }

    private static IReadOnlyList<GetUnit.Against> Against(Weapon weapon)
    {
        var targets = new Target[]
        {
            LightInfantry,
            ArmoredSquad,
            new(T("Heavy infantry: T5 SV2+ INV4+ W3, 5 models", "Infantería pesada: T5 SV2+ INV4+ W3, 5 miniaturas"), 5, new(0, 5, 2, 3, 0, 0, 4)),
            BigVehicle,
        };
        var damage = targets.Select(t => Math.Round(Damage(weapon, t), 1)).ToArray();
        var best = damage.Max();
        var bestIndex = best > 0 ? Array.IndexOf(damage, best) : -1;
        return [.. targets.Select((t, i) => new GetUnit.Against(t.Name, damage[i], i == bestIndex))];
    }

    internal static double Damage(Weapon weapon, Target target)
    {
        if (!Readable(weapon)) return 0;
        if (weapon.Abilities.FirstOrDefault(a => a.StartsWith("HUNTER:", StringComparison.Ordinal)) is { } hunter && !Allows(hunter, target.Stats)) return 0;
        var attacks = Outcomes(weapon.RolledAttacks, weapon.Attacks).Sum(o => o.Key * o.Value);
        var harm = Outcomes(weapon.RolledDamage, weapon.Damage);
        var dice = (attacks + weapon.Blast * (target.Models / 5)) * Math.Max(1, weapon.Count);
        var hits = weapon.Torrent ? 1 : Chance(weapon.Skill) + (weapon.SustainedHits + ExtraHits(weapon, target.Stats)) / 6.0;
        var wound = Chance(WoundDeck.Needed(weapon.Strength, target.Stats.Toughness));
        if (weapon.TwinLinked) wound += (1 - wound) * wound;
        var save = SaveDeck.Needed(new(target.Stats.Save, weapon.Ap, target.Stats.Invulnerable));
        return dice * hits * wound * (save is { } needed ? 1 - Chance(needed) : 1)
            * harm.Sum(o => Math.Min(o.Key, target.Stats.Wounds) * o.Value);
    }

    /// <summary>Sustained Hits that only work against some targets. The plain kind is already in the weapon.</summary>
    private static int ExtraHits(Weapon weapon, Stats target) =>
        weapon.Abilities.Select(a => LimitedHits().Match(a)).FirstOrDefault(m => m.Success) is { } limited && Allows(limited.Value, target)
            ? int.Parse(limited.Groups["hits"].Value, CultureInfo.InvariantCulture)
            : 0;

    /// <summary>"X: MONSTER/VEHICLE" is only for those, "X: NON-MONSTER/VEHICLE" for all others. Of our targets, one is a vehicle.</summary>
    private static bool Allows(string ability, Stats target)
    {
        var words = ability[(ability.IndexOf(':') + 1)..].Trim();
        var not = words.StartsWith("NON-", StringComparison.Ordinal);
        var named = (not ? words[4..] : words).Split('/').Contains(target == Vehicle ? "VEHICLE" : "INFANTRY");
        return named != not;
    }

    private static double Chance(int needed) => (7 - needed) / 6.0;

    private static bool Readable(string? rolled) => rolled is null || Roll().IsMatch(rolled);

    private static bool Readable(Weapon weapon) =>
        Readable(weapon.RolledAttacks) && Readable(weapon.RolledDamage) && (weapon.Torrent || weapon.Skill is >= 2 and <= 6);

    /// <summary>Every number a printed value can give, with its chance: "D3+3" is 4, 5 or 6. A plain number is only itself.</summary>
    private static Dictionary<int, double> Outcomes(string? rolled, int plain)
    {
        if (rolled is null) return new() { [plain] = 1 };

        var roll = Roll().Match(rolled);
        int Part(string name, int missing) => int.TryParse(roll.Groups[name].Value, CultureInfo.InvariantCulture, out var number) ? number : missing;
        var (dice, sides) = (Part("count", 1), Part("sides", 6));

        Dictionary<int, double> sums = new() { [Part("offset", 0)] = 1 };
        for (var die = 0; die < dice; die++)
        {
            sums = sums.SelectMany(sum => Enumerable.Range(1, sides).Select(face => (Sum: sum.Key + face, Chance: sum.Value / sides)))
                .GroupBy(s => s.Sum).ToDictionary(g => g.Key, g => g.Sum(s => s.Chance));
        }

        return sums;
    }

    [GeneratedRegex(@"^SUSTAINED HITS (?<hits>\d): .+$")]
    private static partial Regex LimitedHits();

    [GeneratedRegex(@"^(?<count>\d?)D(?<sides>[36])(?<offset>[+-]\d+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Roll();
}
