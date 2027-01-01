using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class MoveLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (unit, enemy) = (scene.Holder, scene.Fighter);
        var move = unit.Stats.Move;
        var die = scene.Random.Next(1, 7);
        var reach = enemy.Stats.Move + ChargeDeck.Farthest;

        yield return new(T("Choose how to move", "Elige cómo mover"), T("Each unit picks one kind of move. Going farther costs you something later in the turn.", "Cada unidad elige un tipo de movimiento. Ir más lejos te cuesta algo más tarde en el turno."), "09.02")
        {
            Table =
            [
                new(T("Stay", "Quedarse"), T("0\". Nothing lost", "0\". No pierdes nada")), new(T("Normal move", "Movimiento normal"), T($"{move}\". Shoot and charge as usual", $"{move}\". Dispara y carga como siempre")),
                new(T("Advance", "Avanzar"), T($"{move}\" plus 1 dice. No charge, only Assault weapons shoot", $"{move}\" más 1 dado. Sin carga, solo disparan las armas Assault")), new(T("Fall back", "Retirarse"), T($"{move}\", to leave combat. No shooting, no charge", $"{move}\", para salir del combate. Sin disparos ni carga")),
            ],
            Ask = new(T($"{unit.Name} should move, shoot and maybe charge. Which move?", $"{unit.Name} debe mover, disparar y quizá cargar. ¿Qué movimiento?"), [T("Normal move", "Movimiento normal"), T("Advance", "Avanzar"), T("Fall back", "Retirarse")], T("Normal move", "Movimiento normal"), T("Only a normal move keeps shooting and charging open.", "Solo un movimiento normal deja abiertos el disparo y la carga.")) { Help = T("Compare the moves in the table. Check what each allows later in the turn.", "Compara los movimientos de la tabla. Revisa qué permite cada uno después en el turno.") },
        };
        yield return new(T("Normal move", "Movimiento normal"), T("Measure from the front of the base, move, and measure to the front of the base again. You may walk through your own models, but not through enemies.", "Mide desde el frente de la base, mueve, y mide otra vez hasta el frente de la base. Puedes pasar a través de tus propias miniaturas, pero no de las enemigas."), "09.05")
        {
            Look = [new(unit.Name, MoveLabel, $"{move}\"", T("for each model", "por cada miniatura"))],
            Ask = new(T($"How far may each model of {unit.Name} go?", $"¿Cuánto puede mover cada miniatura de {unit.Name}?"), [.. Near(move, move + 6, move * 2, move - 2).Select(n => $"{n}\"")], $"{move}\"", T($"M is {move}\". You may stop earlier.", $"M es {move}\". Puedes detenerte antes.")) { Help = T($"Look for M beside {unit.Name}; it shows the distance for each model.", $"Busca la M junto a {unit.Name}; indica la distancia para cada miniatura.") },
        };
        yield return new(T("Advance", "Avanzar"), T("In a hurry? Roll 1 dice and add it to the Move. You roll once for the whole unit.", "¿Tienes prisa? Tira 1 dado y súmalo al Movimiento. Tiras una vez por toda la unidad."), "09.06")
        {
            Look = [new(unit.Name, MoveLabel, $"{move}\"", T("the usual distance", "la distancia de siempre")), new(T("Your roll", "Tu tirada"), T("Dice", "Dado"), $"{die}", T("rolled just now", "recién tirado"))],
            Ask = new(T("How far can it move now?", "¿Cuánto mueve ahora?"), [.. Near(move + die, move, move + die + 2, move * 2 + die).Select(n => $"{n}\"")], $"{move + die}\"", T($"{move} + {die} = {move + die}\". The price: no charge this turn.", $"{move} + {die} = {move + die}\". El precio: sin carga en este turno.")) { Help = T($"Add the dice result ({die}) to {unit.Name}'s M of {move}\".", $"Suma el resultado del dado, {die}, a la M de {move}\" de {unit.Name}.") },
            Tip = T("Advance in round one to reach an objective. Later, think twice.", "Avanza en la ronda uno para llegar a un objetivo. Después, piénsalo dos veces."),
        };
        yield return new(T("Do not get stuck", "No te quedes trabado"), T("Within 2\" of an enemy you are locked in combat. A normal move or an advance must end farther away than that.", "A 2\" o menos de un enemigo estás trabado en combate. Un movimiento normal o un avance debe terminar más lejos que eso."), "03.04")
        {
            Ask = new(T("May a normal move end 1\" from an enemy?", "¿Puede un movimiento normal terminar a 1\" de un enemigo?"), YesNo, No, T("That would be combat, and only a charge gets you there.", "Eso sería combate, y solo una carga te lleva ahí.")) { Help = T("Compare the proposed distance with the distance that puts you in combat.", "Compara la distancia propuesta con la distancia que te traba en combate.") },
            Picture = Picture.Engagement,
        };
        yield return new(T("Stay together", "Manténganse juntas"), T("After every move, each model needs a squadmate within 2\", and the whole unit must fit within 9\".", "Después de cada movimiento, cada miniatura necesita una compañera a 2\" o menos. Toda la unidad debe caber dentro de 9\"."), "03.03")
        {
            Ask = new(T("One model ends 3\" away from its nearest squadmate. Is that allowed?", "Una miniatura termina a 3\" de su compañera más cercana. ¿Está permitido?"), YesNo, No, T("Its nearest squadmate must be within 2\". Move it closer.", "Su compañera más cercana debe estar a 2\" o menos. Acércala.")) { Help = T("Compare the distance to the nearest squadmate with the limit in the text.", "Compara la distancia a la compañera más cercana con el límite del texto.") },
            Picture = Picture.Coherency,
            Tip = T("Put the models down in a loose clump. It is easy to check and quick to move.", "Coloca las miniaturas en un grupo suelto. Es fácil de revisar y rápido de mover."),
        };
        yield return new(T("Look at the danger", "Mira el peligro"), T("Before you stop, ask what can reach you. An enemy can move and then charge up to 12\".", "Antes de detenerte, pregúntate qué puede alcanzarte. Un enemigo puede mover y después cargar hasta 12\"."), "11.02")
        {
            Picture = Picture.Threat,
            Look = [new(enemy.Name, MoveLabel, $"{enemy.Stats.Move}\"", T("its move", "su movimiento")) { Enemy = true }, new(T("Any charge", "Cualquier carga"), T("Up to", "Hasta"), $"{ChargeDeck.Farthest}\"", T("two sixes", "dos seises"))],
            Ask = new(T("How close is too close?", "¿Qué distancia es demasiado cerca?"), [.. Near(reach, enemy.Stats.Move, ChargeDeck.Farthest, reach + 6).Select(n => $"{n}\"")], $"{reach}\"", T($"{enemy.Stats.Move} + {ChargeDeck.Farthest} = {reach}\". Beyond that, it cannot charge you next turn.", $"{enemy.Stats.Move} + {ChargeDeck.Farthest} = {reach}\". Más allá de eso, no puede cargar contra ti el próximo turno.")) { Help = T($"Add {enemy.Name}'s M of {enemy.Stats.Move}\" to the maximum charge shown.", $"Suma la M de {enemy.Stats.Move}\" de {enemy.Name} a la carga máxima indicada.") },
        };
        yield return new(T("Through the wall, or around it?", "¿Atravesar el muro o rodearlo?"), T("Infantry walks straight through the walls of a ruin. A vehicle only drives through parts up to 2\" high. It has to go around a higher wall, or climb over it. Nobody may stop inside a wall.", "La infantería camina directo a través de los muros de una ruina. Un vehículo solo atraviesa partes de hasta 2\" de alto. Un muro más alto lo tiene que rodear o trepar. Nadie puede detenerse dentro de un muro."), "13.06")
        {
            Ask = new(T("A tank stands in front of a wall that is 5\" high. May it drive straight through?", "Un tanque está frente a un muro de 5\" de alto. ¿Puede atravesarlo de frente?"), YesNo, No, T("The wall is higher than 2\". The tank goes around it or climbs over it, and climbing uses up distance too.", "El muro mide más de 2\". El tanque lo rodea o lo trepa, y trepar también gasta distancia.")) { Help = T("Is a tank infantry or a vehicle? Then compare the height of the wall with the limit in the text.", "¿Un tanque es infantería o vehículo? Luego compara la altura del muro con el límite del texto.") },
            Picture = Picture.Walls,
            Tip = T("Plan the way of your big models first. They are the ones that get stuck.", "Planea primero el camino de tus miniaturas grandes. Son las que se atoran."),
        };
        yield return new(T("Block their view", "Tápales la vista"), T("If every line between two models crosses a ruin, they cannot see each other. The ruin blocks the view even when you can look through its windows. A ruin does not block view if either model stands inside it.", "Si todas las líneas entre dos miniaturas cruzan una ruina, no se ven. La ruina tapa la vista aunque puedas mirar por sus ventanas. Si una de las dos está dentro de esa ruina, no tapa la vista."), "13.10")
        {
            Ask = new(T($"{unit.Name} moves behind a ruin. Every line from {enemy.Name} to them crosses it. May {enemy.Name} shoot them?", $"{unit.Name} se mueve detrás de una ruina. Todas las líneas desde {enemy.Name} hasta la unidad la cruzan. ¿Puede dispararle {enemy.Name}?"), YesNo, No, T("The ruin lies between them, so they cannot see each other. What cannot be seen cannot be shot.", "La ruina está entre las dos unidades, así que no se ven. A lo que no se ve no se le puede disparar.")) { Help = T("First decide whether the enemy can see the unit. Look for a ruin that every line crosses and that neither of them stands in.", "Primero decide si el enemigo ve a la unidad. Busca una ruina que crucen todas las líneas y en la que no esté ninguna de las dos.") },
            Picture = Picture.Sight,
            Tip = T("Get down to the height of your model and look at the table from there.", "Agáchate a la altura de tu miniatura y mira la mesa desde ahí."),
        };
        yield return new(T("End in cover", "Termina en cobertura"), T("Terrain is your best friend. Infantry inside a ruin has cover: when enemies shoot it, they need 1 more on the dice to hit. A 3 no longer hits, a 4 does.", "El terreno es tu mejor amigo. La infantería dentro de una ruina tiene cobertura: cuando los enemigos le disparan, necesitan 1 más en el dado para impactarla. Un 3 ya no impacta, un 4 sí."), "13.08")
        {
            Ask = new(T("An enemy normally hits on a 4 or more when it shoots. What does it need to hit your unit in cover?", "Un enemigo normalmente impacta con 4 o más al disparar. ¿Qué necesita para impactar a tu unidad en cobertura?"), Dice.Targets, "5+", T("Cover takes the number from 4 up to 5. So only a 5 or a 6 hits.", "La cobertura sube el número de 4 a 5. Así que solo impactan un 5 o un 6.")) { Help = T("Start with the number the enemy normally needs. Cover adds 1 to it.", "Empieza con el número que el enemigo necesita normalmente. La cobertura le suma 1.") },
            Picture = Picture.Cover,
        };
        yield return new(T("Stay hidden", "Sigue oculta"), T("Infantry inside a ruin is hidden if it has not shot this turn or the last. Only enemies within 15\" can see it.", "La infantería dentro de una ruina está oculta si no disparó en este turno ni en el anterior. Solo la ven los enemigos a 15\" o menos."), "13.09")
        {
            Ask = new(T($"{unit.Name} waits in a ruin and has not shot this turn or the last. An enemy is 18\" away. Can it see them?", $"{unit.Name} espera en una ruina y no disparó en este turno ni en el anterior. Hay un enemigo a 18\". ¿Puede ver a la unidad?"), YesNo, No, T("It is farther than 15\", so the unit is hidden. What cannot be seen cannot be shot.", "Está a más de 15\", así que la unidad está oculta. A lo que no se ve no se le puede disparar.")) { Help = T("Check when a unit in a ruin is hidden, then compare the enemy's distance with the limit for seeing it.", "Revisa cuándo se oculta una unidad en una ruina y compara la distancia del enemigo con el límite para verla.") },
            Picture = Picture.Hidden,
            Tip = T("If a unit has nothing good to do, hide it.", "Si una unidad no tiene nada bueno que hacer, escóndela."),
        };
    }
}
