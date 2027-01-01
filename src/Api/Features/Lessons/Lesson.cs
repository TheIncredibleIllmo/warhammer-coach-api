using Api.Common;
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

    /// <summary>The lesson plays a whole turn, rolled before its steps are written.</summary>
    public bool WholeTurn { get; init; }

    /// <summary>The most steps the lesson can have when the dice decide how many.</summary>
    public int? AtMost { get; init; }

    /// <summary>In the order a beginner should take them.</summary>
    public static IReadOnlyList<Lesson> All => Lessons.Value;

    private static readonly PerLanguage<IReadOnlyList<Lesson>> Lessons = new(() =>
    [
        new("unit", T("Meet your unit", "Conoce a tu unidad"), T("Read a datasheet, one number at a time.", "Lee una hoja de datos, un número a la vez."), null) { Steps = UnitLesson.Steps, Cast = s => [s.Holder] },
        new("setup", T("Before the battle", "Antes de la batalla"), T("Mission, table, and who puts down units first.", "Misión, mesa y quién coloca primero sus unidades."), null) { Steps = SetupLesson.Steps },
        new("turn", T("How a turn works", "Cómo funciona un turno"), T("Five phases, always in the same order.", "Cinco fases, siempre en el mismo orden."), "turn") { Steps = TurnLesson.Steps },
        new("command", T("Command phase", "Fase de Mando"), T("Collect your point and test your nerve.", "Recibe tu punto y pon a prueba los nervios."), "turn") { Steps = CommandLesson.Steps, Cast = s => [s.Holder] },
        new("move", T("Movement phase", "Fase de Movimiento"), T("Where to go, how far, and what it costs.", "A dónde ir, cuánto mover y qué te cuesta."), "move") { Steps = MoveLesson.Steps, Cast = s => [s.Holder, s.Fighter] },
        new("shoot", T("Shooting phase", "Fase de Disparo"), T("One attack, one roll at a time.", "Un ataque, una tirada a la vez."), "hit") { Steps = ShootLesson.Steps, Cast = Sides, Melee = false },
        new("charge", T("Charge phase", "Fase de Carga"), T("Two dice, one distance. Is it worth it?", "Dos dados, una distancia. ¿Vale la pena?"), "charge") { Steps = ChargeLesson.Steps, Cast = s => [s.Fighter, s.Holder] },
        new("fight", T("Fight phase", "Fase de Combate"), T("Step in, hit, get hit back, step on.", "Acércate, pega, recibe la respuesta y avanza."), "fight") { Steps = FightLesson.Steps, Cast = Sides, Melee = true },
        new("objective", T("Objectives and points", "Objetivos y puntos"), T("How matches are really won.", "Cómo se ganan de verdad las partidas."), "control") { Steps = ObjectiveLesson.Steps, Cast = s => [s.Holder, s.Fighter] },
        new("stratagems", T("Your first stratagems", "Tus primeras estratagemas"), T("Three tricks to start with, and when to use them.", "Tres trucos para empezar, y cuándo usarlos."), "stratagem") { Steps = StratagemLesson.Steps },
        new("army", T("Your army", "Tu ejército"), T("What only your army can do.", "Lo que solo tu ejército puede hacer."), null) { Steps = s => s.Army.Notes.Steps },
        new("first-turn", T("Your first turn", "Tu primer turno"), T("A plan for every unit in your list.", "Un plan para cada unidad de tu lista."), "opening") { Steps = FirstTurnLesson.Steps },
        new("play-turn", T("Play one turn", "Juega un turno"), T("Move, shoot, charge, fight: one leads to the next.", "Mueve, dispara, carga, combate: una cosa lleva a la otra."), null) { Steps = PlayTurnLesson.Steps, Cast = s => [s.Turn!.Holder, s.Turn.Fighter, s.Turn.Enemy], WholeTurn = true, AtMost = 13 },
    ]);

    public static Error Missing => Error.NotFound("lesson", T("This lesson does not exist.", "Esta lección no existe."));

    /// <summary>
    /// The lesson about the player's own army only exists when there are notes about it,
    /// and the whole turn only when the army can shoot and fight.
    /// </summary>
    public static IEnumerable<Lesson> For(Army army) =>
        All.Where(l => (l.Id != "army" || army.Notes.Steps.Count > 0) && (!l.WholeTurn || Turn.Fits(army)));

    private static IReadOnlyList<Unit> Sides(Scene scene) => [scene.Attack!.Attacker, scene.Attack.Target];
}
