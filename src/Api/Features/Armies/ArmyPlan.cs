namespace Api.Features.Armies;

/// <summary>Works out <see cref="GetPlan"/> from the datasheets. Every number is an average over many rolls.</summary>
public static class ArmyPlan
{
    private sealed record Assessment(Unit Unit, double Vehicle, double Light, double Shooting, double Fighting);

    public static GetPlan.Response For(Army army)
    {
        var units = army.Units.Select(u => new Assessment(u,
            Best(u, UnitGuide.BigVehicle), Best(u, UnitGuide.LightInfantry),
            Damage(u, UnitGuide.ArmoredSquad, false), Damage(u, UnitGuide.ArmoredSquad, true))).ToArray();
        var eligible = units.Where(a => !a.Unit.Has("CHARACTER") && !a.Unit.Has("TRANSPORT")).ToArray();
        var hunt = eligible.Length == 0 ? 0 : eligible.Max(a => a.Vehicle);
        var holders = eligible.Where(a => hunt < 3 || a.Vehicle != hunt).ToArray();
        var control = holders.Length == 0 ? 0 : holders.Max(a => a.Unit.Control);

        return new(army.Name, army.IsYours)
        {
            Jobs = [.. units.Select(a => Job(a, hunt, control))],
            Checks =
            [
                DamageCheck(units, true),
                DamageCheck(units, false),
                ObjectiveCheck(units),
                ReachCheck(units),
            ],
        };
    }

    /// <summary>What the unit does on average in one turn with all it carries, all in range.</summary>
    public static double Damage(Unit unit, UnitGuide.Target target, bool melee)
    {
        var weapons = unit.Weapons.Where(w => w.Melee == melee && w.Count > 0);
        if (melee) return weapons.Select(w => UnitGuide.Damage(w, target)).DefaultIfEmpty(0).Max();
        return weapons.GroupBy(w =>
        {
            var separator = w.Name.IndexOf(" - ", StringComparison.Ordinal);
            return separator < 0 ? w.Name : w.Name[..separator];
        }, StringComparer.OrdinalIgnoreCase).Sum(group => group.Max(w => UnitGuide.Damage(w, target)));
    }

    private static double Best(Unit unit, UnitGuide.Target target) =>
        Math.Max(Damage(unit, target, false), Damage(unit, target, true));

    private static GetPlan.Job Job(Assessment a, double hunt, int control)
    {
        var unit = a.Unit;
        var role = unit.Has("CHARACTER") ? GetPlan.Role.Lead
            : unit.Has("TRANSPORT") ? GetPlan.Role.Carry
            : hunt >= 3 && a.Vehicle == hunt ? GetPlan.Role.Hunt
            : unit.Control == control ? GetPlan.Role.Hold
            : a.Fighting > a.Shooting ? GetPlan.Role.Fight : GetPlan.Role.Shoot;
        var (vehicle, shooting, fighting) = (Math.Round(a.Vehicle), Math.Round(a.Shooting), Math.Round(a.Fighting));
        var (stats, models) = (unit.Stats, unit.Models);
        var why = role switch
        {
            GetPlan.Role.Lead => T($"A character with {stats.Wounds} wounds. Alone, it is easy to remove.", $"Un personaje con {stats.Wounds} heridas. Solo, es fácil de eliminar."),
            GetPlan.Role.Carry => T($"It moves {stats.Move}\" and takes a lot to stop: T{stats.Toughness} and {stats.Wounds} wounds.", $"Mueve {stats.Move}\" y cuesta detenerlo: T{stats.Toughness} y {stats.Wounds} heridas."),
            GetPlan.Role.Hunt => T($"In one turn it usually takes {vehicle} of the 12 wounds of a big vehicle.", $"En un turno suele quitar {vehicle} de las 12 heridas de un vehículo grande."),
            GetPlan.Role.Hold when models > 1 => T($"{models} models with OC {stats.Control} count {unit.Control} on an objective.", $"{models} miniaturas con OC {stats.Control} cuentan {unit.Control} en un objetivo."),
            GetPlan.Role.Hold => T($"It counts {unit.Control} on an objective.", $"Cuenta {unit.Control} en un objetivo."),
            _ => T($"Against an armored squad with 10 wounds, it usually takes {shooting} by shooting and {fighting} in combat.", $"Contra una escuadra blindada con 10 heridas, suele quitar {shooting} al disparar y {fighting} en combate."),
        };
        if (role == GetPlan.Role.Hold)
            why += T(" OC is how much each model counts there.", " OC es cuánto cuenta cada miniatura ahí.");

        var advice = role switch
        {
            GetPlan.Role.Lead => T("Put it with a squad: the squad gets better, and it is not alone. Do not send it off by itself.", "Ponlo con una escuadra: la escuadra mejora y él no queda solo. No lo mandes por su cuenta."),
            GetPlan.Role.Carry => T("Put a slow or fragile squad inside and drive it to an objective. Keep it behind terrain until you need it.", "Pon dentro una escuadra lenta o frágil y llévala a un objetivo. Mantenlo detrás del terreno hasta que lo necesites."),
            GetPlan.Role.Hunt => T("Save it for the toughest enemy, not for small squads. Your opponent will want it gone, so show it only when it can attack.", "Guárdala para el enemigo más resistente, no para escuadras pequeñas. Tu rival querrá eliminarla, así que muéstrala solo cuando pueda atacar."),
            GetPlan.Role.Hold => T("Move it onto an objective early and stay there, in cover if you can. Leave the chasing to others.", "Muévela pronto a un objetivo y quédate ahí, en cobertura si puedes. Deja que otras unidades persigan al rival."),
            GetPlan.Role.Fight => T("Keep it out of sight while it gets closer, then charge. In the open it gets shot before it can fight.", "Mantenla fuera de la vista mientras se acerca, y luego carga. Al descubierto, le disparan antes de que pueda combatir."),
            GetPlan.Role.Shoot when unit.Weapons.Where(w => !w.Melee && w.Count > 0)
                .MaxBy(w => UnitGuide.Damage(w, UnitGuide.ArmoredSquad)) is { Range: <= 12 } gun =>
                T($"Its strongest gun only reaches {gun.Range}\". Get close first, in a transport or behind terrain, and then shoot.", $"Su arma más fuerte solo alcanza {gun.Range}\". Primero acércate, en un transporte o detrás del terreno, y luego dispara."),
            _ => T("Find a place in cover with a good view, and shoot every turn. Keep other units between it and enemies who want to fight.", "Busca un lugar en cobertura con buena vista y dispara cada turno. Mantén otras unidades entre ella y los enemigos que quieren combatir."),
        };
        return new(unit.Id, unit.Name, role) { Why = why, Do = advice };
    }

    private static GetPlan.Check DamageCheck(Assessment[] units, bool vehicle)
    {
        double Value(Assessment a) => vehicle ? a.Vehicle : a.Light;
        var total = units.Sum(Value);
        var required = vehicle ? 12 : 20;
        var shown = Math.Round(total);
        var question = vehicle ? T("Can you stop a big vehicle?", "¿Puedes detener un vehículo grande?")
            : T("Can you clear a crowd?", "¿Puedes despejar una multitud?");
        var answer = vehicle
            ? T($"If all your units attack it in one turn, they usually take {shown} wounds. It has 12.", $"Si todas tus unidades lo atacan en un turno, suelen quitar {shown} heridas. Tiene 12.")
            : T($"If all your units attack in one turn, they usually remove {shown} light soldiers. Two big squads are 20.", $"Si todas tus unidades atacan en un turno, suelen eliminar a {shown} soldados ligeros. Dos escuadras grandes son 20.");
        if (total < required)
            answer += vehicle
                ? T(" That is not enough. Do not trade shots with it: stay out of its sight and win on objectives.", " No alcanza. No intercambies disparos con él: quédate fuera de su vista y gana en los objetivos.")
                : T(" That is not enough for everything. Attack one squad until it is gone, then the next.", " No alcanza para todo. Ataca una escuadra hasta eliminarla, y luego la siguiente.");
        var helpful = units.Where(a => Value(a) > 0).OrderByDescending(Value).ToArray();
        var best = helpful.FirstOrDefault();
        var bestShown = best is null ? 0 : Math.Round(Value(best));
        if (best is not null && bestShown > 0)
            answer += T($" Your best unit for this is {best.Unit.Name}: about {bestShown} on its own.", $" Tu mejor unidad para esto es {best.Unit.Name}: unos {bestShown} por sí sola.");

        return new(question, total >= required, answer)
        {
            Units = [.. helpful.Select(a => a.Unit.Name).Distinct().Take(3)],
        };
    }

    private static GetPlan.Check ObjectiveCheck(Assessment[] units)
    {
        var helpful = units.Where(a => !a.Unit.Has("CHARACTER") && a.Unit.Control > 0).OrderByDescending(a => a.Unit.Control).ToArray();
        var count = helpful.Length;
        var answer = count == 1
            ? T("You have 1 unit that can hold an objective. Characters are not counted: they belong with a squad.", "Tienes 1 unidad que puede mantener un objetivo. Los personajes no cuentan aquí: van con una escuadra.")
            : T($"You have {count} units that can hold an objective. Characters are not counted: they belong with a squad.", $"Tienes {count} unidades que pueden mantener un objetivo. Los personajes no cuentan aquí: van con una escuadra.");
        if (count < 3) answer += T(" With fewer than 3, choose the closest objectives and keep every unit alive.", " Con menos de 3, elige los objetivos más cercanos y conserva viva cada unidad.");
        return new(T("Can you hold several objectives?", "¿Puedes mantener varios objetivos?"), count >= 3, answer)
        {
            Units = [.. helpful.Select(a => a.Unit.Name).Distinct().Take(3)],
        };
    }

    private static GetPlan.Check ReachCheck(Assessment[] units)
    {
        var helpful = units.Where(a => a.Unit.Has("DEEP STRIKE") || a.Unit.Has("TRANSPORT") || a.Unit.Stats.Move >= 10)
            .OrderByDescending(a => a.Unit.Stats.Move).ToArray();
        var count = helpful.Length;
        var answer = count == 1
            ? T("You have 1 unit that gets far: it has Deep Strike, carries others or moves 10\" or more.", "Tienes 1 unidad que llega lejos: tiene Deep Strike, transporta a otras o mueve 10\" o más.")
            : T($"You have {count} units that get far: they have Deep Strike, carry others or move 10\" or more.", $"Tienes {count} unidades que llegan lejos: tienen Deep Strike, transportan a otras o mueven 10\" o más.");
        if (count == 0) answer += T(" So plan your moves two turns ahead, and start toward the objectives in round one.", " Así que planea tus movimientos dos turnos antes, y sal hacia los objetivos desde la ronda uno.");
        return new(T("Can you get far quickly?", "¿Puedes llegar lejos rápido?"), count > 0, answer)
        {
            Units = [.. helpful.Select(a => a.Unit.Name).Distinct().Take(3)],
        };
    }
}
