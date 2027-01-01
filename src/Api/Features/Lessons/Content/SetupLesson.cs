using Api.Features.Formats;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

/// <summary>What happens before the first turn. From the mission deck, not from the rulebook.</summary>
public static class SetupLesson
{
    private static string Source => T("Mission deck", "Mazo de misiones");

    public static IEnumerable<Step> Steps(Scene scene)
    {
        var size = GameFormat.Incursion;
        var half = size.Points / 2;

        yield return new(T("What you play for", "Por qué juegas"), T($"The player with the most Victory Points (VP) wins after {size.Rounds} rounds. Points come from missions. Removing models only gives points when your mission says so.", $"Gana el jugador con más Puntos de Victoria (VP) después de {size.Rounds} rondas. Los puntos vienen de las misiones. Retirar miniaturas solo da puntos cuando tu misión lo dice."), Source)
        {
            Table = [new(T("Main mission", "Misión principal"), T("up to 45", "hasta 45")), new(T("Secondary missions", "Misiones secundarias"), T("up to 45", "hasta 45")), new(T("Painted army", "Ejército pintado"), "10")],
            Ask = new(T("You removed more models, your opponent has more VP. Who wins?", "Tú retiraste más miniaturas, tu rival tiene más VP. ¿Quién gana?"), [You, Opponent], Opponent, T("Only the points count. That is why this app talks so much about objectives.", "Solo cuentan los puntos. Por eso esta app habla tanto de los objetivos.")) { Help = T("Look at what the opening text says decides the winner, then compare the players.", "Mira qué decide al ganador según el texto inicial y compara a los jugadores.") },
            Tip = T("In your first matches, leave out the secondary missions. The mission deck suggests this for new players.", "En tus primeras partidas, deja fuera las misiones secundarias. El mazo de misiones lo sugiere para jugadores nuevos."),
        };
        yield return new(T("Find your mission", "Encuentra tu misión"), T("Both players show a Force Disposition card. It says what kind of battle your army wants. On your own card, look for your opponent's symbol: that is your main mission.", "Los dos jugadores muestran una carta Force Disposition. Dice qué tipo de batalla quiere tu ejército. En tu propia carta, busca el símbolo de tu rival: esa es tu misión principal."), Source)
        {
            Ask = new(T("Do both players always have the same main mission?", "¿Tienen siempre los dos jugadores la misma misión principal?"), YesNo, No, T("Each reads their own card. You only share a mission when both cards are the same.", "Cada uno lee su propia carta. Solo comparten misión cuando las dos cartas son iguales.")) { Help = T("Look at whose card each player reads and whose symbol they find on it.", "Mira la carta que lee cada jugador y el símbolo que busca en ella.") },
        };
        yield return new(T("Set up the table", "Prepara la mesa"), T("Draw a Deployment card. It shows where the objectives lie and where each army may start. Every objective lies on a piece of terrain.", "Roba una carta Deployment. Muestra dónde están los objetivos y dónde puede empezar cada ejército. Cada objetivo está en un elemento de terreno."), Source)
        {
            Look = [new(T("Your table", "Tu mesa"), T("Size", "Tamaño"), "44\" × 60\"", T("about a dining table", "más o menos una mesa de comedor"))],
            Picture = Picture.Deployment,
            Tip = T("Use a ready-made layout from the official app. It saves half an hour and it is fair.", "Usa una disposición ya hecha de la app oficial. Ahorra media hora y es justa."),
        };
        yield return new(T("Attacker and defender", "Atacante y defensor"), T("Both players roll 1 dice. The winner decides who is the attacker and who is the defender. This does not decide who takes the first turn.", "Los dos jugadores tiran 1 dado. El ganador decide quién es el atacante y quién el defensor. Esto no decide quién juega el primer turno."), Source)
        {
            Ask = new(T("You are the attacker. Do you take the first turn?", "Eres el atacante. ¿Juegas el primer turno?"), [T("Always", "Siempre"), T("We do not know yet", "Todavía no lo sabemos")], T("We do not know yet", "Todavía no lo sabemos"), T("The first turn is another roll, after both armies are on the table.", "El primer turno es otra tirada, cuando los dos ejércitos ya están en la mesa.")) { Help = T("Check what the winner of this roll decides and whether that includes the first turn.", "Revisa qué decide el ganador de esta tirada y si eso incluye el primer turno.") },
        };
        yield return new(T("Who waits?", "¿Quién espera?"), T("Now you write down in secret which units start inside a transport, and which wait in reserve. Reserves arrive later, from round two.", "Ahora escribe en secreto qué unidades empiezan dentro de un transporte y cuáles esperan en reserva. Las reservas llegan después, desde la ronda dos."), "20.01")
        {
            Look = [new(T("Your army", "Tu ejército"), T("Limit", "Límite"), $"{size.Points}", T("points in this match", "puntos en esta partida"))],
            Ask = new(T("Reserves may cost half of the limit at most. How many points is that?", "Las reservas pueden costar como máximo la mitad del límite. ¿Cuántos puntos son?"), Near(half, half / 2, size.Points), $"{half}", T($"Half of {size.Points} is {half}. A unit that has not arrived by the end of round three is lost.", $"La mitad de {size.Points} es {half}. Una unidad que no llegó al final de la ronda tres se pierde.")) { Help = T($"Look at the limit of {size.Points} points and divide it by two.", $"Mira el límite de {size.Points} puntos y divídelo entre dos.") },
        };
        yield return new(T("Put down your units", "Coloca tus unidades"), T("Take turns and place one unit at a time inside your own zone. The defender starts.", "Por turnos, coloquen una unidad a la vez dentro de su propia zona. Empieza el defensor."), Source)
        {
            Ask = new(T("What should you put down first?", "¿Qué deberías colocar primero?"), [T("Units whose place is clear", "Unidades cuyo lugar está claro"), T("The best unit", "La mejor unidad")], T("Units whose place is clear", "Unidades cuyo lugar está claro"), T("Your opponent reacts to what they see. Keep them guessing about your best unit.", "Tu rival reacciona a lo que ve. Que siga adivinando dónde irá tu mejor unidad.")) { Help = T("Players take turns placing units. Think about what your opponent can see as you place yours.", "Los jugadores colocan unidades por turnos. Piensa en lo que tu rival puede ver cuando colocas las tuyas.") },
            Tip = T("Place your squads behind or inside terrain. You do not know yet who shoots first.", "Coloca tus escuadras detrás o dentro del terreno. Todavía no sabes quién dispara primero."),
        };
        yield return new(T("Who starts?", "¿Quién empieza?"), T("Both players roll 1 dice, and the winner takes the first turn. That player goes first in every round.", "Los dos jugadores tiran 1 dado, y el ganador juega el primer turno. Ese jugador va primero en cada ronda."), Source)
        {
            Ask = new(T("Your army is on the table. What should you be ready for?", "Tu ejército está en la mesa. ¿Para qué debes estar listo?"), [T("To shoot first", "Para disparar primero"), T("To be shot at first", "Para que te disparen primero"), T("Both", "Las dos")], T("Both", "Las dos"), T("Both players have the same chance to go first. Hide the units you need to keep safe. Have a plan in case you go first.", "Los dos jugadores tienen la misma probabilidad de empezar. Esconde las unidades que necesitas proteger. Ten un plan por si vas primero.")) { Help = T("Think about what could happen when each player rolls to see who starts.", "Piensa en lo que puede pasar cuando cada jugador tira para ver quién empieza.") },
        };
    }
}
