using Api.Features.Armies;
using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class PlayTurnLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var turn = scene.Turn!;
        var strip = TurnStrip.Start(turn);
        yield return Table(turn, strip);

        strip = TurnStrip.TakeObjective(strip);
        yield return TakeObjective(turn, strip);

        strip = TurnStrip.MoveUp(TurnStrip.Still(strip), turn);
        yield return MoveUp(turn, strip);

        strip = TurnStrip.Still(strip);
        foreach (var step in Shooting(turn, strip)) yield return step;

        if (turn.ChargeDice.Count == 0)
        {
            yield return new(T("Nobody left to charge", "No queda a quién cargar"), T($"Your shots removed the whole unit. {turn.Fighter.Name} has nobody to charge and nobody to fight, so it stays where it is.", $"Tus disparos retiraron toda la unidad. {turn.Fighter.Name} no tiene a quién cargar ni con quién combatir, así que se queda donde está."), "11.02")
            {
                Fallen = turn.Fallen,
                Strip = TurnStrip.AfterLosses(strip, turn, turn.Fallen),
            };
        }
        else
        {
            yield return Risk(turn, strip);
            if (turn.Charged) strip = TurnStrip.Charge(strip);
            yield return Charge(turn, strip);
            strip = TurnStrip.Still(strip);
        }

        if (turn.Fight is { } fight)
        {
            foreach (var step in Fighting(turn, fight, strip)) yield return step;
            if (turn.Answer is { } answer) yield return HitBack(turn, answer, strip);
            if (turn.TookMiddle)
            {
                strip = TurnStrip.TakeMiddle(strip);
                yield return StepOntoMiddle(turn, strip);
                strip = TurnStrip.Still(strip);
            }
        }

        yield return End(turn, strip);
    }

    private static Step Table(Turn turn, Strip strip)
    {
        var left = turn.Enemy.Models < turn.Squad ? T($"left of {turn.Squad}, ", $"quedan de {turn.Squad}, ") : "";
        return new(T("The table", "La mesa"), T("Each phase sets up the next: move to get close, shoot to weaken, charge to fight. Your plan: hold the near objective, and clear the way to the middle one.", "Cada fase prepara la siguiente: mueve para acercarte, dispara para debilitar, carga para combatir. Tu plan: mantén el objetivo cercano y abre el camino al del centro."), "08.02")
        {
            Look =
            [
                ToObjective(turn),
                ToEnemy(turn, T("it will move up and charge", "va a acercarse y a cargar")),
                new(turn.Enemy.Name, T("Models", "Miniaturas"), $"{turn.Enemy.Models}", left + T("in the open, in front of the middle objective", "al descubierto, frente al objetivo del centro")) { Enemy = true },
            ],
            Table = [new(T("Command phase", "Fase de Mando"), T("You both gain 1 Command Point", "Los dos ganan 1 Punto de Mando"))],
            Tip = T("This turn leaves out special abilities, battle-shock tests and spending Command Points. Other pages show them.", "Este turno deja fuera las habilidades especiales, las pruebas de acobardamiento y el gasto de Puntos de Mando. Otras páginas los muestran."),
            Strip = TurnStrip.MeasureToEnemy(strip, Mark.Fighter),
        };
    }

    private static Step TakeObjective(Turn turn, Strip strip)
    {
        var normal = T("Normal move", "Movimiento normal");
        return new(T("Take your objective", "Toma tu objetivo"), T($"Movement phase. {turn.Holder.Name} goes first. Choose the move that is enough, and no more.", $"Fase de Movimiento. Primero va {turn.Holder.Name}. Elige el movimiento que alcance, y no más."), "09.05")
        {
            Look = [ToObjective(turn), NormalMove(turn.Holder)],
            Ask = new(T("Which move?", "¿Qué movimiento?"), [normal, T("Advance", "Avanzar")], normal, T("A normal move is enough, and it can still shoot as usual.", "Un movimiento normal alcanza, y todavía puede disparar como siempre."))
            { Help = T("Compare the two distances. An advance goes farther, but it costs you shooting.", "Compara las dos distancias. Avanzar llega más lejos, pero te cuesta disparos.") },
            Strip = strip,
        };
    }

    private static Step MoveUp(Turn turn, Strip strip) =>
        new(T("Move up", "Acércate"), T($"{turn.Fighter.Name} moves straight toward the enemy, as far as a normal move goes. This way you can still charge this turn.", $"{turn.Fighter.Name} se mueve directo hacia el enemigo, todo lo que da un movimiento normal. Así todavía puedes cargar este turno."), "09.05")
        {
            Look = [ToEnemy(turn, T("before the move", "antes de mover")), NormalMove(turn.Fighter)],
            Ask = new(T("How far away is the enemy now?", "¿A qué distancia queda el enemigo?"), [.. Near(turn.Distance, turn.Distance - 2, turn.Distance + 2, turn.Gap).Select(n => $"{n}\"")], $"{turn.Distance}\"", $"{turn.Gap}\" - {turn.Fighter.Stats.Move}\" = {turn.Distance}\"")
            { Help = T("Take the move away from the distance.", "Resta el movimiento a la distancia.") },
            Strip = TurnStrip.MeasureToEnemy(strip, Mark.Fighter),
        };

    private static Look ToObjective(Turn turn) =>
        new(turn.Holder.Name, T("To your objective", "Hasta tu objetivo"), $"{turn.Walk}\"", T("it will hold it and shoot", "lo va a mantener y a disparar"));

    private static Look ToEnemy(Turn turn, string means) =>
        new(turn.Fighter.Name, T("To the enemy", "Hasta el enemigo"), $"{turn.Gap}\"", means);

    private static Look NormalMove(Unit unit) =>
        new(unit.Name, "M", $"{unit.Stats.Move}\"", T("a normal move", "un movimiento normal"));

    private static IEnumerable<Step> Shooting(Turn turn, Strip strip)
    {
        var steps = Opening(T($"Shooting phase. {turn.Holder.Name} shoots from its objective.", $"Fase de Disparo. {turn.Holder.Name} dispara desde su objetivo."), turn.Shooting);
        yield return steps[0] with
        {
            Tip = steps[0].Tip ?? T("Each model you remove now cannot hit back later.", "Cada miniatura que retiras ahora ya no puede responder después."),
            Strip = TurnStrip.MeasureToEnemy(strip, Mark.Holder),
        };
        foreach (var step in steps.Skip(1))
            yield return step with { Strip = TurnStrip.AfterLosses(strip, turn, step.Fallen) };
    }

    private static IEnumerable<Step> Fighting(Turn turn, Clash fight, Strip strip) =>
        Opening(T($"Fight phase. {turn.Fighter.Name} charged, so it fights first. Here every model is close enough to fight.", $"Fase de Combate. {turn.Fighter.Name} cargó, así que combate primero. Aquí todas las miniaturas están lo bastante cerca para combatir."), fight)
            .Select(s =>
            {
                var fallen = s.Fallen + turn.Shooting.Fallen;
                return s with { Fallen = fallen, Strip = TurnStrip.AfterLosses(strip, turn, fallen) };
            });

    private static List<Step> Opening(string text, Clash clash)
    {
        List<Step> steps = [.. AttackSteps.Rolls(clash)];
        if (clash.Attack.Weapon.Count < clash.Attack.Attacker.Models)
        {
            text += T(" Only one kind of weapon rolls here. In a match, the other models attack too.", " Aquí solo tira un tipo de arma. En una partida, las demás miniaturas también atacan.");
        }

        steps[0] = steps[0] with { Text = $"{text} {steps[0].Text}" };
        return steps;
    }

    private static Step Risk(Turn turn, Strip strip)
    {
        var distance = turn.Distance;
        var odds = ChargeDeck.Odds(distance);
        return new(T("Is it worth the risk?", "¿Vale la pena el riesgo?"), T($"Charge phase. To charge, {turn.Fighter.Name} must reach the closest enemy model. It is {distance}\" away. Two dice decide.", $"Fase de Carga. Para cargar, {turn.Fighter.Name} debe llegar a la miniatura enemiga más cercana. Está a {distance}\" de distancia. Deciden dos dados."), "11.02")
        {
            Picture = Picture.Charge,
            Table = [.. new[] { 5, 7, 9, 11 }.Append(distance).Distinct().Order().Select(n => new Row(T($"{n} or more", $"{n} o más"), T($"about {ChargeDeck.Odds(n)} of 100", $"unas {ChargeDeck.Odds(n)} de 100"), n == distance))],
            Ask = new(T("Will this charge usually work?", "¿Funcionará normalmente esta carga?"), YesNo, odds > 50 ? Yes : No, T($"It works about {odds} times out of 100.", $"Funciona unas {odds} veces de 100."))
            { Help = T("Find the row for your distance in the table above. Usually working means it succeeds more than half the time, over 50 out of 100.", "Busca la fila de tu distancia en la tabla de arriba. Que funcione normalmente quiere decir que sale más de la mitad de las veces, más de 50 de 100.") },
            Strip = TurnStrip.MeasureToEnemy(strip, Mark.Fighter),
        };
    }

    private static Step Charge(Turn turn, Strip strip)
    {
        var sum = turn.ChargeDice.Sum();
        return new(T("Roll the charge", "Tira la carga"), T("Roll 2 dice and add them together.", "Tira 2 dados y súmalos."), "11.02")
        {
            Look = [new(T("You need", "Necesitas"), "Total", $"{turn.Distance}+", T("both dice together", "los dos dados juntos"))],
            Roll = new(true, turn.ChargeDice, turn.Distance, turn.Charged ? T($"{sum}! The charge works.", $"¡{sum}! La carga funciona.") : T($"{sum}. Too short this time.", $"{sum}. Esta vez no alcanza.")) { Together = true },
            Tip = turn.Charged ? null : T("Nobody moves, and there is no fight. That is part of the game.", "Nadie se mueve y no hay combate. Es parte del juego."),
            Strip = strip,
        };
    }

    private static Step HitBack(Turn turn, Clash answer, Strip strip)
    {
        var (left, weapon) = (turn.EnemyLeft, answer.Attack.Weapon.Name);
        var text = left == 1
            ? T($"The last model fights back with {weapon}, even in your turn.", $"La única miniatura que queda te responde con {weapon}, aunque sea tu turno.")
            : T($"{left} models are left, all close enough. They fight back with {weapon}, even in your turn.", $"Quedan {left} miniaturas, todas lo bastante cerca. Te responden con {weapon}, aunque sea tu turno.");

        return new(T("They hit back", "Te responden"), text, "12.04")
        {
            Table =
            [
                new(T("Weapons", "Armas"), $"{answer.Attack.Weapon.Count}"),
                new(T("Dice", "Dados"), $"{answer.Attack.Dice}"),
                new(T("Hits", "Impactos"), $"{answer.Roll.Hits}"),
                new(T("Wounds", "Heridas"), $"{answer.Roll.Wounds}"),
                new(T("Got through the save", "Pasaron la salvación"), $"{answer.Roll.Through}"),
                new(T("Models you lose", "Miniaturas que pierdes"), $"{answer.Fallen}"),
            ],
            Lost = answer.Fallen,
            Tip = answer is { Fallen: 0, Roll.Through: > 0 } ? T("You were hurt, but not enough to lose a model.", "Te hirieron, pero no alcanzó para retirar una miniatura.") : null,
            Fallen = turn.Fallen,
            Strip = strip,
        };
    }

    private static Step StepOntoMiddle(Turn turn, Strip strip) =>
        new(T("Nobody hits back", "Nadie responde"), T($"You removed the whole unit before it could fight. No other enemy is within 3\", and the middle objective is 2\" away. {turn.Fighter.Name} may move up to 3\", so it steps onto it.", $"Retiraste toda la unidad antes de que pudiera combatir. No hay otro enemigo a 3\" o menos, y el objetivo del centro está a 2\". {turn.Fighter.Name} puede moverse hasta 3\", así que da un paso y entra."), "12.08")
        {
            Fallen = turn.Fallen,
            Strip = TurnStrip.AfterLosses(strip, turn, turn.Fallen),
        };

    private static Step End(Turn turn, Strip strip)
    {
        var total = T("your total", "tu total");
        var oc = T("Objective Control (OC)", "Control de Objetivos (OC)");
        var middle = T("Middle objective", "Objetivo del centro");
        var still = turn.EnemyLeft > 0 ? T(" The enemy still stands in front of the middle one.", " El enemigo sigue frente al del centro.") : "";
        var why = turn.TookMiddle ? T("Only your models stand on it.", "Solo tus miniaturas están en él.")
            : turn.EnemyLeft > 0 ? T("The enemy stands in front of it, not on it.", "El enemigo está frente a él, no en él.")
            : T("Nobody stands on it yet.", "Todavía no hay nadie en él.");

        string Note(Unit unit) =>
            unit.Control == 0 ? total : $"{Count(unit.Models, T("model", "miniatura"))} × {unit.Stats.Control}, {total}";

        var shotLeft = Count(turn.Shooting.Left, T("model", "miniatura"));
        return new(T("End of your turn", "Fin de tu turno"), T($"Now count who stands on each objective. Add the OC of the models on an objective. The higher total controls it. {turn.Holder.Name} holds the near one.", $"Ahora cuenta quién está en cada objetivo. Suma el OC de las miniaturas que están en el objetivo. El total más alto lo controla. {turn.Holder.Name} mantiene el cercano.") + still, "14.02")
        {
            Look =
            [
                new(T("Near objective", "Objetivo cercano"), oc, $"{turn.Holder.Control}", Note(turn.Holder)),
                new(middle, oc, $"{(turn.TookMiddle ? turn.Fighter.Control : 0)}", turn.TookMiddle ? Note(turn.Fighter) : total),
                new(middle, oc, "0", T("total of your opponent", "total de tu rival")),
            ],
            Table =
            [
                new(T("Movement", "Movimiento"), T($"{turn.Gap}\" → {turn.Distance}\" to the enemy", $"{turn.Gap}\" → {turn.Distance}\" hasta el enemigo")),
                new(T("Shooting", "Disparo"), $"{turn.Enemy.Models} → {shotLeft}"),
                new(T("Charge", "Carga"), turn.ChargeDice.Count == 0 ? T("nobody left to charge", "no quedó a quién cargar") : T($"needed {turn.Distance}, rolled {turn.ChargeDice.Sum()}", $"necesitabas {turn.Distance}, sacaste {turn.ChargeDice.Sum()}")),
                new(T("Fight", "Combate"), turn.Fight is { } fight ? $"{turn.Shooting.Left} → {Count(fight.Left, T("model", "miniatura"))}" : T("no fight", "no hubo")),
            ],
            Lost = turn.Answer?.Fallen,
            Ask = new(T("Who controls the middle objective?", "¿Quién controla el objetivo del centro?"), [You, Opponent, Nobody], turn.TookMiddle ? You : Nobody, why)
            { Help = T("Who stands on it right now? Only models on an objective count. The higher total of OC controls it.", "¿Quién está en él ahora mismo? Solo cuentan las miniaturas que están en el objetivo. El total de OC más alto lo controla.") },
            Fallen = turn.Fallen,
            Strip = TurnStrip.AfterLosses(strip, turn, turn.Fallen),
            Tip = LastWords(turn),
        };
    }

    private static string LastWords(Turn turn)
    {
        if (turn.ChargeDice.Count == 0)
        {
            var removed = turn.Enemy.Models == 1
                ? T("Your shots removed the only enemy model.", "Tus disparos retiraron la única miniatura enemiga.")
                : T($"Your shots removed all {turn.Enemy.Models} models.", $"Tus disparos retiraron las {turn.Enemy.Models} miniaturas.");
            return removed + T(" Nobody was left to fight. Next turn, move toward the middle objective.", " No quedó nadie con quien combatir. El próximo turno, acércate al objetivo del centro.");
        }

        var model = T("model", "miniatura");
        var shot = turn.Shooting.Fallen == 0
            ? T("your shots removed nobody", "tus disparos no retiraron a nadie")
            : T($"your shots removed {Count(turn.Shooting.Fallen, model)}", $"tus disparos retiraron {Count(turn.Shooting.Fallen, model)}");
        var opening = T($"Your move left a charge of {turn.Distance}\", and {shot}.", $"Tu movimiento dejó una carga de {turn.Distance}\" y {shot}.");

        if (turn.Fight is not { } fight)
        {
            var sum = turn.ChargeDice.Sum();
            return opening + T($" Your roll of {sum} was too short. Before you charge, think about where the unit stands if it fails.", $" Tu tirada de {sum} no alcanzó. Antes de cargar, piensa dónde queda la unidad si falla.");
        }

        if (turn.Fallen == 0)
        {
            var hitBack = turn.EnemyLeft == 1
                ? T("the enemy model could hit back", "la miniatura enemiga pudo responder")
                : T($"all {turn.EnemyLeft} could hit back", $"pudieron responder las {turn.EnemyLeft}");
            return opening + T($" The fight removed nobody, so {hitBack}. More dice or a stronger weapon would help.", $" El combate no retiró a nadie, así que {hitBack}. Ayudarían más dados o un arma más fuerte.");
        }

        if (turn.TookMiddle)
        {
            var removed = turn.Shooting.Fallen > 0
                ? T("The fight removed the rest.", "El combate retiró el resto.")
                : turn.Enemy.Models == 1
                    ? T("One enemy model stood in your way. The fight removed it.", "Una miniatura enemiga te cerraba el paso. El combate la retiró.")
                    : T("The fight removed all of them.", "El combate los retiró a todos.");
            return opening + " " + removed + T(" That opened the way to the middle objective.", " Eso abrió el camino al objetivo del centro.");
        }

        var fightLosses = Count(fight.Fallen, model);
        var fought = fight.Fallen == 0
            ? T("The fight removed nobody.", "El combate no retiró a nadie.")
            : T($"The fight removed {fightLosses}.", $"El combate retiró {fightLosses}.");
        return opening + " " + fought + T($" So only {turn.EnemyLeft} could hit back.", $" Por eso la respuesta vino solo de {turn.EnemyLeft}.");
    }
}
