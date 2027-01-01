using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class ShootLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var attack = scene.Attack!;
        var (unit, weapon, target) = attack;
        var distance = weapon.Range * 3 / 4;

        yield return new(T("May this unit shoot?", "¿Puede disparar esta unidad?"), T("It depends on what the unit did in the Movement phase.", "Depende de lo que hizo la unidad en la fase de Movimiento."), "10.02")
        {
            Table =
            [
                new(T("Stayed, or made a normal move", "Se quedó, o hizo un movimiento normal"), T("Yes", "Sí"), true), new(T("Advanced", "Avanzó"), T("Only Assault weapons", "Solo armas Assault")),
                new(T("Fell back", "Se retiró"), "No"), new(T("Is in combat", "Está en combate"), T("Only Close-Quarters weapons, monsters and vehicles", "Solo armas Close-Quarters, monstruos y vehículos")),
            ],
            Ask = new(T($"{unit.Name} made a normal move and no enemy is near. May it shoot?", $"{unit.Name} hizo un movimiento normal y no hay enemigos cerca. ¿Puede disparar?"), YesNo, Yes, T("A normal move costs nothing. Each unit shoots once.", "Un movimiento normal no cuesta nada. Cada unidad dispara una vez."))
            { Help = T("Look up what the unit did in the Movement phase in the table above. Check the first row that matches.", "Busca en la tabla de arriba lo que hizo la unidad en la fase de Movimiento. Revisa la primera fila que coincida.") },
        };
        yield return new(T("Is the target allowed?", "¿Se puede elegir ese blanco?"), T("Three checks: you can see it, the weapon reaches it, and it is not locked in combat.", "Tres preguntas: lo ves, el arma lo alcanza y no está trabado en combate."), "04.02")
        {
            Look = [new(weapon.Name, T("Range", "Alcance"), $"{weapon.Range}\"", T("how far it reaches", "hasta dónde llega")), new(target.Name, T("Distance", "Distancia"), $"{distance}\"", T("from your closest model", "desde tu miniatura más cercana")) { Enemy = true }],
            Ask = new(T($"You can see the enemy {target.Name}, and it is not in combat. May you shoot it?", $"Ves a la unidad enemiga {target.Name}, y no está en combate. ¿Puedes dispararle?"), YesNo, Yes, T($"{distance}\" is within {weapon.Range}\", so all three checks are fine.", $"{distance}\" está dentro de {weapon.Range}\", así que las tres preguntas salen bien."))
            { Help = T($"You already know you can see {target.Name} and it is not in combat. Now compare Distance ({distance}\") with Range ({weapon.Range}\").", $"Ya sabes que ves a {target.Name} y no está en combate. Ahora compara la Distancia ({distance}\") con el Alcance ({weapon.Range}\").") },
            Tip = T("Measure before you choose. You may measure at any time. Monsters and vehicles are an exception: you may shoot them in combat, but it is harder to hit.", "Mide antes de elegir. Puedes medir en cualquier momento. Los monstruos y vehículos son una excepción: puedes dispararles en combate, pero es más difícil impactar."),
        };
        foreach (var step in AttackSteps.For(attack, scene.Random)) yield return step;
    }
}

public static class ChargeLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (unit, target) = (scene.Fighter, scene.Holder);
        var distance = scene.Random.Next(4, 11);
        var odds = ChargeDeck.Odds(distance);
        var dice = Throw(2, scene.Random);

        yield return new(T("May this unit charge?", "¿Puede cargar esta unidad?"), T($"{unit.Name} wants to charge an enemy {target.Name}. Check three things first.", $"{unit.Name} quiere cargar contra una unidad enemiga {target.Name}. Revisa antes tres cosas."), "11.02")
        {
            Table = [new(T("An enemy is within 12\"", "Hay un enemigo a 12\" o menos"), T("Yes", "Sí"), true), new(T("It did not advance or fall back", "No avanzó ni se retiró"), T("Yes", "Sí"), true), new(T("It is not in combat already", "No está ya en combate"), T("Yes", "Sí"), true)],
            Ask = new(T($"What if {unit.Name} had advanced this turn?", $"¿Y si {unit.Name} hubiera avanzado en este turno?"), [T("It may still charge", "Todavía puede cargar"), T("It may not charge", "No puede cargar")], T("It may not charge", "No puede cargar"), T("Advancing costs the charge. Plan this in your Movement phase.", "Avanzar cuesta la carga. Planéalo en tu fase de Movimiento."))
            { Help = T("All three checks in the table above must be met. Compare the question with the second line.", "Se deben cumplir las tres condiciones de la tabla de arriba. Compara la pregunta con la segunda línea.") },
        };
        yield return new(T("What must you roll?", "¿Qué debes sacar?"), T("You roll two dice and add them up. The total must cover the whole distance to the target.", "Tiras dos dados y los sumas. El total debe cubrir toda la distancia hasta el blanco."), "11.04")
        {
            Picture = Picture.Charge,
            Look = [new(target.Name, T("Distance", "Distancia"), $"{distance}\"", T("between the closest bases", "entre las bases más cercanas")) { Enemy = true }],
            Ask = new(T("What must the two dice add up to?", "¿Cuánto deben sumar los dos dados?"), [.. Near(distance, distance - 2, distance + 2).Select(n => T($"{n} or more", $"{n} o más"))], T($"{distance} or more", $"{distance} o más"), T($"{distance}\" away means {distance} or more.", $"A {distance}\" significa {distance} o más."))
            { Help = T($"Look at the Distance to {target.Name} above. Your two dice added together must reach at least that whole number in inches.", $"Mira la Distancia hasta {target.Name} arriba. La suma de tus dos dados debe llegar al menos a ese número completo en pulgadas.") },
        };
        yield return new(T("Is it worth the risk?", "¿Vale la pena el riesgo?"), T("Two dice make 7 most often. Below that you will usually get there. Above it you will usually fail.", "Con dos dados, lo más frecuente es el 7. Por debajo, normalmente llegas. Por encima, normalmente fallas."), "11.02")
        {
            Table = [.. new[] { 5, 7, 9, 11 }.Append(distance).Distinct().Order().Select(n => new Row(T($"{n} or more", $"{n} o más"), T($"about {ChargeDeck.Odds(n)} of 100", $"unas {ChargeDeck.Odds(n)} de 100"), n == distance))],
            Ask = new(T("Will this charge usually work?", "¿Funcionará normalmente esta carga?"), YesNo, odds > 50 ? Yes : No, T($"It works about {odds} times out of 100.", $"Funciona unas {odds} veces de 100."))
            { Help = T("Find the row for your distance in the table above. Usually working means it succeeds more than half the time, over 50 out of 100.", "Busca la fila de tu distancia en la tabla de arriba. Que funcione normalmente quiere decir que sale más de la mitad de las veces, más de 50 de 100.") },
            Tip = odds > 50 ? T("Good odds. Think about what happens if it fails anyway.", "Buenas probabilidades. Piensa igual en qué pasa si falla.") : T("Shoot first, or move closer and charge next turn, unless failing costs you nothing.", "Dispara primero, o acércate y carga el próximo turno, a menos que fallar no te cueste nada."),
        };

        var made = dice.Sum() >= distance;
        yield return new(T("Roll the charge", "Tira la carga"), T("Roll 2 dice and add them together.", "Tira 2 dados y súmalos."), "11.02")
        {
            Look = [new(T("You need", "Necesitas"), "Total", $"{distance}+", T("both dice together", "los dos dados juntos"))],
            Roll = new(true, dice, distance, made ? T($"{dice.Sum()}! The charge works.", $"¡{dice.Sum()}! La carga funciona.") : T($"{dice.Sum()}. Too short this time.", $"{dice.Sum()}. Esta vez no alcanza.")) { Together = true },
        };
        yield return made
            ? new(T("You are in combat", "Estás en combate"), T("Every model moves closer, and into contact if it can. The unit must end within 2\" of its target, and not within 2\" of any other enemy.", "Cada miniatura se acerca, y toca al enemigo si puede. La unidad debe terminar a 2\" o menos de su blanco. No puede quedar a 2\" o menos de ningún otro enemigo."), "11.04")
            {
                Ask = new(T($"What does {unit.Name} gain for charging?", $"¿Qué gana {unit.Name} por cargar?"), [T("It fights first", "Combate primero"), T("More attacks", "Más ataques"), T("Better armor", "Mejor armadura")], T("It fights first", "Combate primero"), T("Until the end of the turn it fights before units that did not charge.", "Hasta el final del turno combate antes que las unidades que no cargaron."))
                { Help = T("Think about the order of combat when two units meet. Charging rewards you with timing, not extra stats on the datasheet.", "Piensa en el orden del combate cuando se encuentran dos unidades. Cargar te premia con golpear antes, no con mejores estadísticas.") },
            }
            : new(T("The charge failed", "La carga falló"), T($"{unit.Name} stays exactly where it is. Nothing is lost, but it may now stand in the open.", $"{unit.Name} se queda exactamente donde está. No se pierde nada, pero quizá quedó al descubierto."), "11.02")
            {
                Ask = new(T("Does the unit move part of the way?", "¿La unidad mueve una parte del camino?"), YesNo, No, T("A failed charge does not move at all.", "Una carga fallida no mueve nada."))
                { Help = T($"Read what happens to {unit.Name} right after the charge fails. Does it change position on the table?", $"Lee lo que pasa con {unit.Name} justo cuando falla la carga. ¿Cambia de lugar en la mesa?") },
                Tip = T("The stratagem Command Re-roll lets you roll both dice again for 1 Command Point.", "La estratagema Command Re-roll te deja volver a tirar los dos dados por 1 Punto de Mando."),
            };
    }
}

public static class FightLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var attack = scene.Attack!;
        var (unit, weapon, target) = attack;

        yield return new(T("Pile in", "Acércate (Pile In)"), T("The phase starts with a small step. First your units in combat, then theirs, may move up to 3\" closer. Models that already touch an enemy stay where they are.", "La fase empieza con un paso pequeño. Primero tus unidades en combate, después las de tu rival, pueden acercarse hasta 3\". Las miniaturas que ya tocan a un enemigo se quedan donde están."), "12.02")
        {
            Picture = Picture.PileIn,
            Ask = new(T("Why would you pile in?", "¿Para qué te acercas?"), [T("To bring more models into the fight", "Para que combatan más miniaturas"), T("To get away", "Para escapar")], T("To bring more models into the fight", "Para que combatan más miniaturas"), T("Only models within 2\" of the enemy can attack. Three inches often adds one or two.", "Solo pueden atacar las miniaturas a 2\" o menos del enemigo. Tres pulgadas suelen sumar una o dos."))
            { Help = T("A unit only moves closer with this step, never away. Think about which models are not yet close enough to swing.", "En este paso la unidad solo se acerca, nunca se aleja. Piensa en las miniaturas que todavía no están lo bastante cerca para pegar.") },
        };
        yield return new(T("Who fights first?", "¿Quién combate primero?"), T("Units that charged fight first. After that, you and your opponent take turns picking one unit each.", "Las unidades que cargaron combaten primero. Después, tú y tu rival se turnan para elegir una unidad cada uno."), "12.04")
        {
            Ask = new(T($"{unit.Name} charged the enemy {target.Name}. Who fights first?", $"{unit.Name} cargó contra la unidad enemiga {target.Name}. ¿Quién combate primero?"), [T("The unit that charged", "La unidad que cargó"), T("The unit that was charged", "La unidad que recibió la carga")], T("The unit that charged", "La unidad que cargó"), T("That is the reward for charging: you may remove models before they can hit back.", "Ese es el premio por cargar: puedes retirar miniaturas antes de que respondan."))
            { Help = T("The rule above names one group of units that goes before everyone else takes turns. Which of these two is in it?", "La regla de arriba nombra un grupo de unidades que va antes de que todos se turnen. ¿Cuál de estas dos está en ese grupo?") },
        };
        yield return new(T("Choose a weapon", "Elige un arma"), T($"Each model fights with one melee weapon. Here they use {weapon.Name}. The rest is the same as shooting: hit, wound, save, damage.", $"Cada miniatura combate con un arma cuerpo a cuerpo. Aquí usan {weapon.Name}. Lo demás es igual que al disparar: impactar, herir, salvar, daño."), "04.01");
        List<Step> steps = [.. AttackSteps.For(attack, scene.Random)];
        foreach (var step in steps) yield return step;

        var wiped = steps.Any(s => s.Fallen == target.Models);
        yield return wiped
            ? new(T("Nobody hits back", "Nadie responde"), T($"Usually whoever is left in the enemy {target.Name} now fights you. They use the same steps, even in your turn.", $"Normalmente, lo que queda de la unidad enemiga {target.Name} combate ahora contra ti. Sigue los mismos pasos, aunque sea tu turno."), "12.04")
            {
                Ask = new(T($"Who is left in the enemy {target.Name} to hit back?", $"¿Quién queda en la unidad enemiga {target.Name} para responder?"), [T("Nobody", "Nadie"), T("The whole squad", "Toda la escuadra")], T("Nobody", "Nadie"), T("You removed every model before it could fight. That is why it pays to charge first.", "Retiraste todas las miniaturas antes de que pudieran combatir. Por eso conviene cargar primero."))
                { Help = T($"Check the Models removed line in the attack recap right before this step. Compare it with how many were in {target.Name}.", $"Revisa la línea Miniaturas retiradas en el resumen del ataque anterior. Compárala con cuántas había en {target.Name}.") },
            }
            : new(T("They hit back", "Te responden"), T($"Whoever is left in the enemy {target.Name} now fights you, with the same steps. It does not matter that it is your turn.", $"Lo que queda de la unidad enemiga {target.Name} combate ahora contra ti, con los mismos pasos. No importa que sea tu turno."), "12.04")
            {
                Ask = new(T("May your opponent skip this fight?", "¿Puede tu rival saltarse este combate?"), YesNo, No, T("Every unit that is in combat must fight once.", "Toda unidad que está en combate debe combatir una vez."))
                { Help = T("Fighting back is not a choice once a unit is engaged. Ask yourself whether units in combat must fight.", "Responder el combate no es opcional cuando una unidad está trabada. Pregúntate si las unidades en combate están obligadas a combatir.") },
            };
        var consolidateQuestion = wiped
            ? T("The enemy is gone and an objective is 2\" away. What do you do?", "El enemigo ya no está y hay un objetivo a 2\". ¿Qué haces?")
            : T("In another fight, the enemy is gone and an objective is 2\" away. What do you do?", "En otro combate, el enemigo ya no está y hay un objetivo a 2\". ¿Qué haces?");
        yield return new(T("Consolidate", "Consolidar"), T("When everybody has fought, units may move up to 3\" again: toward an enemy that is close, or onto an objective when no enemy is within 3\".", "Cuando todos combatieron, las unidades pueden mover otra vez hasta 3\": hacia un enemigo cercano, o hasta un objetivo cuando no hay enemigos a 3\" o menos."), "12.08")
        {
            Ask = new(consolidateQuestion, [T("Step onto it", "Dar un paso hasta él"), T("Stay", "Quedarse")], T("Step onto it", "Dar un paso hasta él"), T("Those free inches win objectives. Beginners often forget them.", "Esas pulgadas gratis ganan objetivos. Los principiantes suelen olvidarlas."))
            { Help = T("No enemy is left, so check the second option for that 3\" move. The objective is within reach.", "No queda ningún enemigo, así que revisa la segunda opción para ese movimiento de 3\". El objetivo está al alcance.") },
            Tip = T("Careful near fresh enemies. If you step into a unit that has not fought yet, it fights you now.", "Cuidado cerca de enemigos frescos. Si te acercas a una unidad que todavía no ha combatido, combate contra ti ahora."),
        };
    }
}
