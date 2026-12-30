namespace Api.Features.Training.Decks;

public static class Dice
{
    public const string NoSave = "No save";

    public static readonly IReadOnlyList<string> Targets = ["2+", "3+", "4+", "5+", "6+"];

    public static readonly IReadOnlyList<string> SaveTargets = [.. Targets, NoSave];
}
