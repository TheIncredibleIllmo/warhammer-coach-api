using Api.Features.Armies;
using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class PlayTurnLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var turn = scene.Turn!;
        yield return Table(turn);
        yield return TakeObjective(turn);
        yield return MoveUp(turn);
        foreach (var step in Shooting(turn)) yield return step;

        if (turn.ChargeDice.Count == 0)
        {
            yield return new(T("Nobody left to charge", "No queda a quién cargar"), T($"Your shots removed the whole unit. {turn.Fighter.Name} has nobody to charge and nobody to fight, so it stays where it is.", $"Tus disparos retiraron toda la unidad. {turn.Fighter.Name} no tiene a quién cargar ni con quién combatir, así que se queda donde está."), "11.02");
        }
        else
        {
            yield return Risk(turn);
            yield return Charge(turn);
        }

        if (turn.Fight is { } fight)
        {
            foreach (var step in Fighting(turn, fight)) yield return step;
            if (turn.Answer is { } answer) yield return HitBack(turn, answer);
            if (turn.TookMiddle) yield return StepOntoMiddle(turn);
        }

        yield return End(turn);
    }

    private static Step Table(Turn turn) =>
        new(T("The table", "La mesa"), T("Each phase sets up the next: move to get close, shoot to weaken, charge to fight. Your plan: clear the enemy, then step onto the middle objective.", "Cada fase prepara la siguiente: mueve para acercarte, dispara para debilitar, carga para combatir. Tu plan: quita al enemigo y luego da un paso al objetivo del centro."), "08.02")
        {
            Look =
            [
                ToObjective(turn),
                ToEnemy(turn, T("it will move up and charge", "va a acercarse y a cargar")),
                new(turn.Enemy.Name, T("Models", "Miniaturas"), $"{turn.Enemy.Models}", T("in the open, in front of the middle objective", "al descubierto, frente al objetivo del centro")) { Enemy = true },
            ],
            Table = [new(T("Command phase", "Fase de Mando"), T("You both gain 1 Command Point", "Los dos ganan 1 Punto de Mando"))],
        };

    private static Step TakeObjective(Turn turn)
    {
        var normal = T("Normal move", "Movimiento normal");
        return new(T("Take your objective", "Toma tu objetivo"), T($"Movement phase. {turn.Holder.Name} goes first. Choose the move that is enough, and no more.", $"Fase de Movimiento. Primero va {turn.Holder.Name}. Elige el movimiento que alcance, y no más."), "09.05")
        {
            Look = [ToObjective(turn), NormalMove(turn.Holder)],
            Ask = new(T("Which move?", "¿Qué movimiento?"), [normal, T("Advance", "Avanzar")], normal, T("A normal move is enough, and it can still shoot with every weapon.", "Un movimiento normal alcanza, y todavía puede disparar con todas sus armas."))
            { Help = T("Compare the two distances. An advance goes farther, but it costs you shooting.", "Compara las dos distancias. Avanzar llega más lejos, pero te cuesta disparos.") },
        };
    }

    private static Step MoveUp(Turn turn) =>
        new(T("Move up", "Acércate"), T($"{turn.Fighter.Name} moves straight toward the enemy, as far as a normal move goes. That keeps the charge open.", $"{turn.Fighter.Name} se mueve directo hacia el enemigo, todo lo que da un movimiento normal. Así todavía puede cargar."), "09.05")
        {
            Look = [ToEnemy(turn, T("before the move", "antes de mover")), NormalMove(turn.Fighter)],
            Ask = new(T("How far away is the enemy now?", "¿A qué distancia queda el enemigo?"), [.. Near(turn.Distance, turn.Distance - 2, turn.Distance + 2, turn.Gap).Select(n => $"{n}\"")], $"{turn.Distance}\"", $"{turn.Gap}\" - {turn.Fighter.Stats.Move}\" = {turn.Distance}\"")
            { Help = T("Take the move away from the distance.", "Resta el movimiento a la distancia.") },
        };

    private static Look ToObjective(Turn turn) =>
        new(turn.Holder.Name, T("To your objective", "Hasta tu objetivo"), $"{turn.Walk}\"", T("it will hold it and shoot", "lo va a mantener y a disparar"));

    private static Look ToEnemy(Turn turn, string means) =>
        new(turn.Fighter.Name, T("To the enemy", "Hasta el enemigo"), $"{turn.Gap}\"", means);

    private static Look NormalMove(Unit unit) =>
        new(unit.Name, "M", $"{unit.Stats.Move}\"", T("a normal move", "un movimiento normal"));

    private static List<Step> Shooting(Turn turn)
    {
        var steps = Opening(T($"Shooting phase. {turn.Holder.Name} shoots from its objective.", $"Fase de Disparo. {turn.Holder.Name} dispara desde su objetivo."), turn.Shooting);
        steps[0] = steps[0] with
        {
            Tip = steps[0].Tip ?? T("Shooting gives you away. Here it is worth it: fewer enemies can hit back.", "Disparar te delata. Aquí vale la pena: menos enemigos pueden responder."),
        };
        return steps;
    }

    private static IEnumerable<Step> Fighting(Turn turn, Clash fight) =>
        Opening(T($"Fight phase. {turn.Fighter.Name} charged, so it fights first. Here every model is close enough to fight.", $"Fase de Combate. {turn.Fighter.Name} cargó, así que combate primero. Aquí todas las miniaturas están lo bastante cerca para combatir."), fight)
            .Select(s => s with { Fallen = s.Fallen + turn.Shooting.Fallen });

    private static List<Step> Opening(string text, Clash clash)
    {
        List<Step> steps = [.. AttackSteps.Rolls(clash)];
        steps[0] = steps[0] with { Text = $"{text} {steps[0].Text}" };
        return steps;
    }

    private static Step Risk(Turn turn)
    {
        var distance = turn.Distance;
        var odds = ChargeDeck.Odds(distance);
        return new(T("Is it worth the risk?", "¿Vale la pena el riesgo?"), T($"Charge phase. The closest enemy model still stands, so {turn.Fighter.Name} must cover {distance}\". Two dice decide.", $"Fase de Carga. La miniatura enemiga más cercana sigue en pie, así que {turn.Fighter.Name} debe cubrir {distance}\". Deciden dos dados."), "11.02")
        {
            Picture = Picture.Charge,
            Table = [.. new[] { 5, 7, 9, 11 }.Append(distance).Distinct().Order().Select(n => new Row(T($"{n} or more", $"{n} o más"), T($"about {ChargeDeck.Odds(n)} of 100", $"unas {ChargeDeck.Odds(n)} de 100"), n == distance))],
            Ask = new(T("Will this charge usually work?", "¿Funcionará normalmente esta carga?"), YesNo, odds > 50 ? Yes : No, T($"It works about {odds} times out of 100.", $"Funciona unas {odds} veces de 100."))
            { Help = T("Find the row for your distance in the table above. Usually working means it succeeds more than half the time, over 50 out of 100.", "Busca la fila de tu distancia en la tabla de arriba. Que funcione normalmente quiere decir que sale más de la mitad de las veces, más de 50 de 100.") },
        };
    }

    private static Step Charge(Turn turn)
    {
        var sum = turn.ChargeDice.Sum();
        return new(T("Roll the charge", "Tira la carga"), T("Roll 2 dice and add them together.", "Tira 2 dados y súmalos."), "11.02")
        {
            Look = [new(T("You need", "Necesitas"), "Total", $"{turn.Distance}+", T("both dice together", "los dos dados juntos"))],
            Roll = new(true, turn.ChargeDice, turn.Distance, turn.Charged ? T($"{sum}! The charge works.", $"¡{sum}! La carga funciona.") : T($"{sum}. Too short this time.", $"{sum}. Esta vez no alcanza.")) { Together = true },
            Tip = turn.Charged ? null : T("Nobody moves, and there is no fight. That is part of the game.", "Nadie se mueve y no hay combate. Es parte del juego."),
        };
    }

    private static Step HitBack(Turn turn, Clash answer)
    {
        var (left, weapon) = (turn.EnemyLeft, answer.Attack.Weapon.Name);
        var text = left == 1
            ? T($"The last model fights back with {weapon}, even in your turn.", $"La única miniatura que queda te responde con {weapon}, aunque sea tu turno.")
            : T($"The {left} models that are left fight back with {weapon}, even in your turn.", $"Las {left} miniaturas que quedan te responden con {weapon}, aunque sea tu turno.");

        return new(T("They hit back", "Te responden"), text, "12.04")
        {
            Table =
            [
                new(T("Dice", "Dados"), $"{answer.Attack.Dice}"),
                new(T("Hits", "Impactos"), $"{answer.Roll.Hits}"),
                new(T("Wounds", "Heridas"), $"{answer.Roll.Wounds}"),
                new(T("Got through the save", "Pasaron la salvación"), $"{answer.Roll.Through}"),
                new(T("Models you lose", "Miniaturas que pierdes"), $"{answer.Fallen}", Applies: true),
            ],
            Fallen = turn.Fallen,
        };
    }

    private static Step StepOntoMiddle(Turn turn) =>
        new(T("Nobody hits back", "Nadie responde"), T($"You removed the whole unit before it could fight. No other enemy is within 3\", and the middle objective is 2\" away. {turn.Fighter.Name} may move up to 3\", so it steps onto it.", $"Retiraste toda la unidad antes de que pudiera combatir. No hay otro enemigo a 3\" o menos, y el objetivo del centro está a 2\". {turn.Fighter.Name} puede moverse hasta 3\", así que da un paso y entra."), "12.08")
        {
            Fallen = turn.Fallen,
        };

    private static Step End(Turn turn)
    {
        var total = T("your total", "tu total");
        var why = turn.TookMiddle ? T("Only your models stand on it.", "Solo tus miniaturas están en él.")
            : turn.EnemyLeft > 0 ? T("The enemy stands in front of it, not on it.", "El enemigo está frente a él, no en él.")
            : T("Nobody stands on it yet.", "Todavía no hay nadie en él.");

        return new(T("End of your turn", "Fin de tu turno"), T($"Now count who stands on each objective. {turn.Holder.Name} holds the near one.", $"Ahora cuenta quién está en cada objetivo. {turn.Holder.Name} mantiene el cercano."), "14.02")
        {
            Look =
            [
                new(T("Near objective", "Objetivo cercano"), "OC", $"{turn.Holder.Control}", total),
                new(T("Middle objective", "Objetivo del centro"), "OC", $"{(turn.TookMiddle ? turn.Fighter.Control : 0)}", total),
            ],
            Ask = new(T("Who controls the middle objective?", "¿Quién controla el objetivo del centro?"), [You, Opponent, Nobody], turn.TookMiddle ? You : Nobody, why)
            { Help = T("Who stands on it right now? Only models on an objective count.", "¿Quién está en él ahora mismo? Solo cuentan las miniaturas que están en el objetivo.") },
            Fallen = turn.Fallen,
            Tip = LastWords(turn),
        };
    }

    private static string LastWords(Turn turn)
    {
        var distance = turn.Distance;
        var shot = Count(turn.Shooting.Fallen, T("model", "miniatura"));
        if (turn.ChargeDice.Count == 0)
        {
            return T($"Your shots removed all {turn.Enemy.Models} models, so nobody was left to fight. Next turn you can walk onto the middle objective.", $"Tus disparos retiraron las {turn.Enemy.Models} miniaturas, así que no quedó nadie con quien combatir. El próximo turno puedes caminar al objetivo del centro.");
        }

        if (turn.Fight is not { } fight)
        {
            var sum = turn.ChargeDice.Sum();
            return T($"Your shots removed {shot}, but your roll of {sum} was too short for {distance}\". Think about where a unit stands if its charge fails.", $"Tus disparos retiraron {shot}, pero tu tirada de {sum} no alcanzó para {distance}\". Piensa dónde queda una unidad si falla su carga.");
        }

        if (turn.TookMiddle)
        {
            return T($"Your move left a charge of {distance}\", your shots removed {shot}, and the fight removed the rest. That opened the way to the middle objective.", $"Tu movimiento dejó una carga de {distance}\", tus disparos retiraron {shot} y el combate retiró el resto. Eso abrió el camino al objetivo del centro.");
        }

        return T($"Your move left a charge of {distance}\", your shots removed {shot}, and the fight removed {fight.Fallen}. So only {turn.EnemyLeft} could hit back.", $"Tu movimiento dejó una carga de {distance}\", tus disparos retiraron {shot} y el combate retiró {fight.Fallen}. Por eso la respuesta vino solo de {turn.EnemyLeft}.");
    }
}
