namespace Api.Features.Training.Decks;

public static class Dice
{
    public static string NoSave => T("No save", "Sin salvación");

    public static readonly IReadOnlyList<string> Targets = ["2+", "3+", "4+", "5+", "6+"];

    public static IReadOnlyList<string> SaveTargets => [.. Targets, NoSave];
}
