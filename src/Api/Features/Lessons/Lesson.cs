using Api.Features.Armies;
using Api.Features.Lessons.Content;

namespace Api.Features.Lessons;

/// <param name="Drill">The drill that repeats this lesson, if there is one.</param>
public sealed record Lesson(string Id, string Title, string Pitch, string? Drill)
{
    public required Func<Scene, IEnumerable<Step>> Steps { get; init; }

    /// <summary>The units on stage: yours first, then the enemy.</summary>
    public Func<Scene, IReadOnlyList<Unit>> Cast { get; init; } = _ => [];

    /// <summary>Set when the player may choose who attacks whom: true for melee, false for shooting.</summary>
    public bool? Melee { get; init; }

    /// <summary>In the order a beginner should take them.</summary>
    public static readonly IReadOnlyList<Lesson> All =
    [
        new("unit", "Meet your unit", "Read a datasheet, one number at a time.", null) { Steps = UnitLesson.Steps, Cast = s => [s.Holder] },
        new("setup", "Before the battle", "Mission, table, and who puts down units first.", null) { Steps = SetupLesson.Steps },
        new("turn", "How a turn works", "Five phases, always in the same order.", "turn") { Steps = TurnLesson.Steps },
        new("command", "Command phase", "Collect your point and test your nerve.", "turn") { Steps = CommandLesson.Steps, Cast = s => [s.Holder] },
        new("move", "Movement phase", "Where to go, how far, and what it costs.", "move") { Steps = MoveLesson.Steps, Cast = s => [s.Holder, s.Fighter] },
        new("shoot", "Shooting phase", "One attack, one roll at a time.", "hit") { Steps = ShootLesson.Steps, Cast = Sides, Melee = false },
        new("charge", "Charge phase", "Two dice, one distance. Is it worth it?", "charge") { Steps = ChargeLesson.Steps, Cast = s => [s.Fighter, s.Holder] },
        new("fight", "Fight phase", "Step in, hit, get hit back, step on.", "fight") { Steps = FightLesson.Steps, Cast = Sides, Melee = true },
        new("objective", "Objectives and points", "How matches are really won.", "control") { Steps = ObjectiveLesson.Steps, Cast = s => [s.Holder, s.Fighter] },
        new("stratagems", "Your first stratagems", "Three tricks to start with, and when to use them.", "stratagem") { Steps = StratagemLesson.Steps },
        new("army", "Your army", "What only your army can do.", null) { Steps = s => s.Army.Notes.Steps },
        new("first-turn", "Your first turn", "A plan for every unit in your list.", "opening") { Steps = FirstTurnLesson.Steps },
    ];

    /// <summary>The lesson about the player's own army only exists when there are notes about it.</summary>
    public static IEnumerable<Lesson> For(Army army) => All.Where(l => l.Id != "army" || army.Notes.Steps.Count > 0);

    private static IReadOnlyList<Unit> Sides(Scene scene) => [scene.Attack!.Attacker, scene.Attack.Target];
}
