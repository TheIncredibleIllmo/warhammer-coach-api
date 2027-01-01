using Api.Features.Formats;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class TurnLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (holder, fighter) = (scene.Holder.Name, scene.Fighter.Name);

        yield return new(T("Five phases, always in this order", "Cinco fases, siempre en este orden"), T($"You play a whole turn, then your opponent does. Together that is one battle round. A 1000-point match has {GameFormat.Incursion.Rounds} rounds.", $"Tú juegas un turno completo y después tu rival. Juntos son una ronda de batalla. Una partida de 1000 puntos tiene {GameFormat.Incursion.Rounds} rondas."), "07.02")
        {
            Table =
            [
                new(T("1. Command", "1. Mando"), T("Get a Command Point, test battered units", "Recibe un Punto de Mando, prueba unidades con bajas")), new(T("2. Movement", "2. Movimiento"), T("Move each unit once", "Mueve cada unidad una vez")),
                new(T("3. Shooting", "3. Disparo"), T("Shoot with each unit once", "Dispara con cada unidad una vez")), new(T("4. Charge", "4. Carga"), T("Run into combat", "Corre al combate")), new(T("5. Fight", "5. Combate"), T("Everybody in combat fights", "Combaten todos los que están en combate")),
            ],
            Tip = T("Say the name of each phase out loud when it starts. Your opponent will help you if you forget something.", "Di en voz alta el nombre de cada fase cuando empieza. Tu rival te ayudará si olvidas algo."),
        };
        yield return new(T("1. Command phase", "1. Fase de Mando"), T("A short phase. You collect a Command Point, the money for special tricks. Units with half their models left, or fewer, test their nerve.", "Una fase corta. Recibes un Punto de Mando, el dinero para los trucos especiales. Las unidades con la mitad o menos de sus miniaturas prueban sus nervios."), "08.02")
        {
            Ask = new(T("Who gets a Command Point in your Command phase?", "¿Quién recibe un Punto de Mando en tu fase de Mando?"), [T("Only you", "Solo tú"), T("Both of you", "Los dos"), T("Only your opponent", "Solo tu rival")], T("Both of you", "Los dos"), T("Both players get one in every Command phase, yours and theirs.", "Los dos jugadores reciben uno en cada fase de Mando, la tuya y la de tu rival.")) { Help = T("A Command Point pays for special tricks. Consider who gets one during this phase.", "Un Punto de Mando paga trucos especiales. Piensa en quién recibe uno durante esta fase.") },
        };
        yield return new(T("2. Movement phase", "2. Fase de Movimiento"), T("Pick a unit, move it, then pick the next. This phase wins matches, because objectives are won by standing on them.", "Elige una unidad, muévela y elige la siguiente. Esta fase gana partidas, porque los objetivos se ganan estando en ellos."), "09.02")
        {
            Ask = new(T($"You moved {holder} and started shooting. You forgot {fighter}. May it still move?", $"Moviste {holder} y empezaste a disparar. Olvidaste {fighter}. ¿Todavía puede mover?"), YesNo, No, T("The phases do not go back. Look over all your units before you leave a phase.", "Las fases no vuelven atrás. Repasa todas tus unidades antes de dejar una fase.")) { Help = T("Consider which phase you are in after you start shooting and which phase is used to move.", "Piensa en qué fase estás después de empezar a disparar y qué fase se usa para mover.") },
        };
        yield return new(T("3. Shooting phase", "3. Fase de Disparo"), T("Pick a unit, choose a target, resolve all its shots, then pick the next. Units that made a normal move can shoot as usual.", "Elige una unidad, elige un blanco, resuelve todos sus disparos y elige la siguiente. Las unidades que hicieron un movimiento normal disparan como siempre."), "10.02")
        {
            Ask = new(T($"{holder} has shot. May it shoot again this phase?", $"{holder} ya disparó. ¿Puede disparar otra vez en esta fase?"), YesNo, No, T("Each unit shoots once in your Shooting phase.", "Cada unidad dispara una vez en tu fase de Disparo.")) { Help = T("Check what you do after resolving all of a unit's shots.", "Revisa qué haces después de resolver todos los disparos de una unidad.") },
        };
        yield return new(T("4. Charge phase", "4. Fase de Carga"), T("A charge is a dash into combat. You need an enemy within 12\", and then two dice must cover the distance.", "Una carga es una carrera hacia el combate. Necesitas un enemigo a 12\" o menos, y después dos dados deben cubrir la distancia."), "11.02")
        {
            Ask = new(T($"The nearest enemy is 13\" from {fighter}. May it charge?", $"El enemigo más cercano está a 13\" de {fighter}. ¿Puede cargar?"), YesNo, No, T("It is more than 12\" away, so you cannot even try.", "Está a más de 12\", así que ni siquiera puedes intentarlo.")) { Help = T("Compare the distance to the nearest enemy with the distance needed to try a charge.", "Compara la distancia al enemigo más cercano con la necesaria para intentar una carga.") },
        };
        yield return new(T("5. Fight phase", "5. Fase de Combate"), T("Every unit that is in combat fights, no matter whose turn it is. Then your turn ends.", "Combate toda unidad que está en combate, sin importar de quién es el turno. Después termina tu turno."), "12.04")
        {
            Ask = new(T("It is your turn. Do enemy units in combat fight too?", "Es tu turno. ¿Combaten también las unidades enemigas que están en combate?"), YesNo, Yes, T("Both sides fight in every Fight phase. Only charge when you can survive the hit back.", "Los dos bandos combaten en cada fase de Combate. Carga solo cuando puedas aguantar la respuesta.")) { Help = T("Look at which units fight in this phase and whether the turn matters.", "Mira qué unidades combaten en esta fase y si importa de quién es el turno.") },
        };
    }
}
