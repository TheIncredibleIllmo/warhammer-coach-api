using System.Text.Json;
using Api.Common;
using Api.Features.Armies;

namespace Api.Features.Battlefield;

/// <summary>
/// Reads <c>core-rules/battlefield.json</c>, in Spanish <c>battlefield.es.json</c> first. It is written by hand from the
/// mission cards and the table maps, so it stays in the library.
/// </summary>
public sealed class BattlefieldBook(Library library)
{
    /// <summary>The middle of an Incursion table of 44 by 60 inches.</summary>
    public static readonly (double X, double Y) Middle = (22, 30);

    private static readonly JsonSerializerOptions Strict =
        new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true };

    private sealed record Content(
        Dictionary<string, string> Names,
        IReadOnlyList<MatchupEntry> Matchups,
        IReadOnlyList<GetBattlefield.Secondary> Secondaries);

    private sealed record MatchupEntry(string Yours, string Opponent, string Mission)
    {
        public required IReadOnlyList<GetBattlefield.Score> Scoring { get; init; }

        public GetUnit.Example? Example { get; init; }

        public required IReadOnlyList<TableEntry> Tables { get; init; }
    }

    private sealed record TableEntry(string Deployment, string Map)
    {
        public double[]? Home { get; init; }

        public string Id => Path.GetFileNameWithoutExtension(Map);
    }

    public async Task<GetBattlefield.Response> ForAsync(Army army, CancellationToken ct)
    {
        var content = await ReadAsync(ct);
        if (content is null) return GetBattlefield.Response.Nothing;

        var matchups = content.Matchups
            .Where(m => string.Equals(m.Yours, army.Disposition, StringComparison.OrdinalIgnoreCase))
            .Select(m => new GetBattlefield.Matchup(m.Opponent, m.Mission)
            {
                Scoring = m.Scoring,
                Example = m.Example,
                Tables = [.. m.Tables.Select(t => DescribeTable(t, army.Units))],
            }).ToArray();
        var disposition = matchups.Length == 0 ? null : content.Names
            .FirstOrDefault(n => string.Equals(n.Key, army.Disposition, StringComparison.OrdinalIgnoreCase)).Value;
        return new(disposition, matchups, content.Secondaries);
    }

    /// <summary>Only a map that the file names is ever opened.</summary>
    public async Task<Result<byte[]>> MapAsync(string id, CancellationToken ct)
    {
        var content = await ReadAsync(ct);
        var table = content?.Matchups.SelectMany(m => m.Tables).FirstOrDefault(t => t.Id == id);
        return table is null ? Library.Missing : await library.OpenAsync(table.Map, ct);
    }

    private async Task<Content?> ReadAsync(CancellationToken ct)
    {
        var texts = await library.ReadAsync(ct);
        string[] names = IsSpanish ? ["battlefield.es.json", "battlefield.json"] : ["battlefield.json"];
        foreach (var name in names)
        {
            var text = texts.Find($"core-rules/{name}");
            if (text is not null && Read(text) is { } content) return content;
        }

        return null;
    }

    private static Content? Read(string json)
    {
        try
        {
            var content = JsonSerializer.Deserialize<Content>(json, Strict);
            if (content is null || content.Names.Values.Any(name => name is null) ||
                content.Matchups.Any(m => m is null || m.Scoring.Any(s => s is null) || m.Tables.Any(t => t is null)) ||
                content.Secondaries.Any(s => s is null || s.Scoring.Any(score => score is null))) return null;

            return content;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static GetBattlefield.Table DescribeTable(TableEntry table, IReadOnlyList<Unit> units)
    {
        var home = table.Home;
        if (home is not [>= 0 and <= 44, >= 0 and <= 60])
            return new(table.Deployment, table.Id, null) { Reach = [] };

        var dx = home[0] - Middle.X;
        var dy = home[1] - Middle.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        return new(table.Deployment, table.Id, Math.Round(distance, 1))
        {
            Reach = [.. units.Where(u => u.Stats.Move > 0).DistinctBy(u => u.Name)
                .Select(u => new GetBattlefield.Reach(u.Name, u.Stats.Move, (int)Math.Ceiling(distance / u.Stats.Move)))],
        };
    }
}
