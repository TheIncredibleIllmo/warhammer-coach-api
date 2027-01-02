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
        /// <summary>Its numbers in words, for somebody who wonders why a weapon is good or bad against it.</summary>
        internal string Facts
        {
            get
            {
                var size = Models == 1 ? T($"1 model with {Stats.Wounds} wounds", $"1 miniatura con {Stats.Wounds} heridas")
                    : Stats.Wounds == 1 ? T($"{Models} models with 1 wound each", $"{Models} miniaturas con 1 herida cada una")
                    : T($"{Models} models with {Stats.Wounds} wounds each", $"{Models} miniaturas con {Stats.Wounds} heridas cada una");
                var special = Stats.Invulnerable is { } save ? T($", or {save}+ whatever the AP", $", o {save}+ sin importar el AP") : "";
                return T($"{size}. Toughness {Stats.Toughness}, save {Stats.Save}+{special}.", $"{size}. Resistencia {Stats.Toughness}, salvación {Stats.Save}+{special}.");
            }
        }

        public IReadOnlyList<string> Keywords { get; init; } = [];

        internal int Wounds => Models * Stats.Wounds;
    }

    public static Target LightInfantry => new(T("A crowd of light soldiers", "Una multitud de soldados ligeros"), 10, new(0, 3, 5, 1, 0, 0)) { Keywords = ["INFANTRY"] };
    public static Target ArmoredSquad => new(T("An armored squad", "Una escuadra blindada"), 5, new(0, 4, 3, 2, 0, 0)) { Keywords = ["INFANTRY"] };
    public static Target BigVehicle => new(T("A big vehicle", "Un vehículo grande"), 1, new(0, 10, 3, 12, 0, 0)) { Keywords = ["VEHICLE"] };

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
            Weapons = [.. weapons.Select(w => Profile(w, army.Notes))],
            Swaps = unit.Sheet.Swaps,
            Core = [.. unit.Sheet.Core.Select(KeywordLibrary.Explain)],
            Abilities = [.. unit.Sheet.Abilities.Select(a => new GetUnit.Ability(a.Name, a.Text, army.Notes.Abilities.GetValueOrDefault(a.Name)))],
            Explained = Explained(unit, army.Notes),
        };
    }

    /// <summary>The abilities of the unit itself. Those of its weapons stand with each weapon.</summary>
    private static IReadOnlyList<GetUnit.Explained> Explained(Unit unit, ArmyNotes notes) =>
        [.. unit.Sheet.Abilities.Select(a => FromNotes(a.Name, a.Text, notes)), .. unit.Sheet.Core.Select(name => FromRules(name, notes))];

    /// <summary>An ability of the codex: as printed, and in our words when there is a note about it.</summary>
    internal static GetUnit.Explained FromNotes(string name, string printed, ArmyNotes notes)
    {
        var means = notes.Abilities.GetValueOrDefault(name);
        var example = notes.Examples.GetValueOrDefault(name);
        return new(name, means) { Text = printed, Example = example, Words = Glossary.In(notes, means ?? printed, example?.Text) };
    }

    private static GetUnit.Explained FromRules(string name, ArmyNotes notes)
    {
        var (_, means, rule) = KeywordLibrary.Explain(name);
        var example = KeywordExamples.For(name, null);
        return new(name, means) { Rule = rule, Example = example, Words = Glossary.In(notes, means, example?.Text) };
    }

    private static GetUnit.Keyword OnWeapon(string name, Weapon weapon, ArmyNotes notes)
    {
        var keyword = KeywordLibrary.Explain(name);
        var example = KeywordExamples.For(name, weapon);
        return keyword with { Example = example, Words = Glossary.In(notes, keyword.Means, example?.Text) };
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

    private static GetUnit.Profile Profile(Weapon weapon, ArmyNotes notes)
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
        var reach = weapon.Melee ? "" : T($", up to {weapon.Range}\" away", $", hasta a {weapon.Range}\"");
        var words = weapon.Torrent ? SureHits(weapon, attacks) + reach + T(". Roll them all to wound.", ". Tira para herir con todos.")
            : T($"{dice} You hit on a {weapon.Skill} or more", $"{dice} Impactas si sacas {weapon.Skill} o más") + reach + ".";
        if (weapon.Blast > 0)
            words += T(" Against 5 or more models, BLAST adds dice.", " Contra 5 miniaturas o más, BLAST suma dados.");
        return new GetUnit.Profile(weapon.Name, weapon.Count, words)
        {
            Melee = weapon.Melee,
            Weapon = weapon.Parts.Name,
            Mode = weapon.Parts.Mode,
            Stats = stats,
            Keywords = [.. weapon.Abilities.Select(a => OnWeapon(a, weapon, notes))],
            Against = Against(weapon),
            NotCounted = [.. NotCounted(weapon)],
        };
    }

    /// <summary>Torrent has no hit roll, so "roll 3 dice, every attack hits" would send the player to the wrong roll.</summary>
    private static string SureHits(Weapon weapon, string attacks)
    {
        var number = attacks == "1" ? T("1 attack", "1 ataque") : T($"{attacks} attacks", $"{attacks} ataques");
        var each = weapon.Count > 1 ? T($" for each of the {weapon.Count} weapons", $" por cada una de las {weapon.Count} armas") : "";
        return T($"{number}{each}. Every attack hits", $"{number}{each}. Cada ataque impacta");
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
            new(T("A squad in heavy armor", "Una escuadra con armadura pesada"), 5, new(0, 5, 2, 3, 0, 0, 4)) { Keywords = ["INFANTRY"] },
            BigVehicle,
        };
        var outcomes = targets.Select(t => UsualDamage.For(weapon, t)).ToArray();
        var most = outcomes.Max(o => o.Share);
        var best = outcomes.Any(o => o.Lucky > 0) ? Array.FindIndex(outcomes, o => o.Share >= most) : -1;
        return [.. targets.Select((t, i) => new GetUnit.Against(t.Name, t.Facts, Result(outcomes[i], t))
        {
            Strength = (outcomes[i].Usual / (double)(t.Models > 1 ? t.Models : t.Wounds), outcomes[i].Lucky) switch
            {
                (_, 0) => GetUnit.Strength.None,
                (>= 0.5, _) => GetUnit.Strength.Strong,
                (>= 0.25, _) => GetUnit.Strength.Fair,
                _ => GetUnit.Strength.Weak,
            },
            Share = Math.Round(outcomes[i].Share, 3),
            Best = i == best,
        })];
    }

    /// <summary>A single big shot usually misses, and is still the right weapon. So the player also sees what it does with luck.</summary>
    private static string Result(UsualDamage.Outcome outcome, Target target)
    {
        var (usual, lucky, _) = outcome;
        var one = target.Models == 1;
        if (usual > 0)
            return one ? T($"Usually takes {usual} of its {target.Wounds} wounds", $"Normalmente le quita {usual} de sus {target.Wounds} heridas")
                : T($"Usually removes {usual} of {target.Models} models", $"Normalmente elimina {usual} de {target.Models} miniaturas");

        var nothing = one ? T("Usually takes none of its wounds", "Normalmente no le quita ninguna herida") : T("Usually removes nobody", "Normalmente no elimina a nadie");
        if (lucky == 0) return nothing;
        return nothing + (one ? T($". With luck: {lucky} of its {target.Wounds} wounds", $". Con suerte: {lucky} de sus {target.Wounds} heridas")
            : T($". With luck: {lucky} of {target.Models} models", $". Con suerte: {lucky} de {target.Models} miniaturas"));
    }

    /// <summary>The weapon with the abilities that only work against some targets, or null when it may not attack this one.</summary>
    internal static Weapon? Against(Weapon weapon, Target target) =>
        weapon.Abilities.FirstOrDefault(a => a.StartsWith("HUNTER:", StringComparison.Ordinal)) is { } hunter && !Allows(hunter, target) ? null
        : weapon with { SustainedHits = weapon.SustainedHits + ExtraHits(weapon, target) };

    public static double Damage(Weapon weapon, Target target)
    {
        if (!Readable(weapon) || Against(weapon, target) is not { } effective) return 0;
        var attacks = weapon.RolledAttacks is { } rolledAttacks ? RolledNumber.Parse(rolledAttacks)!.Average : weapon.Attacks;
        var harm = weapon.RolledDamage is { } rolledDamage ? RolledNumber.Parse(rolledDamage)!.Outcomes : new Dictionary<int, double> { [weapon.Damage] = 1 };
        var dice = (attacks + weapon.Blast * (target.Models / 5)) * Math.Max(1, weapon.Count);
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

    internal static bool Readable(Weapon weapon) =>
        Readable(weapon.RolledAttacks) && Readable(weapon.RolledDamage) && (weapon.Torrent || weapon.Skill is >= 2 and <= 6);

    [GeneratedRegex(@"^ANTI[-‑](?<keyword>.+?) \d\+$", RegexOptions.IgnoreCase)]
    private static partial Regex AntiKeyword();

    [GeneratedRegex(@"^SUSTAINED HITS (?<hits>\d): .+$")]
    private static partial Regex LimitedHits();
}
