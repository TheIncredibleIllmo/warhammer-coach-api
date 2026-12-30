namespace Api.Features.Training;

public sealed record Skill(string Id, string Name, string Pitch)
{
    /// <summary>In the order a beginner should learn them.</summary>
    public static readonly IReadOnlyList<Skill> All =
    [
        new("turn", "Turn flow", "Know what your unit may do next."),
        new("hit", "Hit rolls", "Read the shot, then the cover."),
        new("wound", "Wound rolls", "Strength against Toughness, by reflex."),
        new("save", "Save rolls", "Armour, AP and the save that ignores it."),
        new("control", "Objectives", "Count control and take the ground."),
    ];
}
