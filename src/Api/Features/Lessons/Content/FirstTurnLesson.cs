using Api.Features.Armies;
using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

/// <summary>Advice from the coach, worked out from the numbers of the player's own units.</summary>
public static class FirstTurnLesson
{
    /// <summary>An enemy that arrives from reserve must stay farther away than 8", so its charge needs this much.</summary>
    private const int ReserveCharge = 9;

    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (army, holder) = (scene.Army, scene.Holder);
        var (move, gap) = (holder.Stats.Move, holder.Stats.Move + 3);
        var odds = (int)Math.Round((7 - 3) * 100 / 6.0);
        var fast = army.Units.MaxBy(u => u.Stats.Move)!;
        var reach = fast.Stats.Move + ChargeDeck.Farthest;
        var waiting = army.With("DEEP STRIKE");

        yield return new(T("Three goals", "Tres metas"), T("Nobody wins in the first turn, but many lose their best unit there. Keep it simple.", "Nadie gana en el primer turno, pero muchos pierden ahí su mejor unidad. Que sea simple."), "14.02")
        {
            Table = [new("1", T("Stand on objectives, or close to them", "Estar en los objetivos, o cerca de ellos")), new("2", T("Keep your important units alive", "Mantener vivas tus unidades importantes")), new("3", T("Be ready for your second turn", "Quedar listo para tu segundo turno"))],
            Ask = new(T("What does a good first turn look like?", "¿Cómo es un buen primer turno?"), [T("Safe, and close to objectives", "A salvo y cerca de los objetivos"), T("Far forward, shooting everything", "Muy adelante, disparando a todo")], T("Safe, and close to objectives", "A salvo y cerca de los objetivos"), T("Most points start in round two. Your units must still be there.", "La mayoría de los puntos empiezan en la ronda dos. Tus unidades deben seguir ahí."))
            { Help = T("Compare both options with the three goals listed above. Notice what each one says about keeping units alive.", "Compara ambas opciones con las tres metas de arriba. Fíjate en qué dice cada una sobre mantener vivas las unidades.") },
        };
        yield return new(T("A job for every unit", "Una tarea para cada unidad"), T("Give each unit one job before you start. Then every move is easy to decide.", "Dale una tarea a cada unidad antes de empezar. Así cada movimiento es fácil de decidir."), "14.02")
        {
            Table = [.. army.Units.Select(u => new Row(u.Name, Job(u, holder)))],
            Ask = new(T("Who should stand on the nearest objective?", "¿Quién debería estar en el objetivo más cercano?"), [.. army.Units.Take(3).Append(holder).Distinct().Select(u => u.Name)], holder.Name,
                T($"{holder.Name} counts for {holder.Control} there, the most of your squads.", $"{holder.Name} cuenta {holder.Control} ahí, más que tus otras escuadras."))
            { Help = T("Read the job listed next to each unit in the table above. Look for the one meant to take and hold the nearest objective.", "Lee la tarea que aparece junto a cada unidad en la tabla de arriba. Busca la que debe tomar y sostener el objetivo más cercano.") },
        };
        if (waiting.Count > 0)
        {
            yield return new(T("Who can arrive later?", "¿Quién puede llegar después?"), T("Units with Deep Strike may wait in reserve and land almost anywhere, more than 8\" from every enemy. Normally from round two.", "Las unidades con Deep Strike pueden esperar en reserva. Llegan casi a cualquier lugar, a más de 8\" de todo enemigo. Normalmente desde la ronda dos."), "24.09")
            {
                Picture = Picture.Arrival,
                Look = [new(T("You can keep back", "Puedes reservar"), T("Units", "Unidades"), $"{waiting.Count}", string.Join(", ", waiting.Select(u => u.Name)))],
                Ask = new(T($"A unit lands just outside 8\" and charges. It needs {ReserveCharge}. Will it usually work?", $"Una unidad llega justo fuera de 8\" y carga. Necesita {ReserveCharge}. ¿Funcionará normalmente?"), YesNo, No, T($"It works about {ChargeDeck.Odds(ReserveCharge)} times out of 100. Land where the unit is useful even if the charge fails.", $"Funciona unas {ChargeDeck.Odds(ReserveCharge)} veces de 100. Llega a un lugar donde la unidad sirva aunque la carga falle."))
                { Help = T("Two dice make 7 most often. Compare 9 with 7 to judge whether the roll succeeds more than half the time.", "Con dos dados lo más común es sacar 7. Compara 9 con 7 para juzgar si la tirada sale más de la mitad de las veces.") },
                Tip = T("Do not keep everything back. You need units on the objectives in round two.", "No reserves todo. Necesitas unidades en los objetivos en la ronda dos."),
            };
        }

        yield return new(T("Move onto the objective", "Muévete al objetivo"), T($"The nearest objective is {gap}\" away and {holder.Name} moves {move}\". An advance adds 1 dice.", $"El objetivo más cercano está a {gap}\" y {holder.Name} mueve {move}\". Avanzar suma 1 dado."), "09.06")
        {
            Look = [new(holder.Name, MoveLabel, $"{move}\"", T("a normal move", "un movimiento normal")), new(T("The objective", "El objetivo"), T("Distance", "Distancia"), $"{gap}\"", T("from your front model", "desde tu miniatura de adelante"))],
            Ask = new(T("What must the dice show?", "¿Qué debe sacar el dado?"), [T("2 or more", "2 o más"), T("3 or more", "3 o más"), "6"], T("3 or more", "3 o más"), T($"{gap} - {move} = 3. That works about {odds} times out of 100.", $"{gap} - {move} = 3. Funciona unas {odds} veces de 100."))
            { Help = T($"Subtract {holder.Name}'s Move ({move}\") from the Distance ({gap}\"). That remainder is the lowest dice roll that reaches the objective.", $"Resta el Movimiento de {holder.Name} ({move}\") a la Distancia ({gap}\"). Lo que falta es el resultado más bajo que llega al objetivo.") },
            Tip = T("Round one is the best time to advance. There is rarely anything to charge.", "La ronda uno es el mejor momento para avanzar. Casi nunca hay algo contra qué cargar."),
        };
        yield return new(T("Stay out of reach", "Mantente fuera de su alcance"), T($"Ask of every unit: what could charge it next turn? Your own fastest unit is {fast.Name}. Expect something like it on the other side.", $"Pregúntate por cada unidad: ¿qué podría cargar contra ella el próximo turno? Tu unidad más rápida es {fast.Name}. Espera algo parecido del otro lado."), "11.02")
        {
            Look = [new(fast.Name, MoveLabel, $"{fast.Stats.Move}\"", T("its move", "su movimiento")), new(T("Any charge", "Cualquier carga"), T("Up to", "Hasta"), $"{ChargeDeck.Farthest}\"", T("two sixes", "dos seises"))],
            Ask = new(T("How far away is really safe?", "¿A qué distancia estás de verdad a salvo?"), [.. Near(reach + 1, ChargeDeck.Farthest, fast.Stats.Move + 6).Select(n => $"{n}\"")], $"{reach + 1}\"",
                T($"{fast.Stats.Move} + {ChargeDeck.Farthest} = {reach}\", so {reach + 1}\" is out of reach. Two sixes are rare, so being a little closer is a fair risk.", $"{fast.Stats.Move} + {ChargeDeck.Farthest} = {reach}\", así que {reach + 1}\" queda fuera de su alcance. Dos seises son raros, así que estar un poco más cerca es un riesgo razonable."))
            { Help = T($"Add {fast.Name}'s Move ({fast.Stats.Move}\") to the longest possible charge ({ChargeDeck.Farthest}\"). You need to stand beyond that total to be safe.", $"Suma el Movimiento de {fast.Name} ({fast.Stats.Move}\") a la carga más larga posible ({ChargeDeck.Farthest}\"). Debes quedar más lejos de ese total para estar a salvo.") },
        };
        yield return new(T("Shoot, or stay hidden?", "¿Disparar, o seguir oculta?"), T("Infantry in terrain that does not shoot stays hidden: only enemies within 15\" can see it. Shooting gives it away, for this turn and the next.", "La infantería en terreno que no dispara sigue oculta: solo la ven los enemigos a 15\" o menos. Disparar la delata, en este turno y en el siguiente."), "13.09")
        {
            Ask = new(T($"{holder.Name} could fire a few shots at a tank, or stay hidden on the objective. What does the coach advise?", $"{holder.Name} podría hacer unos disparos a un tanque, o seguir oculta en el objetivo. ¿Qué aconseja el entrenador?"), [T("Stay hidden", "Seguir oculta"), T("Shoot", "Disparar")], T("Stay hidden", "Seguir oculta"), T("A few weak shots change little. A living squad on the objective gives points in every round.", "Unos pocos disparos débiles cambian poco. Una escuadra viva en el objetivo da puntos en cada ronda."))
            { Help = T("Weigh a few low-impact shots against staying unseen for two turns. What matters more for winning objectives?", "Compara unos pocos disparos débiles con que nadie vea a tu unidad por dos turnos. ¿Qué importa más para ganar objetivos?") },
            Picture = Picture.Hidden,
            Tip = T("Shoot with units that can remove something, or that are seen anyway.", "Dispara con unidades que puedan eliminar algo, o que se ven de todos modos."),
        };
        yield return new(T("Before you say \"your turn\"", "Antes de decir \"te toca\""), T("Go through this list. It takes ten seconds and saves matches.", "Repasa esta lista. Toma diez segundos y salva partidas."), "07.02")
        {
            Table =
            [
                new(T("Every unit moved?", "¿Moviste todas las unidades?"), T("You cannot go back", "No puedes volver atrás")), new(T("Squads together?", "¿Escuadras juntas?"), T("A squadmate within 2\", all within 9\"", "Una compañera a 2\" o menos, todas dentro de 9\"")),
                new(T("Infantry inside terrain?", "¿Infantería dentro del terreno?"), T("Not just behind it", "No solo detrás")), new(T("A Command Point left?", "¿Te queda un Punto de Mando?"), T("For their turn", "Para el turno de tu rival")),
                new(T("Best unit safe?", "¿A salvo tu mejor unidad?"), T("Count their Move plus 12\"", "Cuenta su Movimiento más 12\"")),
            ],
        };
    }

    private static string Job(Unit unit, Unit holder)
    {
        var range = unit.Weapons.Select(w => w.Range).DefaultIfEmpty().Max();

        return unit == holder ? T("Take the nearest objective and stay", "Toma el objetivo más cercano y quédate")
            : unit.Has("DEEP STRIKE") ? T("May wait in reserve and land from round two", "Puede esperar en reserva y llegar desde la ronda dos")
            : unit.IsBig ? T("Stand where it sees much and few can reach it", "Colócala donde vea mucho y pocos la alcancen")
            : unit.Has("CHARACTER") ? T("Stay with a squad, never alone in front", "Quédate con una escuadra, nunca solo al frente")
            : range <= 12 ? T($"Stay hidden until enemies come within {range}\"", $"Sigue oculta hasta que haya enemigos a {range}\" o menos")
            : T("Take the second objective", "Toma el segundo objetivo");
    }
}
