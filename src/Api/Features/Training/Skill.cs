namespace Api.Features.Training;

/// <param name="Lesson">The lesson that explains this skill step by step.</param>
/// <param name="Help">How to work out the answer, shown on request during a drill.</param>
public sealed record Skill(string Id, string Name, string Pitch, string Lesson, string Help)
{
    /// <summary>In the order a beginner should learn them.</summary>
    public static readonly IReadOnlyList<Skill> All =
    [
        new("turn", "Turn flow", "Know what your unit may do next.", "turn",
            "Say the phases in order: Command, Movement, Shooting, Charge, Fight. Then ask what the unit already did this turn. Moving fast or running away costs something later."),
        new("move", "Movement", "How far, through what, and how close together.", "move",
            "Start with the number after M. An advance adds one die. Then check three things: a mate within 2\", all within 9\", and more than 2\" away from enemies."),
        new("hit", "Hit rolls", "Read the shot, then the cover.", "shoot",
            "Look at the skill of the weapon. That number or more hits. If the target is in cover, make the number one higher."),
        new("wound", "Wound rolls", "Strength against Toughness, by reflex.", "shoot",
            "Compare S with T. Equal is 4+. Higher is 3+, and double or more is 2+. Lower is 5+, and half or less is 6+."),
        new("save", "Save rolls", "Armour, AP and the save that ignores it.", "shoot",
            "Add the AP to the Save: 3+ against AP -1 becomes 4+. If that is worse than the invulnerable save, use the invulnerable save. More than 6 means no save."),
        new("charge", "Charging", "Two dice, one distance.", "charge",
            "You roll two dice and add them. The total must reach the whole distance. Seven is the most common total: below it you usually make it, above it you usually do not."),
        new("fight", "Fighting", "Who hits first, and who hits back.", "fight",
            "The order is: both sides step closer, chargers fight, then players take turns, then both sides step again."),
        new("control", "Objectives", "Count control and take the ground.", "objective",
            "For each side, multiply the models by their OC. Battle-shocked units count as zero. The higher total wins, and a tie belongs to nobody."),
        new("stratagem", "Stratagems", "The right trick at the right moment.", "stratagems",
            "Ask two things: whose turn is it, and which phase is it? That leaves only one or two stratagems to choose from."),
        new("opening", "First turn", "Safe, and close to objectives.", "first-turn",
            "Objectives before kills. To know if you are safe, add 12\" to the Move of the enemy: that is as far as it can move and charge."),
    ];
}
