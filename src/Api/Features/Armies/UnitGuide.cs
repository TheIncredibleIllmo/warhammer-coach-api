using System.Globalization;
using System.Text.RegularExpressions;
using Api.Common;

namespace Api.Features.Armies;

/// <summary>Turns a datasheet into something a beginner can read.</summary>
public static partial class UnitGuide
{
    public static Error Missing => Error.NotFound("unit", T("Your army has no such unit.", "Tu ejército no tiene esa unidad."));

    /// <summary>A typical enemy unit to measure damage against.</summary>
    public sealed record Target(string Name, int Models, Stats Stats)
    {
        public IReadOnlyList<string> Keywords { get; init; } = [];

        internal int Wounds => Models * Stats.Wounds;
    }

    public static Target LightInfantry => new(T("Light infantry: T3 SV5+ W1, 10 models", "Infantería ligera: T3 SV5+ W1, 10 miniaturas"), 10, new(0, 3, 5, 1, 0, 0)) { Keywords = ["INFANTRY"] };
    public static Target ArmoredSquad => new(T("Armored squad: T4 SV3+ W2, 5 models", "Escuadra blindada: T4 SV3+ W2, 5 miniaturas"), 5, new(0, 4, 3, 2, 0, 0)) { Keywords = ["INFANTRY"] };
    public static Target BigVehicle => new(T("Big vehicle: T10 SV3+ W12, 1 model", "Vehículo grande: T10 SV3+ W12, 1 miniatura"), 1, new(0, 10, 3, 12, 0, 0)) { Keywords = ["VEHICLE"] };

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
            Explained = Explained(unit, army.Notes),
        };
    }

    /// <summary>Weapons the unit could carry but does not are left out: this page is about what the player owns.</summary>
    private static IReadOnlyList<GetUnit.Explained> Explained(Unit unit, ArmyNotes notes)
    {
        var printed = unit.Sheet.Abilities.Select(a => new GetUnit.Explained(a.Name, notes.Abilities.GetValueOrDefault(a.Name))
        {
            Text = a.Text,
            Weapons = [],
            Example = notes.Examples.GetValueOrDefault(a.Name),
        });
        var core = unit.Sheet.Core.Select(name => FromRules(name, []));
        var weapons = unit.Weapons
            .SelectMany(w => w.Abilities.Select(ability => (Ability: ability, Weapon: w)))
            .GroupBy(x => x.Ability, x => x.Weapon, StringComparer.OrdinalIgnoreCase)
            .Select(g => FromRules(g.Key, [.. g.DistinctBy(w => w.Name)]));
        return [.. printed, .. core, .. weapons];
    }

    private static GetUnit.Explained FromRules(string name, IReadOnlyList<Weapon> weapons)
    {
        var keyword = KeywordLibrary.Explain(name);
        return new(name, keyword.Means)
        {
            Rule = keyword.Rule,
            Weapons = [.. weapons.Select(w => w.Name)],
            Example = KeywordExamples.For(name, weapons.Count > 0 ? weapons[0] : null),
        };
    }

    internal static IReadOnlyList<GetUnit.StatLine> UnitStats(Stats stats)
    {
        List<GetUnit.StatLine> result =
        [
            new("M", $"{stats.Move}\"", T("How far the unit moves.", "Cuánto se mueve la unidad.")),
            new("T", $"{stats.Toughness}", T("How hard it is to wound this unit.", "Qué tan difícil es herir a esta unidad.")),
            new("SV", $"{stats.Save}+", T("The roll to stop a wound.", "La tirada para detener una herida.")),
        ];
        if (stats.Invulnerable is { } invulnerable)
            result.Add(new("INV", $"{invulnerable}+", T("A save that ignores AP.", "Una salvación a la que no le afecta el AP.")));
        result.AddRange([
            new("W", $"{stats.Wounds}", T("Wounds each model can lose.", "Heridas que puede perder cada miniatura.")),
            new("LD", $"{stats.Leadership}+", T("The roll the unit needs to keep its nerve.", "Lo que necesitas tirar para que la unidad no se acobarde.")),
            new("OC", $"{stats.Control}", T("How much each model helps you hold an objective.", "Cuánto te ayuda cada miniatura a controlar un objetivo.")),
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
            new("S", $"{weapon.Strength}", T("How easily this weapon wounds.", "Qué tan fácil es herir con esta arma.")),
            new("AP", weapon.Ap == 0 ? "0" : $"-{weapon.Ap}", T("How much harder it makes armor saves.", "Cuánto dificulta las salvaciones de armadura.")),
            new("D", weapon.RolledDamage ?? $"{weapon.Damage}", T("Wounds the target loses per attack that deals damage.", "Heridas que pierde el blanco por cada ataque que hace daño.")),
        ]);
        var attacks = weapon.RolledAttacks ?? $"{weapon.Attacks}";
        var dice = weapon switch
        {
            { Count: > 1, RolledAttacks: null, Attacks: 1 } => T($"Roll 1 dice for each of the {weapon.Count} weapons.", $"Tira 1 dado por cada una de las {weapon.Count} armas."),
            { Count: > 1 } => T($"Roll {attacks} dice for each of the {weapon.Count} weapons.", $"Tira {attacks} dados por cada una de las {weapon.Count} armas."),
            { RolledAttacks: null, Attacks: 1 } => T("Roll 1 dice.", "Tira 1 dado."),
            _ => T($"Roll {attacks} dice.", $"Tira {attacks} dados."),
        };
        var hits = weapon.Torrent ? T("Every attack hits", "Cada ataque impacta") : T($"You hit on a {weapon.Skill} or more", $"Impactas si sacas {weapon.Skill} o más");
        var words = weapon.Melee ? T($"{dice} {hits}.", $"{dice} {hits}.") : T($"{dice} {hits}, up to {weapon.Range}\" away.", $"{dice} {hits}, hasta a {weapon.Range}\".");
        return new GetUnit.Profile(weapon.Name, weapon.Count, words)
        {
            Melee = weapon.Melee,
            Stats = stats,
            Keywords = [.. weapon.Abilities.Select(KeywordLibrary.Explain)],
            Against = Against(weapon),
            NotCounted = [.. NotCounted(weapon)],
        };
    }

    internal static IEnumerable<string> NotCounted(Weapon weapon) =>
        weapon.Abilities.Where(a => !(a.Equals("LETHAL HITS", StringComparison.OrdinalIgnoreCase) && weapon.Lethal)
            && !(a.Equals("DEVASTATING WOUNDS", StringComparison.OrdinalIgnoreCase) && weapon.Devastating)
            && Omitted.Any(o => a.Equals(o, StringComparison.OrdinalIgnoreCase)
            || a.StartsWith(o + " ", StringComparison.OrdinalIgnoreCase)
            || a.StartsWith(o + ":", StringComparison.OrdinalIgnoreCase)
            || (o == "ANTI" && a.Replace('‑', '-').StartsWith("ANTI-", StringComparison.OrdinalIgnoreCase))));

    /// <summary>False for an ability that names other targets: "ANTI-FLY 2+" or "X: MONSTER/VEHICLE" against infantry.</summary>
    internal static bool CanWork(string ability, Target target) =>
        AntiKeyword().Match(ability) is { Success: true } anti ? target.Keywords.Contains(anti.Groups["keyword"].Value, StringComparer.OrdinalIgnoreCase)
        : !ability.Contains(':') || Allows(ability, target);

    private static IReadOnlyList<GetUnit.Against> Against(Weapon weapon)
    {
        var targets = new Target[]
        {
            LightInfantry,
            ArmoredSquad,
            new(T("Heavy infantry: T5 SV2+ INV4+ W3, 5 models", "Infantería pesada: T5 SV2+ INV4+ W3, 5 miniaturas"), 5, new(0, 5, 2, 3, 0, 0, 4)) { Keywords = ["INFANTRY"] },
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
        if (weapon.Abilities.FirstOrDefault(a => a.StartsWith("HUNTER:", StringComparison.Ordinal)) is { } hunter && !Allows(hunter, target)) return 0;
        var attacks = weapon.RolledAttacks is { } rolledAttacks ? RolledNumber.Parse(rolledAttacks)!.Average : weapon.Attacks;
        var harm = weapon.RolledDamage is { } rolledDamage ? RolledNumber.Parse(rolledDamage)!.Outcomes : new Dictionary<int, double> { [weapon.Damage] = 1 };
        var dice = (attacks + weapon.Blast * (target.Models / 5)) * Math.Max(1, weapon.Count);
        var effective = weapon with { SustainedHits = weapon.SustainedHits + ExtraHits(weapon, target) };
        return dice * Odds.Through(effective, target.Stats)
            * harm.Sum(o => Math.Min(o.Key, target.Stats.Wounds) * o.Value);
    }

    /// <summary>Sustained Hits that only work against some targets. The plain kind is already in the weapon.</summary>
    private static int ExtraHits(Weapon weapon, Target target) =>
        weapon.Abilities.Select(a => LimitedHits().Match(a)).FirstOrDefault(m => m.Success) is { } limited && Allows(limited.Value, target)
            ? int.Parse(limited.Groups["hits"].Value, CultureInfo.InvariantCulture)
            : 0;

    /// <summary>"X: MONSTER/VEHICLE" is only for those, "X: NON-MONSTER/VEHICLE" for all others.</summary>
    private static bool Allows(string ability, Target target)
    {
        var words = ability[(ability.IndexOf(':') + 1)..].Trim();
        var not = words.StartsWith("NON-", StringComparison.Ordinal);
        var named = (not ? words[4..] : words).Split('/').Any(target.Keywords.Contains);
        return named != not;
    }

    private static bool Readable(string? rolled) => rolled is null || RolledNumber.Parse(rolled) is not null;

    private static bool Readable(Weapon weapon) =>
        Readable(weapon.RolledAttacks) && Readable(weapon.RolledDamage) && (weapon.Torrent || weapon.Skill is >= 2 and <= 6);

    [GeneratedRegex(@"^ANTI[-‑](?<keyword>.+?) \d\+$", RegexOptions.IgnoreCase)]
    private static partial Regex AntiKeyword();

    [GeneratedRegex(@"^SUSTAINED HITS (?<hits>\d): .+$")]
    private static partial Regex LimitedHits();
}
