using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>Who fights, when, and what a unit may do around it.</summary>
public static class FightDeck
{
    private static string You => T("You", "Tú");
    private static string Opponent => T("Your opponent", "Tu rival");

    private static IReadOnlyList<string> Players => [You, Opponent];

    private static Call[] Calls =>
    [
        new("both-sides", T("It is your turn and an enemy unit is locked in combat with yours", "Es tu turno y una unidad enemiga está trabada en combate con la tuya"), T("Does the enemy unit fight too?", "¿La unidad enemiga también combate?"), YesNo, Yes, T("Both players fight in every Fight phase, so expect them to hit back.", "Los dos jugadores combaten en cada fase de Combate, así que espera que te respondan."), "12.04"),
        new("after-charger", T("Your only unit that charged has fought. Nobody else fights first", "Tu única unidad que cargó ya combatió. Nadie más combate primero"), T("Who picks the next unit to fight?", "¿Quién elige la siguiente unidad que combate?"), Players, Opponent, T("After your charger, the choice passes to your opponent. Then you take turns.", "Después de tu unidad que cargó, le toca elegir a tu rival. Después se turnan."), "12.04"),
        new("no-charge", T("It is your turn and no unit on the table fights first", "Es tu turno y ninguna unidad de la mesa combate primero"), T("Who picks the first unit to fight?", "¿Quién elige la primera unidad que combate?"), Players, You, T("Picking starts with the player whose turn it is. Start with the fight that matters most.", "Empieza a elegir el jugador que tiene el turno. Empieza por el combate que más importa."), "12.04"),
        new("must-fight", T("Your unit is in combat but you would rather wait", "Tu unidad está en combate, pero preferirías esperar"), T("May you skip its fight?", "¿Puedes saltarte su combate?"), YesNo, No, T("Every unit that can fight must fight. Only the small moves before and after are optional.", "Toda unidad que puede combatir debe hacerlo. Solo son opcionales los pasos pequeños de antes y después."), "12.04"),
        new("pile-in", T("The Fight phase starts and your unit is in combat", "Empieza la fase de Combate y tu unidad está en combate"), T("How far may its models step closer first?", "¿Cuánto pueden acercarse primero sus miniaturas?"), ["1\"", "3\"", "6\""], "3\"", T("Piling in is up to 3\", toward the enemy. It brings more models into the fight.", "Puedes acercarte hasta 3\" hacia el enemigo. Así entran más miniaturas al combate."), "12.03"),
        new("base-contact", T("One of your models already touches an enemy model", "Una de tus miniaturas ya toca a una miniatura enemiga"), T("Can it move when you pile in?", "¿Puede moverse cuando te acercas?"), YesNo, No, T("Models that touch the enemy are pinned. Move the ones behind them.", "Las miniaturas que tocan al enemigo quedan fijas. Mueve las que están detrás."), "12.03"),
        new("one-weapon", T("Your model has a fist and a sword", "Tu miniatura tiene un puño y una espada"), T("How many melee weapons does it attack with?", "¿Con cuántas armas cuerpo a cuerpo ataca?"), [T("One", "Una"), T("Both", "Las dos")], T("One", "Una"), T("In combat each model picks one melee weapon. When shooting it may use several.", "En combate cada miniatura elige un arma cuerpo a cuerpo. Al disparar puede usar varias."), "04.01"),
        new("order", T("The Fight phase begins", "Empieza la fase de Combate"), T("What happens first?", "¿Qué pasa primero?"), [T("Units step closer", "Las unidades se acercan"), T("Chargers attack", "Atacan las que cargaron"), T("Everybody attacks", "Atacan todos")], T("Units step closer", "Las unidades se acercan"), T("Both players pile in first. Only then does anybody attack.", "Primero los dos jugadores se acercan. Solo después ataca alguien."), "12.02"),
        new("consolidate", T("Your unit has fought. No enemy is within 3\", but an objective is", "Tu unidad ya combatió. No hay enemigos a 3\" o menos, pero sí un objetivo"), T("Can it step onto the objective?", "¿Puede dar un paso hasta el objetivo?"), YesNo, Yes, T("With nobody left close by, the last 3\" may take you onto an objective. That wins games.", "Si no queda nadie cerca, las últimas 3\" pueden llevarte a un objetivo. Eso gana partidas."), "12.08"),
    ];

    public static IEnumerable<Card> Cards() => Calls.Select(c => c.ToCard("fight"));
}
