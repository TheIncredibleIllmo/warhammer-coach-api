using Api.Common;
using Api.Features.Armies;

namespace Api.Features.Opponents;

/// <summary>The enemy armies of the library: <c>opponents/*/army-lists/*.txt</c> and the <c>datasheets</c> beside it.</summary>
public static class OpponentFolder
{
    /// <summary>Always at least one: without usable texts, it is the practice opponent.</summary>
    public static IReadOnlyList<Opponent> Load(LibraryTexts texts)
    {
        var lists = texts.All
            .Where(file => Path.GetExtension(file.Name) == ".txt" && file.Folder.Split('/') is ["opponents", { Length: > 0 }, "army-lists"])
            .GroupBy(file => file.Folder.Split('/')[1])
            .OrderBy(group => group.Key, StringComparer.Ordinal);
        List<Opponent> opponents = [];
        foreach (var group in lists)
        {
            var id = group.Key;
            var sheets = texts.In($"opponents/{id}/datasheets")
                .Select(file => DatasheetReader.Read(file.Body)).OfType<Unit>().ToArray();
            var army = ArmyListReader.Read(group.First().Body, sheets);
            if (army.Units.Count > 0)
                opponents.Add(new(id, army.Name, army.Units) { Plays = EnemyGuide.Plays(id) });
        }

        return opponents.Count > 0 ? opponents : [PracticeOpponent.Opponent];
    }
}
