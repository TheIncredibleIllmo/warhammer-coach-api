using System.Globalization;
using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Armies;
using Api.Features.Stratagems;

namespace Api.Features.Codex;

/// <summary>Reads <c>codex-detachments.md</c> and <c>points.md</c> of the army's faction. Without them there is nothing to show.</summary>
public static partial class CodexReader
{
    public static GetCodex.Response For(Army army, LibraryTexts texts)
    {
        if (string.IsNullOrWhiteSpace(army.Faction)) return new([], []);
        var files = texts.In(army.Faction);
        var codex = files.FirstOrDefault(f => f.Name.EndsWith("codex-detachments.md", StringComparison.Ordinal));
        if (codex is null) return new([], []);

        var points = files.FirstOrDefault(f => f.Name.EndsWith("points.md", StringComparison.Ordinal));
        var pointSections = Sections(points?.Body ?? "");
        var yours = army.Detachments.ToList();
        List<(GetCodex.Detachment Detachment, int Position)> detachments = [];
        List<GetCodex.Section> armyRules = [];

        foreach (var section in Sections(codex.Body))
        {
            var name = NormalName(section.Name);
            var rule = DetachmentRule().Match(section.Text);
            if (!rule.Success)
            {
                armyRules.Add(new(name, section.Text));
                continue;
            }

            var position = yours.FindIndex(d => d.Equals(name, StringComparison.OrdinalIgnoreCase));
            var beforeStratagems = StratagemsHeading().Split(section.Text, 2);
            var enhancementPoints = ReadPoints(pointSections, name);
            var detachment = new GetCodex.Detachment(name, position >= 0)
            {
                Rule = Explain(rule, army.Notes),
                Enhancements = [.. EnhancementLine().Matches(beforeStratagems[0]).Select(line =>
                {
                    var explained = Explain(line, army.Notes);
                    return new GetCodex.Enhancement(explained,
                        enhancementPoints.TryGetValue(explained.Name, out var cost) ? cost : null);
                })],
                Stratagems = beforeStratagems.Length == 2 ? ReadStratagems(beforeStratagems[1], army) : [],
            };
            detachments.Add((detachment, position >= 0 ? position : int.MaxValue));
        }

        return new([.. detachments.OrderBy(d => d.Position).Select(d => d.Detachment)], armyRules);
    }

    private static IEnumerable<GetCodex.Section> Sections(string text) =>
        SectionBlock().Matches(text.ReplaceLineEndings("\n")).Select(section =>
            new GetCodex.Section(section.Groups["name"].Value.Split("   ")[0].Trim(), section.Groups["text"].Value.Trim()));

    private static Dictionary<string, int> ReadPoints(IEnumerable<GetCodex.Section> sections, string detachment)
    {
        var points = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in sections.Where(s => s.Name.Equals($"Enhancements, {detachment}", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (Match line in PointLine().Matches(section.Text))
            {
                if (int.TryParse(line.Groups["points"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var cost))
                    points.TryAdd(line.Groups["name"].Value.Trim(), cost);
            }
        }
        return points;
    }

    private static GetUnit.Explained Explain(Match line, ArmyNotes notes)
    {
        var name = NormalName(line.Groups["name"].Value.Trim());
        return new(name, notes.Abilities.GetValueOrDefault(name))
        {
            Text = line.Groups["text"].Value.Trim(),
            Example = notes.Examples.GetValueOrDefault(name),
            Weapons = [],
        };
    }

    private static IReadOnlyList<GetCodex.PrintedStratagem> ReadStratagems(string text, Army army)
    {
        List<GetCodex.PrintedStratagem> stratagems = [];
        foreach (var block in BlankLine().Split(text.Trim()))
        {
            var match = StratagemBlock().Match(block.Trim());
            if (!match.Success) continue;

            var when = match.Groups["when"].Value.Trim();
            var target = match.Groups["target"].Value.Trim();
            var effect = match.Groups["effect"].Value.Trim();
            if (when.Length == 0 || target.Length == 0 || effect.Length == 0) continue;

            var name = NormalName(match.Groups["name"].Value.Trim());
            var hasCost = int.TryParse(match.Groups["cost"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var cost);
            var note = army.Notes.Stratagems.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            stratagems.Add(new(name, hasCost ? cost : null, hasCost && !match.Groups["cutOff"].Success)
            {
                When = when,
                Target = target,
                Effect = effect,
                Advice = note is null ? null : ListStratagems.Advise(note, army),
            });
        }
        return stratagems;
    }

    private static string NormalName(string name)
    {
        if (name.Any(char.IsLower)) return name;
        return NameWord().Replace(name.ToLowerInvariant(), word => word.Index > 0 &&
            word.Value is "a" or "an" or "and" or "for" or "from" or "in" or "of" or "on" or "the" or "to" or "with"
                ? word.Value
                : char.ToUpperInvariant(word.Value[0]) + word.Value[1..]);
    }

    [GeneratedRegex(@"^## (?<name>[^\n]+)\n?(?<text>.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex SectionBlock();

    [GeneratedRegex(@"^Detachment rule, (?<name>[^:\n]+):(?<text>[^\n]*)", RegexOptions.Multiline)]
    private static partial Regex DetachmentRule();

    [GeneratedRegex(@"^- (?<name>[^:\n]+):(?<text>[^\n]*)", RegexOptions.Multiline)]
    private static partial Regex EnhancementLine();

    [GeneratedRegex(@"^Stratagems[ \t]*$", RegexOptions.Multiline)]
    private static partial Regex StratagemsHeading();

    [GeneratedRegex(@"^(?<name>[^:\n]+):[ \t]*(?<points>[0-9]+)[ \t]*$", RegexOptions.Multiline)]
    private static partial Regex PointLine();

    [GeneratedRegex(@"\n(?:[ \t]*\n)+")]
    private static partial Regex BlankLine();

    [GeneratedRegex(@"\A(?<name>[^\n]+),[ \t]*(?<cost>[0-9]*)[ \t]*CP(?<cutOff> \(cut off\))?[ \t]*\nWhen:(?<when>.*?)\nTarget:(?<target>.*?)\nEffect:(?<effect>.*)\z", RegexOptions.Singleline)]
    private static partial Regex StratagemBlock();

    [GeneratedRegex(@"\p{L}+(?:['’]\p{L}+)*")]
    private static partial Regex NameWord();
}
