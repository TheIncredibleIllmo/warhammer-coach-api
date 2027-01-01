using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>Your first turn: what is safe, what can wait and what wins.</summary>
public static class OpeningDeck
{
    private static readonly Threat[] Threats = [new(6, 17), new(6, 19), new(12, 22), new(5, 18)];

    private static Call[] Calls =>
    [
        new("reserves", T("It is the first battle round and a unit waits in reserve", "Es la primera ronda de batalla y una unidad espera en reserva"), T("Can it arrive in your Movement phase?", "¿Puede llegar en tu fase de Movimiento?"), YesNo, No, T("Reserves normally arrive from the second round. Plan your first turn without them.", "Las reservas normalmente llegan desde la segunda ronda. Planea tu primer turno sin ellas."), "20.03"),
        new("hidden", T("Your infantry stands in a ruin and did not shoot this turn or the last. An enemy is 18\" away", "Tu infantería está en una ruina y no disparó en este turno ni en el anterior. Hay un enemigo a 18\""), T("Can the enemy see it?", "¿Puede verla el enemigo?"), YesNo, No, T("Quiet infantry in a ruin stays hidden beyond 15\". A safe place to wait.", "La infantería que no dispara en una ruina sigue oculta más allá de 15\". Un lugar seguro para esperar."), "13.09"),
        new("hidden-shot", T("Your infantry stands in a ruin and shot this turn", "Tu infantería está en una ruina y disparó en este turno"), T("Is it still hidden?", "¿Sigue oculta?"), YesNo, No, T("Shooting gives it away, this turn and the next. Decide if the shots are worth it.", "Disparar la delata, en este turno y en el siguiente. Decide si los disparos valen la pena."), "13.09"),
        new("points", T("You took an objective this turn. Most main missions pay at the end of your Command phase", "Tomaste un objetivo en este turno. La mayoría de las misiones principales pagan al final de tu fase de Mando"), T("When do you get the points?", "¿Cuándo recibes los puntos?"), [T("Right now", "Ahora mismo"), T("In your next turn", "En tu próximo turno")], T("In your next turn", "En tu próximo turno"), T("You must still hold it after your opponent's turn. Leave somebody there who can survive.", "Todavía debes tenerlo después del turno de tu rival. Deja ahí a alguien que pueda sobrevivir."), T("Mission deck", "Mazo de misiones")),
        new("priority", T("You can hold an objective, or chase a kill in the open", "Puedes mantener un objetivo, o salir al descubierto por una baja"), T("What does the coach advise?", "¿Qué aconseja el entrenador?"), [T("Hold the objective", "Mantener el objetivo"), T("Chase the kill", "Buscar la baja")], T("Hold the objective", "Mantener el objetivo"), T("Most missions pay for ground you hold. A kill that leaves you in the open often costs more than it earns.", "La mayoría de las misiones pagan por el terreno que mantienes. Una baja que te deja al descubierto suele costar más de lo que da."), "14.02"),
        new("focus", T("Three squads can shoot. Two enemy units are in range", "Tres escuadras pueden disparar. Hay dos unidades enemigas al alcance"), T("What does the coach advise?", "¿Qué aconseja el entrenador?"), [T("Finish one unit", "Acabar con una unidad"), T("Spread the shots", "Repartir los disparos")], T("Finish one unit", "Acabar con una unidad"), T("A damaged unit fights and scores until it is gone. Removing one unit is better than damaging two.", "Una unidad dañada combate y puntúa hasta que desaparece. Eliminar una unidad es mejor que dañar dos."), "10.02"),
        new("spend", T("You have 1 Command Point and nothing important is at stake", "Tienes 1 Punto de Mando y no hay nada importante en juego"), T("What does the coach advise?", "¿Qué aconseja el entrenador?"), [T("Keep it", "Guardarlo"), T("Spend it now", "Gastarlo ahora")], T("Keep it", "Guardarlo"), T("A point kept can save your best unit in your opponent's turn.", "Un punto guardado puede salvar a tu mejor unidad en el turno de tu rival."), "15.01"),
    ];

    public sealed record Threat(int Move, int Distance);

    public static IEnumerable<Card> Cards() => Threats.Select(Build).Concat(Calls.Select(c => c.ToCard("opening")));

    /// <summary>A unit can move and then charge up to 12". Beyond that, it cannot reach you this turn.</summary>
    public static bool CanReach(Threat threat) => threat.Move + ChargeDeck.Farthest >= threat.Distance;

    private static Card Build(Threat threat) =>
        new($"opening-threat-{threat.Move}-{threat.Distance}", "opening", T("Could it charge you next turn?", "¿Podría cargar contra ti el próximo turno?"),
            [new(T("Enemy Move", "Movimiento enemigo"), $"{threat.Move}\""), new(T("Distance", "Distancia"), $"{threat.Distance}\"")],
            YesNo, CanReach(threat) ? Yes : No,
            T($"Add its Move to the longest charge: {threat.Move} + {ChargeDeck.Farthest} = {threat.Move + ChargeDeck.Farthest}\". Stay farther away than that to be safe.", $"Suma su Movimiento a la carga más larga: {threat.Move} + {ChargeDeck.Farthest} = {threat.Move + ChargeDeck.Farthest}\". Quédate más lejos que eso para estar a salvo."), "11.02");
}
