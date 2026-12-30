using Api.Common;
using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>The five phases, and what one choice does to the next.</summary>
public static class TurnDeck
{
    private static Call[] Calls =>
    [
        new("advance-charge", T("Your unit advanced", "Tu unidad avanzó"), T("Can it charge this turn?", "¿Puede cargar en este turno?"), YesNo, No, T("Advancing buys distance and costs you the charge.", "Avanzar te da distancia y te cuesta la carga."), "09.06"),
        new("advance-assault", T("Your unit advanced and has Assault weapons", "Tu unidad avanzó y tiene armas Assault"), T("Can it shoot those weapons?", "¿Puede disparar esas armas?"), YesNo, Yes, T("Assault weapons are made for this. Only they can fire after an advance.", "Las armas Assault están hechas para esto. Solo ellas pueden disparar después de avanzar."), "10.05"),
        new("advance-shoot", T("Your unit advanced and has no Assault weapons", "Tu unidad avanzó y no tiene armas Assault"), T("Can it shoot?", "¿Puede disparar?"), YesNo, No, T("After an advance, only Assault weapons can fire.", "Después de avanzar, solo pueden disparar las armas Assault."), "10.04"),
        new("fallback-shoot", T("Your unit fell back from combat", "Tu unidad se retiró del combate"), T("Can it shoot this turn?", "¿Puede disparar en este turno?"), YesNo, No, T("Falling back gets the unit out, but it gives up shooting and charging.", "Retirarse saca a la unidad de ahí, pero renuncia a disparar y a cargar."), "09.07"),
        new("fallback-charge", T("Your unit fell back from combat", "Tu unidad se retiró del combate"), T("Can it charge this turn?", "¿Puede cargar en este turno?"), YesNo, No, T("Falling back gives up both shooting and charging for the turn.", "Retirarse renuncia a disparar y a cargar durante el turno."), "09.07"),
        new("charge-range", T("The nearest enemy is 13\" away", "El enemigo más cercano está a 13\""), T("Can your unit declare a charge?", "¿Puede tu unidad declarar una carga?"), YesNo, No, T("You need an enemy within 12\" to declare one.", "Necesitas un enemigo a 12\" o menos para declararla."), "11.02"),
        new("charge-first", T("Your unit just made a charge move", "Tu unidad acaba de hacer un movimiento de carga"), T("Does it fight before units that did not charge?", "¿Combate antes que las unidades que no cargaron?"), YesNo, Yes, T("A charging unit gains Fights First until the end of the turn.", "Una unidad que carga gana Fights First hasta el final del turno."), "11.04"),
        new("shoot-engaged", T("Enemy infantry is locked in combat with your squad", "La infantería enemiga está trabada en combate con tu escuadra"), T("Can another of your squads shoot at it?", "¿Puede dispararle otra de tus escuadras?"), YesNo, No, T("Units that are engaged are off limits as targets. Monsters and vehicles have their own exception.", "Las unidades trabadas no se pueden elegir como blanco. Los monstruos y vehículos tienen su propia excepción."), "04.02"),
        new("shock-action", T("Your unit is battle-shocked", "Tu unidad está acobardada"), T("Can it start an action?", "¿Puede empezar una acción?"), YesNo, No, T("A battle-shocked unit cannot start actions, and it holds no ground either.", "Una unidad acobardada no puede empezar acciones, y tampoco mantiene terreno."), "16.01"),
        new("shock-half", T("Your unit of 10 has 5 models left", "A tu unidad de 10 le quedan 5 miniaturas"), T("Does it take a battle-shock roll in your Command phase?", "¿Hace una tirada de acobardamiento en tu fase de Mando?"), YesNo, Yes, T("Exactly half counts. The roll is for units at half-strength or below.", "La mitad exacta cuenta. La tirada es para unidades a la mitad de su fuerza o menos."), "08.03"),
        new("shock-tank", T("Your tank had 16 wounds and has 8 left", "Tu tanque tenía 16 heridas y le quedan 8"), T("Does it take a battle-shock roll in your Command phase?", "¿Hace una tirada de acobardamiento en tu fase de Mando?"), YesNo, Yes, T("A single model counts its wounds. Exactly half is enough for the roll.", "Una sola miniatura cuenta sus heridas. La mitad exacta basta para la tirada."), "08.03"),
        new("command-points", T("It is your opponent's Command phase", "Es la fase de Mando de tu rival"), T("Do you gain a Command Point?", "¿Ganas un Punto de Mando?"), YesNo, Yes, T("Both players gain one in every Command phase, so spend them on both turns.", "Los dos jugadores ganan uno en cada fase de Mando, así que gástalos en los dos turnos."), "08.02"),
        new("stratagem-twice", T("You already used Command Re-roll this phase", "Ya usaste Command Re-roll en esta fase"), T("Can you use it again this phase?", "¿Puedes usarla otra vez en esta fase?"), YesNo, No, T("Each player can use the same stratagem only once per phase.", "Cada jugador puede usar la misma estratagema solo una vez por fase."), "15.01"),
    ];

    public static IEnumerable<Card> Cards() => Calls.Select(c => c.ToCard("turn")).Concat(Phases.All.Skip(1).Select(BuildOrder));

    private static Card BuildOrder(string next)
    {
        var current = Phases.All[Phases.All.ToList().IndexOf(next) - 1];
        var name = Phases.Name(current);

        return new Card(
            $"turn-after-{current.ToLowerInvariant()}",
            "turn",
            T("Which phase comes next?", "¿Qué fase sigue?"),
            [new(T("You just finished", "Acabas de terminar"), T($"{name} phase", $"Fase de {name}"))],
            [.. Phases.All.Where(p => p != current).Select(Phases.Name)], Phases.Name(next), T($"A turn runs {string.Join(", ", Phases.All.Select(Phases.Name))}.", $"Un turno va así: {string.Join(", ", Phases.All.Select(Phases.Name))}."), "07.02");
    }
}
