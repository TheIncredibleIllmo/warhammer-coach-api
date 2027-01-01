using System.Globalization;
using System.Text.RegularExpressions;
using Api.Common;

namespace Api.Features.Armies;

/// <summary>Works out <see cref="GetSwaps"/> from the datasheets and the printed prices. Anything it cannot read, it leaves out.</summary>
public static partial class SwapAdvice
{
    private sealed record Rule(string? Old, IReadOnlyList<string> Options, int MaxCount)
    {
        public bool PriceUnknown { get; init; }
    }

    private sealed record Choice(string? From, string To, int Count);

    private sealed record Candidate(GetSwaps.Swap Swap, double BestGain);

    /// <param name="prices">The text of the points file of the army's faction. Empty when there is none.</param>
    /// <param name="spare">Points that are still free. Null when the list does not name its limit.</param>
    public static GetSwaps.Response For(Army army, string prices, int? spare)
    {
        if (!army.IsYours) return new(spare, []);

        var swaps = army.Units
            .SelectMany(unit => ForUnit(unit, prices, spare))
            .OrderBy(c => c.Swap.Points is null)
            .ThenByDescending(c => c.BestGain)
            .Select(c => c.Swap)
            .DistinctBy(s => (s.UnitId, s.From, s.To, s.Count))
            .Take(5)
            .ToArray();

        return new(spare, swaps);
    }

    private static IEnumerable<Candidate> ForUnit(Unit unit, string prices, int? spare)
    {
        var rules = ParseRules(unit.Sheet.Swaps, unit.Models);
        if (rules.Count == 0) yield break;

        var unitPrices = ParsePrices(prices, unit.Name);
        var carried = CarriedCounts(unit.Weapons);

        foreach (var rule in rules)
        {
            if (rule.MaxCount <= 0) continue;

            foreach (var (from, to, slots) in PossibleSwaps(rule, carried))
            {
                if (!ValidWeapons(unit.Sheet.Weapons, from, to)) continue;

                var most = from is null ? slots : Math.Min(slots, OptionCount(from, carried));
                var unitPrice = rule.PriceUnknown ? null : UnitPrice(new(from, to, most), rule.Old, unitPrices);
                if (Affordable(most, unitPrice, spare) is not { } deal) continue;

                if (BuildCandidate(unit, new(from, to, deal.Count), deal.Points) is { } candidate)
                    yield return candidate;
            }
        }
    }

    private static IReadOnlyList<Rule> ParseRules(IReadOnlyList<string> swaps, int models)
    {
        var hasLeader = swaps.Any(s => LeaderRule().IsMatch(FirstLine(s)));
        List<Rule> rules = [];
        foreach (var text in swaps)
        {
            if (ParseRule(text, models, hasLeader) is { } rule)
                rules.Add(rule);
        }
        return rules;
    }

    private static Rule? ParseRule(string text, int models, bool hasLeader)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0) return null;

        var head = lines[0];
        var options = lines.Skip(1)
            .Where(l => l.StartsWith('-'))
            .Select(l => CleanOption(l[1..]))
            .Where(o => o.Length > 0)
            .ToArray();

        if (LeaderRule().Match(head) is { Success: true } leader && options.Length > 0)
            return new(leader.Groups["old"].Value.Trim(), options, 1) { PriceUnknown = true };

        if (OneInNRule().Match(head) is { Success: true } oneInN && options.Length > 0)
        {
            var n = int.Parse(oneInN.Groups["n"].Value, CultureInfo.InvariantCulture);
            return n > 0 ? new(oneInN.Groups["old"].Value.Trim(), options, models / n) : null;
        }

        if (AnyNumberRule().Match(head) is { Success: true } any)
            return new(any.Groups["old"].Value.Trim(), [CleanOption(any.Groups["opt"].Value)], hasLeader ? Math.Max(0, models - 1) : models);

        if (ReplaceSingleRule().Match(head) is { Success: true } single)
            return new(single.Groups["old"].Value.Trim(), [CleanOption(single.Groups["opt"].Value)], 1);

        if (EquipSingleRule().Match(head) is { Success: true } equip)
            return new(null, [CleanOption(equip.Groups["opt"].Value)], 1);

        return null;
    }

    private static IEnumerable<(string? From, string To, int Slots)> PossibleSwaps(Rule rule, IReadOnlyDictionary<string, int> carried)
    {
        var carriedOptions = rule.Options.Where(o => OptionCount(o, carried) > 0).ToArray();

        if (carriedOptions.Length == 0)
        {
            if (rule.Old is not null && OptionCount(rule.Old, carried) == 0) yield break;
            foreach (var option in rule.Options)
                yield return (rule.Old, option, rule.MaxCount);
            yield break;
        }

        var taken = carriedOptions.Sum(o => OptionCount(o, carried));
        // More than the rule allows: some come from another rule, so there is no telling which.
        if (taken > rule.MaxCount) yield break;

        foreach (var current in carriedOptions)
        {
            var count = OptionCount(current, carried);
            if (rule.Old is not null)
                yield return (current, rule.Old, count);
            foreach (var option in rule.Options.Where(o => !o.Equals(current, StringComparison.OrdinalIgnoreCase)))
                yield return (current, option, count);
        }

        // Slots that nobody has taken yet still hold the old weapon.
        var free = rule.MaxCount - taken;
        if (free > 0 && rule.Old is not null && OptionCount(rule.Old, carried) > 0)
        {
            foreach (var option in rule.Options)
                yield return (rule.Old, option, free);
        }
    }

    private static int OptionCount(string option, IReadOnlyDictionary<string, int> carried) =>
        SplitWeapons(option).Min(w => carried.GetValueOrDefault(w, 0));

    private static IReadOnlyDictionary<string, int> CarriedCounts(IReadOnlyList<Weapon> weapons)
    {
        Dictionary<string, int> counts = new(StringComparer.OrdinalIgnoreCase);
        foreach (var weapon in weapons)
        {
            var name = BaseName(weapon.Name);
            counts[name] = Math.Max(counts.GetValueOrDefault(name, 0), weapon.Count);
        }
        return counts;
    }

    private static bool ValidWeapons(IReadOnlyList<Weapon> sheetWeapons, string? from, string to)
    {
        var toProfiles = ProfilesForSide(sheetWeapons, to);
        if (toProfiles is null) return false;

        if (from is null) return true;

        var fromProfiles = ProfilesForSide(sheetWeapons, from);
        if (fromProfiles is null) return false;

        var toMelee = toProfiles.SelectMany(p => p).Select(w => w.Melee).Distinct().ToArray();
        var fromMelee = fromProfiles.SelectMany(p => p).Select(w => w.Melee).Distinct().ToArray();
        // The same kinds on both sides: shooting and fighting happen in different phases.
        return toMelee.ToHashSet().SetEquals(fromMelee);
    }

    private static IReadOnlyList<Weapon[]>? ProfilesForSide(IReadOnlyList<Weapon> sheetWeapons, string side)
    {
        var names = SplitWeapons(side);
        List<Weapon[]> result = new(names.Count);
        foreach (var name in names)
        {
            var matching = sheetWeapons.Where(w => BaseName(w.Name).Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matching.Length == 0) return null;
            result.Add(matching);
        }
        return result;
    }

    private static int? UnitPrice(Choice choice, string? old, IReadOnlyDictionary<string, int> prices)
    {
        var newCost = PriceOf(choice.To, old, prices);
        var oldCost = PriceOf(choice.From, old, prices);
        return newCost is { } n && oldCost is { } o ? n - o : null;
    }

    private static int? PriceOf(string? weapon, string? old, IReadOnlyDictionary<string, int> prices) =>
        weapon is null || (old is not null && weapon.Equals(old, StringComparison.OrdinalIgnoreCase)) ? 0
        : prices.TryGetValue(weapon, out var cost) ? cost
        : null;

    private static (int Count, int? Points)? Affordable(int maxCount, int? unitPrice, int? spare)
    {
        if (unitPrice is null) return (1, null);
        if (spare is null) return (1, unitPrice.Value);
        if (unitPrice <= 0) return (maxCount, maxCount * unitPrice.Value);

        var count = Math.Min(maxCount, spare.Value / unitPrice.Value);
        return count > 0 ? (count, count * unitPrice.Value) : null;
    }

    private static Candidate? BuildCandidate(Unit unit, Choice choice, int? points)
    {
        var fromProfiles = choice.From is null ? null : ProfilesForSide(unit.Sheet.Weapons, choice.From);
        var toProfiles = ProfilesForSide(unit.Sheet.Weapons, choice.To)!;

        (UnitGuide.Target Target, string Label)[] targets =
        [
            (UnitGuide.LightInfantry, T("a crowd of light soldiers", "una multitud de soldados ligeros")),
            (UnitGuide.ArmoredSquad, T("an armored squad", "una escuadra blindada")),
            (UnitGuide.BigVehicle, T("a big vehicle", "un vehículo grande")),
        ];

        List<GetSwaps.Change> changes = new(targets.Length);
        foreach (var (target, label) in targets)
        {
            var before = fromProfiles is null ? 0 : Math.Round(SideDamage(fromProfiles, choice.Count, target), 1);
            var after = Math.Round(SideDamage(toProfiles, choice.Count, target), 1);
            changes.Add(new(label, before, after, target.Wounds));
        }

        if (!changes.Any(c => c.After > c.Before)) return null;

        var notCounted = (fromProfiles ?? [])
            .Concat(toProfiles)
            .SelectMany(p => p)
            .SelectMany(UnitGuide.NotCounted)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var swap = new GetSwaps.Swap(unit.Id, unit.Name, choice.From is null ? null : Said(choice.From), Said(choice.To), choice.Count)
        {
            Points = points,
            Changes = changes,
            Why = Describe(changes),
            Careful = [.. toProfiles.SelectMany(Careful)],
            NotCounted = notCounted,
        };

        return new(swap, changes.Max(c => (c.After - c.Before) / c.Of));
    }

    private static IEnumerable<string> Careful(Weapon[] profiles)
    {
        var name = BaseName(profiles[0].Name);
        bool Has(string ability) => profiles.Any(p => p.Abilities.Contains(ability, StringComparer.OrdinalIgnoreCase));

        if (Has("ONE SHOT")) yield return T($"You can fire the {name} only once in the whole battle.", $"Solo puedes disparar {name} una vez en toda la batalla.");
        if (Has("HAZARDOUS")) yield return T($"The {name} can hurt your own unit when you use it.", $"{name} puede herir a tu propia unidad cuando la usas.");
    }

    private static double SideDamage(IReadOnlyList<Weapon[]> profiles, int count, UnitGuide.Target target) =>
        profiles.Sum(group => group.Max(w => UnitGuide.Damage(w with { Count = count }, target)));

    /// <summary>Weapon names stay as printed, only the word between two of them is translated.</summary>
    private static string Said(string weapons) => weapons.Replace(" and 1 ", T(" and 1 ", " y 1 "), StringComparison.Ordinal);

    private static string Describe(IReadOnlyList<GetSwaps.Change> changes)
    {
        var better = changes.Where(c => c.After > c.Before).Select(c => c.Target).ToArray();
        var worse = changes.Where(c => c.After < c.Before).Select(c => c.Target).ToArray();

        List<string> parts = [];
        if (better.Length > 0)
            parts.Add(T($"Better against {JoinNames(better)}.", $"Mejor contra {JoinNames(better)}."));
        if (worse.Length > 0)
            parts.Add(T($"Worse against {JoinNames(worse)}.", $"Peor contra {JoinNames(worse)}."));

        return string.Join(" ", parts);
    }

    private static string JoinNames(string[] names) => names.Length switch
    {
        1 => names[0],
        2 => $"{names[0]} {T("and", "y")} {names[1]}",
        _ => $"{string.Join(", ", names[..^1])} {T("and", "y")} {names[^1]}",
    };

    private static IReadOnlyDictionary<string, int> ParsePrices(string prices, string unitName)
    {
        Dictionary<string, int> result = new(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(prices)) return result;

        var header = $"## {unitName} weapon options";
        var inSection = false;
        foreach (var raw in prices.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('#'))
            {
                if (inSection) break;
                inSection = line.Equals(header, StringComparison.OrdinalIgnoreCase);
                continue;
            }
            if (!inSection || line.Length == 0) continue;

            var colon = line.IndexOf(':');
            if (colon <= 0) continue;

            var name = line[..colon].Trim();
            var rest = line[(colon + 1)..].Trim();
            if (rest.Length == 0) continue;

            if (rest.StartsWith("no cost", StringComparison.OrdinalIgnoreCase))
                result[name] = 0;
            else if (LeadingInt().Match(rest) is { Success: true } match)
                result[name] = int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
        }
        return result;
    }

    private static string FirstLine(string text)
    {
        var nl = text.IndexOf('\n');
        return (nl >= 0 ? text[..nl] : text).Trim();
    }

    private static string CleanOption(string raw)
    {
        var withoutNote = Note().Replace(raw, "").Trim();
        return withoutNote.StartsWith("1 ", StringComparison.Ordinal) ? withoutNote[2..].Trim() : withoutNote;
    }

    private static IReadOnlyList<string> SplitWeapons(string option) =>
        [.. AndSplit().Split(option).Select(p =>
        {
            var s = p.Trim();
            return s.StartsWith("1 ", StringComparison.Ordinal) ? s[2..].Trim() : s;
        })];

    private static string BaseName(string name) =>
        name.IndexOf(" - ", StringComparison.Ordinal) is >= 0 and var idx ? name[..idx] : name;

    [GeneratedRegex(@"^the .+? can have their (?<old>.+?) replaced with one of the following:?$", RegexOptions.IgnoreCase)]
    private static partial Regex LeaderRule();

    [GeneratedRegex(@"^any number of .+? models can each have their (?<old>.+?) replaced with (?<opt>.+?)\.?$", RegexOptions.IgnoreCase)]
    private static partial Regex AnyNumberRule();

    [GeneratedRegex(@"^for every (?<n>\d+) models in this unit, 1 .+? model can have their (?<old>.+?) replaced with one of the following:?$", RegexOptions.IgnoreCase)]
    private static partial Regex OneInNRule();

    [GeneratedRegex(@"^this model's (?<old>.+?) can be replaced with (?<opt>.+?)\.?$", RegexOptions.IgnoreCase)]
    private static partial Regex ReplaceSingleRule();

    [GeneratedRegex(@"^this model can be equipped with (?<opt>.+?)\.?$", RegexOptions.IgnoreCase)]
    private static partial Regex EquipSingleRule();

    [GeneratedRegex(@"\s*\([^)]*\)")]
    private static partial Regex Note();

    [GeneratedRegex(@"\s+and\s+", RegexOptions.IgnoreCase)]
    private static partial Regex AndSplit();

    [GeneratedRegex(@"^(?<n>\d+)\b")]
    private static partial Regex LeadingInt();
}
