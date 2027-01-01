using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class ObjectiveLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (yours, theirs) = (scene.Holder, scene.Fighter);
        var winner = yours.Control.CompareTo(theirs.Control) switch { > 0 => You, < 0 => Opponent, _ => Nobody };

        yield return new(T("What is an objective?", "¿Qué es un objetivo?"), T("A piece of terrain that your mission marks as important, such as a ruin. A model holds it by standing inside that terrain. Most missions give points for this, so it is how you win.", "Un elemento de terreno que tu misión marca como importante, como una ruina. Una miniatura lo mantiene si está dentro de ese terreno. La mayoría de las misiones dan puntos por esto, así que así se gana."), "14.01")
        {
            Ask = new(T("What wins most matches?", "¿Qué gana la mayoría de las partidas?"), [T("Holding objectives", "Mantener objetivos"), T("Removing the most models", "Retirar más miniaturas")], T("Holding objectives", "Mantener objetivos"), T("Removing models helps, because a removed model holds nothing. But the objective gives the points.", "Retirar miniaturas ayuda, porque una miniatura retirada no mantiene nada. Pero el objetivo da los puntos.")) { Help = T("Think about what most missions give points for, according to the text.", "Piensa en qué da puntos en la mayoría de las misiones, según el texto.") },
            Picture = Picture.Objective,
        };
        yield return new(T("Count your side", "Cuenta tu bando"), T("Add up the Objective Control (OC) of every model that is inside.", "Suma el Control de Objetivos (OC) de cada miniatura que está dentro."), "14.02")
        {
            Look = [new(yours.Name, T("Models inside", "Miniaturas dentro"), $"{yours.Models}", T("all of them", "todas")), new(yours.Name, "OC", $"{yours.Stats.Control}", T("for each model", "por cada miniatura"))],
            Ask = new(T("What is your total?", "¿Cuál es tu total?"), Near(yours.Control, yours.Models, yours.Control + 3, yours.Stats.Control), $"{yours.Control}", $"{yours.Models} × {yours.Stats.Control} = {yours.Control}.") { Help = T($"Each of the {yours.Models} models inside has OC {yours.Stats.Control}. Add their OC together.", $"Cada una de las {yours.Models} miniaturas dentro tiene OC {yours.Stats.Control}. Suma sus valores de OC.") },
        };
        yield return new(T("Compare", "Compara"), T($"An enemy {theirs.Name} stands there as well. The side with the higher total controls the objective.", $"También hay ahí una unidad enemiga {theirs.Name}. El bando con el total más alto controla el objetivo."), "14.02")
        {
            Look =
            [
                new(yours.Name, "Total", $"{yours.Control}", T("your total", "tu total")),
                new(theirs.Name, "Total", $"{theirs.Control}", $"{theirs.Models} × OC {theirs.Stats.Control}") { Enemy = true },
            ],
            Ask = new(T("Who controls it?", "¿Quién lo controla?"), [You, Opponent, Nobody], winner, T($"{yours.Control} against {theirs.Control}. {(winner == Nobody ? "A tie belongs to nobody." : "The higher total wins, no matter how strong the units are.")}", $"{yours.Control} contra {theirs.Control}. {(winner == Nobody ? "Un empate no es de nadie." : "Gana el total más alto, sin importar qué tan fuertes sean las unidades.")}")) { Help = T("Compare the two totals shown. Check whether one is higher or they are equal.", "Compara los dos totales indicados. Revisa si uno es mayor o si son iguales.") },
        };
        yield return new(T("A tie", "Un empate"), T("If both totals are the same, nobody controls it.", "Si los dos totales son iguales, no lo controla nadie."), "14.02")
        {
            Ask = new(T("You have 5 and they have 5. You bring one more model with OC 1. Who controls it?", "Tú tienes 5 y tu rival tiene 5. Traes una miniatura más con OC 1. ¿Quién lo controla?"), [You, Opponent, Nobody], You, T("6 against 5. One model can decide it.", "6 contra 5. Una sola miniatura puede decidirlo.")) { Help = T("Add the new model's OC to your total, then compare it with your rival's total.", "Suma el OC de la nueva miniatura a tu total y compáralo con el total de tu rival.") },
        };
        yield return new(T("Battle-shocked units do not count", "Las unidades acobardadas no cuentan"), T("A battle-shocked unit has no Objective Control until it recovers.", "Una unidad acobardada no tiene Control de Objetivos hasta que se recupera."), "01.07")
        {
            Look = [new(yours.Name, "OC", "0", T("while it is battle-shocked", "mientras está acobardada")), new(theirs.Name, "Total", $"{theirs.Control}", T("still counts", "sigue contando")) { Enemy = true }],
            Ask = new(T("Your unit is battle-shocked. Who controls the objective now?", "Tu unidad está acobardada. ¿Quién controla ahora el objetivo?"), [You, Opponent, Nobody], Opponent, T($"0 against {theirs.Control}.", $"0 contra {theirs.Control}.")) { Help = T("Compare your unit's current OC with the enemy total shown above.", "Compara el OC actual de tu unidad con el total enemigo indicado arriba.") },
            Tip = T("Keep a second unit close to an important objective.", "Ten una segunda unidad cerca de un objetivo importante."),
        };
        yield return new(T("When do you check?", "¿Cuándo se revisa?"), T("At the end of every phase and every turn. So the owner can change in the middle of a turn.", "Al final de cada fase y de cada turno. Así que el dueño puede cambiar a mitad de un turno."), "14.02")
        {
            Ask = new(T("You win an objective in the Fight phase. Does it count for this turn?", "Ganas un objetivo en la fase de Combate. ¿Cuenta para este turno?"), YesNo, Yes, T("You check at the end of the Fight phase, and again at the end of the turn.", "Se revisa al final de la fase de Combate, y otra vez al final del turno.")) { Help = T("Look at when control is checked, and consider when the Fight phase ends.", "Mira cuándo se revisa el control y piensa cuándo termina la fase de Combate.") },
        };
        yield return new(T("When do points come?", "¿Cuándo llegan los puntos?"), T("Your mission card says it. Most main missions pay at the end of YOUR Command phase, from round two. That is one full enemy turn after you took the objective.", "Lo dice tu carta de misión. La mayoría de las misiones principales pagan al final de TU fase de Mando, desde la ronda dos. Es un turno enemigo completo después de que tomaste el objetivo."), T("Mission deck", "Mazo de misiones"))
        {
            Table =
            [
                new(T("Your turn", "Tu turno"), T("Take the objective", "Toma el objetivo")), new(T("Their turn", "El turno de tu rival"), T("Survive on it", "Sobrevive ahí"), true), new(T("Your next Command phase", "Tu próxima fase de Mando"), T("Collect the points", "Recibe los puntos")),
            ],
            Ask = new(T("What matters most after you take an objective?", "¿Qué es lo más importante después de tomar un objetivo?"), [T("Still standing there next turn", "Seguir ahí el próximo turno"), T("Running to the next one", "Correr al siguiente")], T("Still standing there next turn", "Seguir ahí el próximo turno"), T("Points come later, so what you leave there must survive their turn.", "Los puntos llegan después, así que lo que dejes ahí debe sobrevivir el turno de tu rival.")) { Help = T("Follow the table from taking the objective to collecting points. What happens between those moments?", "Sigue la tabla desde que tomas el objetivo hasta que recibes puntos. ¿Qué pasa entre esos momentos?") },
            Tip = T("Put a tough or hidden unit on it, with a second one close by.", "Pon ahí una unidad dura u oculta, con una segunda cerca."),
        };
    }
}
