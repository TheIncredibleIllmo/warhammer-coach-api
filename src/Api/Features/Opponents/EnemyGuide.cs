using Api.Features.Armies;
using static Api.Features.Opponents.GetOpponent;

namespace Api.Features.Opponents;

/// <summary>Works out <see cref="GetOpponent"/> from the datasheets of both armies.</summary>
public static class EnemyGuide
{
    private sealed record Attack(Unit Unit, GetPlan.Role Role, bool Melee)
    {
        public required double Damage { get; init; }
    }

    public static Response For(Opponent opponent, Army army)
    {
        var fighters = army.Units.Zip(ArmyPlan.For(army).Jobs)
            .Where(pair => !pair.First.Has("CHARACTER")).ToArray();
        return new(opponent.Id, opponent.Name, opponent.Plays)
        {
            IsReal = opponent.IsReal,
            Units = [.. opponent.Units.Select(Describe)],
        };

        Enemy Describe(Unit unit)
        {
            var danger = DangerOf(unit);
            var target = new UnitGuide.Target(unit.Name, unit.Models, unit.Stats) { Keywords = unit.Keywords };
            return new(opponent.TargetId(unit), unit.Name, unit.Kind)
            {
                Models = unit.Models,
                Wounds = target.Wounds,
                Danger = danger,
                WatchOut = WatchOut(danger),
                Lit = danger switch { Danger.Big => "T", Danger.Fast => "M", Danger.Tough => "W", _ => null },
                Stats = UnitGuide.UnitStats(unit.Stats),
                Answers = Answers(target, fighters),
                Abilities = [.. unit.Sheet.Core.Concat(unit.Sheet.Abilities.Select(a => a.Name)).Distinct(StringComparer.OrdinalIgnoreCase)],
            };
        }
    }

    private static Danger DangerOf(Unit unit) =>
        unit.Has("CHARACTER") && (unit.Has("LEADER") || unit.Sheet.Core.Contains("Leader", StringComparer.OrdinalIgnoreCase)) ? Danger.Leader
        : unit.IsBig ? Danger.Big
        : unit.Weapons.Any(w => w.Count > 0 && w.Range >= 36) ? Danger.FarShot
        : unit.Stats.Move >= 9 ? Danger.Fast
        : unit.Models >= 10 && unit.Stats.Wounds == 1 ? Danger.Crowd
        : Danger.Tough;

    private static IReadOnlyList<Answer> Answers(UnitGuide.Target target, IEnumerable<(Unit Unit, GetPlan.Job Job)> fighters)
    {
        var ranked = fighters.Select(pair => BestAttack(pair.Unit, pair.Job.Role, target))
            .Where(a => a.Damage > 0)
            .OrderByDescending(a => a.Damage)
            .DistinctBy(a => a.Unit.Name, StringComparer.OrdinalIgnoreCase)
            .Take(2).ToArray();
        if (ranked.Length == 0) return [];

        var first = AnswerFor(ranked[0], target);
        if (ranked.Length == 2 && ranked[1].Damage >= ranked[0].Damage / 2)
        {
            var second = AnswerFor(ranked[1], target);
            if (second.NotCounted.Count > 0) return [first, second];
        }
        return [first];
    }

    private static Attack BestAttack(Unit unit, GetPlan.Role role, UnitGuide.Target target)
    {
        var shooting = ArmyPlan.Damage(unit, target, false);
        var fighting = ArmyPlan.Damage(unit, target, true);
        return new(unit, role, fighting > shooting) { Damage = Math.Max(shooting, fighting) };
    }

    private static Answer AnswerFor(Attack attack, UnitGuide.Target target)
    {
        var unit = attack.Unit;
        var weapons = unit.Weapons.Where(w => w.Count > 0 && w.Melee == attack.Melee);
        if (attack.Melee) weapons = weapons.OrderByDescending(w => UnitGuide.Damage(w, target)).Take(1);
        var ready = unit.Ready(attack.Melee).Where(w => w.Count > 0).MaxBy(w => UnitGuide.Damage(w, target));
        return new(unit.Id, unit.Name, attack.Melee)
        {
            Role = attack.Role,
            Wounds = (int)Math.Clamp(Math.Round(attack.Damage), 1, target.Wounds),
            NotCounted = [.. weapons.SelectMany(UnitGuide.NotCounted).Where(a => UnitGuide.CanWork(a, target)).Distinct(StringComparer.OrdinalIgnoreCase)],
            Weapon = ready?.Name,
        };
    }

    private static string WatchOut(Danger danger) => danger switch
    {
        Danger.Leader => T("It can join a squad. Ask your opponent which squad it is with before you attack.",
            "Puede unirse a una escuadra. Antes de atacar, pregúntale a tu rival con qué escuadra está."),
        Danger.Big => T("Small guns hardly hurt it. Save your strongest weapons for it.",
            "Las armas pequeñas casi no le hacen daño. Guarda tus armas más fuertes para ella."),
        Danger.FarShot => T("It can hurt you from far away. Stay out of its sight until you are ready to attack.",
            "Puede hacerte daño desde lejos. Mantente fuera de su vista hasta que puedas atacar."),
        Danger.Fast => T("It can reach you sooner than you expect. Check how far it moves before you leave an objective empty.",
            "Puede alcanzarte antes de lo que esperas. Revisa cuánto mueve antes de dejar solo un objetivo."),
        Danger.Crowd => T("There are many of them, so losing a few hardly slows them down. Use weapons with many attacks.",
            "Son muchos, así que perder unos pocos casi no los frena. Usa armas con muchos ataques."),
        _ => T("Attack this squad until it is gone, then choose the next one. A few models left can still hold an objective.",
            "Ataca a esta escuadra hasta eliminarla, y luego elige la siguiente. Unas pocas miniaturas todavía pueden controlar un objetivo."),
    };

    internal static string Plays(string id) => id switch
    {
        "orks" => T("A big crowd that wants to reach you and fight up close. Make it smaller before it charges.",
            "Una gran multitud que quiere alcanzarte y pelear de cerca. Redúcela antes de que cargue."),
        "necrons" => T("Tough soldiers that can get back up. Finish one squad before you attack the next.",
            "Soldados resistentes que pueden volver a levantarse. Acaba con una escuadra antes de atacar a la siguiente."),
        "chaos-space-marines" => T("Well-armored soldiers, dangerous from far away and up close. Stay out of sight and choose your fights.",
            "Soldados con buena armadura, peligrosos de lejos y de cerca. Mantente fuera de su vista y elige tus combates."),
        "tyranids" => T("A fast crowd runs ahead of big monsters. Protect your objectives from the crowd, and save strong weapons for the monsters.",
            "Una multitud rápida corre delante de grandes monstruos. Protege tus objetivos de la multitud y guarda las armas fuertes para los monstruos."),
        _ => T("Look at each unit, and decide which one you attack first.", "Mira cada unidad y decide a cuál atacas primero."),
    };
}
