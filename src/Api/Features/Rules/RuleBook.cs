using System.Text;
using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Armies;

namespace Api.Features.Rules;

/// <param name="Paragraphs">The words of the owner's own rulebook, in English. They are read when asked and never kept.</param>
public sealed record Rule(string Section, string Title, IReadOnlyList<string> Paragraphs);

/// <summary>Reads one section of the core rules from the text files on this computer. They never enter the repo.</summary>
public sealed partial class RuleBook(IConfiguration configuration)
{
    public static Error Missing => Error.NotFound("rule", T("Your rules text has no such section. Look it up in your rulebook.", "Tu texto de reglas no tiene esa sección. Búscala en tu reglamento."));

    public Result<Rule> Read(string section)
    {
        if (!SectionNumber().IsMatch(section)) return Missing;

        var folder = Path.Combine(ArmyFolder.Folder(configuration), "core-rules");
        if (!Directory.Exists(folder)) return Missing;

        try
        {
            var files = Directory.EnumerateFiles(folder, "*.txt")
                .Where(file => RuleFile().IsMatch(Path.GetFileName(file)))
                .OrderBy(Path.GetFileName, StringComparer.Ordinal);
            foreach (var file in files)
            {
                if (Find(File.ReadAllText(file), section) is { } rule) return rule;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Missing;
        }

        return Missing;
    }

    /// <summary>Finds a section in the text of a rulebook.</summary>
    public static Rule? Find(string text, string section)
    {
        if (!SectionNumber().IsMatch(section)) return null;

        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var match = Heading().Match(lines[i].Trim());
            if (!match.Success || match.Groups["section"].Value != section) continue;

            return new(section, CleanTitle(match.Groups["title"].Value), ReadParagraphs(lines, i + 1));
        }

        return null;
    }

    private static List<string> ReadParagraphs(string[] lines, int start)
    {
        List<string> paragraphs = [];
        var current = new StringBuilder();
        string? pendingMark = null;

        void Flush()
        {
            if (current.Length == 0) return;
            paragraphs.Add(current.ToString());
            current.Clear();
        }

        for (var i = start; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || SkipLine().IsMatch(line) || ContentsLine().IsMatch(line)) continue;
            // Two columns in the book can put two headings above the text of both. Then this section keeps all of it.
            if (NewPart().IsMatch(line)) break;
            if (Heading().IsMatch(line) && (current.Length > 0 || paragraphs.Exists(p => !Heading().IsMatch(p)))) break;

            if (BulletMark().IsMatch(line))
            {
                pendingMark = line;
                continue;
            }

            if (AllCaps().IsMatch(line))
            {
                Flush();
                paragraphs.Add(line);
                pendingMark = null;
                continue;
            }

            if (pendingMark is not null)
            {
                Flush();
                current.Append(pendingMark).Append(' ').Append(line);
                pendingMark = null;
                continue;
            }

            if (NewParagraph().IsMatch(line) || current.Length == 0)
            {
                Flush();
                current.Append(line);
            }
            else
            {
                current.Append(' ').Append(line);
            }
        }

        Flush();
        return paragraphs;
    }

    private static string CleanTitle(string raw)
    {
        var title = LeadingNoise().Replace(raw, "").Trim();
        if (title.Length == 0 || title.StartsWith('[')) return title;
        title = SectionInTitle().Replace(title, "");
        return string.Concat(title[..1], title[1..].ToLowerInvariant());
    }

    [GeneratedRegex(@"^[0-9]{2}\.[0-9]{2}$")]
    private static partial Regex SectionNumber();

    [GeneratedRegex(@"^[0-9]-.*\.txt$")]
    private static partial Regex RuleFile();

    [GeneratedRegex(@"^(?![▪►])(?<title>[^\p{Ll}]+?)\s+(?<section>[0-9]{2}\.[0-9]{2})(?:\s+\d+CP)?[\p{C}\s]*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^[▪►].+\s+[0-9]{2}\.[0-9]{2}[\p{C}\s]*$")]
    private static partial Regex ContentsLine();

    [GeneratedRegex(@"^(?:\d+|\[PDF page \d+\])$")]
    private static partial Regex SkipLine();

    /// <summary>A page that belongs to no section: worked examples, or the appendix.</summary>
    [GeneratedRegex(@"^(?:RULES APPENDIX|[^\p{Ll}]+ EXAMPLES)$")]
    private static partial Regex NewPart();

    [GeneratedRegex(@"\s[0-9]{2}\.[0-9]{2}")]
    private static partial Regex SectionInTitle();

    [GeneratedRegex(@"^[▪▫►•]$")]
    private static partial Regex BulletMark();

    [GeneratedRegex(@"^(?:[▪▫►•]|\d+\.\s+[^:]+:|\p{Lu}[\p{Lu}\s]+:)")]
    private static partial Regex NewParagraph();

    [GeneratedRegex(@"^[^\p{Ll}]*\p{Lu}[^\p{Ll}]*$")]
    private static partial Regex AllCaps();

    [GeneratedRegex(@"^(?:[\p{C}\s]|\d+\s)*")]
    private static partial Regex LeadingNoise();
}
