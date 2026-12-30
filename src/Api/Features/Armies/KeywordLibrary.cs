using Api.Common;

namespace Api.Features.Armies;

/// <summary>Weapon abilities and core abilities in our own words, each checked against section 24 of the core rules.</summary>
public static class KeywordLibrary
{
    private static string Dice(string count) => count == "1" ? T("1 more die", "1 dado más") : T($"{count} more dice", $"{count} dados más");

    /// <param name="Means">Gets the number of the ability, such as "2" or "D3", and returns the explanation.</param>
    private sealed record Entry(string Rule, Func<string, string> Means);

    private static readonly PerLanguage<Dictionary<string, Entry>> Entries = new(() => new()
    {
        ["ANTI"] = new("24.03", _ => T("Very good against one kind of unit. Against that kind, a wound roll of the number shown or more is a critical wound, however tough the target is.", "Muy buena contra un tipo de unidad. Contra ese tipo, una tirada para herir igual o mayor que el número indicado es una herida crítica, sin importar qué tan resistente sea el blanco.")),
        ["ASSAULT"] = new("24.04", _ => T("You may still shoot this weapon after the unit advanced.", "Puedes disparar esta arma aunque la unidad haya avanzado.")),
        ["BLAST"] = new("24.05", x => T($"Good against big squads: {Dice(x)} per weapon for every 5 models in the target.", $"Buena contra escuadras grandes: {Dice(x)} por arma por cada 5 miniaturas del blanco.")),
        ["CLEAVE"] = new("24.06", x => T($"Good against big squads in combat: {Dice(x)} per weapon for every 5 models in the target, if all its attacks go at one unit.", $"Buena en combate contra escuadras grandes: {Dice(x)} por arma por cada 5 miniaturas del blanco, si todos sus ataques van contra una sola unidad.")),
        ["CLOSE-QUARTERS"] = new("24.07", _ => T("You may shoot it while enemies are in combat with the unit. Outside combat, a model on foot shoots either these weapons or its other guns, not both.", "Puedes dispararla mientras la unidad está trabada en combate. Fuera del combate, una miniatura a pie dispara estas armas o sus otras armas, no las dos.")),
        ["PISTOL"] = new("24.27", _ => T("The older name of Close-quarters: you may shoot it while enemies are in combat with the unit.", "El nombre antiguo de Close-quarters: puedes dispararla mientras la unidad está trabada en combate.")),
        ["DEVASTATING WOUNDS"] = new("24.10", _ => T("A critical wound, normally a 6, skips the save. The target takes the damage as mortal wounds, and one attack removes one model at most.", "Una herida crítica, normalmente un 6, se salta la salvación. El blanco recibe el daño como heridas mortales, y un ataque retira como mucho una miniatura.")),
        ["EXTRA ATTACKS"] = new("24.11", _ => T("The model fights with this weapon and with one of its other melee weapons too.", "La miniatura combate con esta arma y además con otra de sus armas de combate.")),
        ["HAZARDOUS"] = new("24.15", _ => T("Strong, but it can hurt you. After the unit has attacked, roll one hazard roll for each of these weapons you used.", "Fuerte, pero puede lastimarte. Cuando la unidad termina de atacar, haz una tirada de riesgo por cada una de estas armas que usaste.")),
        ["HEAVY"] = new("24.16", _ => T("Stand still to aim: 1 better to hit if no model moved more than 3\", the unit did not arrive this turn and no enemy is in combat with it.", "Quédate quieto para apuntar: impacta con 1 menos si ninguna miniatura se movió más de 3\", la unidad no llegó este turno y no está trabada en combate.")),
        ["HUNTER"] = new("", _ => T("This way of using the weapon is only for the targets named here.", "Esta forma de usar el arma es solo para los blancos que se nombran aquí.")),
        ["IGNORES COVER"] = new("24.18", _ => T("Hiding does not help the target: it gets no cover against this weapon.", "Esconderse no le sirve al blanco: no tiene cobertura contra esta arma.")),
        ["INDIRECT FIRE"] = new("24.19", _ => T("It can shoot at units you do not see, with its own rules for that.", "Puede disparar a unidades que no ves, con reglas propias para eso.")),
        ["LANCE"] = new("24.21", _ => T("Best on the charge: 1 better to wound in the turn its unit charged.", "Mejor al cargar: hiere con 1 menos en el turno en que su unidad cargó.")),
        ["LETHAL HITS"] = new("24.23", _ => T("A critical hit, normally a 6, may wound by itself, without a wound roll. Good against tough targets.", "Un impacto crítico, normalmente un 6, puede herir solo, sin tirada para herir. Buena contra blancos resistentes.")),
        ["MELTA"] = new("24.25", x => T($"Get close: {x} more damage within half range.", $"Acércate: {x} más de daño a la mitad del alcance o menos.")),
        ["ONE SHOT"] = new("24.26", _ => T("You may shoot it once in the whole battle. Save it for a target that matters.", "Puedes dispararla una vez en toda la batalla. Guárdala para un blanco que importe.")),
        ["PRECISION"] = new("24.28", _ => T("You may aim at a character you can see inside a squad, instead of the squad.", "Puedes apuntar a un personaje que ves dentro de una escuadra, en lugar de a la escuadra.")),
        ["PSYCHIC"] = new("24.29", _ => T("A psychic attack. You may ignore anything that makes its hit roll better or worse. Some units have a defense against it.", "Un ataque psíquico. Puedes ignorar todo lo que mejore o empeore su tirada para impactar. Algunas unidades tienen una defensa contra él.")),
        ["RAPID FIRE"] = new("24.30", x => T($"Get close: {Dice(x)} per weapon within half range.", $"Acércate: {Dice(x)} por arma a la mitad del alcance o menos.")),
        ["SUSTAINED HITS"] = new("24.36", x => T($"A critical hit, normally a 6, counts as {x} more on top.", $"Un impacto crítico, normalmente un 6, suma {x} más.")),
        ["TORRENT"] = new("24.37", _ => T("It fills the area, so every attack hits. Skip the hit roll.", "Llena toda la zona, así que cada ataque impacta. Sáltate la tirada para impactar.")),
        ["TWIN-LINKED"] = new("24.38", _ => T("You may roll a failed wound roll again.", "Puedes volver a tirar una tirada para herir fallada.")),

        ["DAMAGED"] = new("", x => T($"With {x} wounds left or fewer it gets weaker. Its datasheet says how.", $"Con {x} heridas o menos se debilita. Su hoja de datos dice cómo.")),
        ["DEADLY DEMISE"] = new("24.08", x => T($"When it is destroyed, roll one die. On a 6 it explodes, and every unit within 6\" suffers {x} mortal wounds, yours too.", $"Cuando la destruyen, tira un dado. Con un 6 explota, y cada unidad a 6\" o menos sufre {x} heridas mortales, también las tuyas.")),
        ["DEEP STRIKE"] = new("24.09", _ => T("It may wait in reserve and then land almost anywhere, more than 8\" from every enemy unit.", "Puede esperar en la reserva y luego llegar casi a cualquier lugar, a más de 8\" de cada unidad enemiga.")),
        ["FEEL NO PAIN"] = new("24.12", x => T($"Each time it would lose a wound, roll one die. On {x} the wound is not lost.", $"Cada vez que perdería una herida, tira un dado. Con {x} no la pierde.")),
        ["FIGHTS FIRST"] = new("24.13", _ => T("In the Fight phase it fights before the units without this ability.", "En la fase de Combate pelea antes que las unidades sin esta habilidad.")),
        ["FIRING DECK"] = new("24.14", x => T($"Up to {x} models inside may shoot out of it. Their units then do not shoot again this turn.", $"Hasta {x} miniaturas pueden disparar desde adentro. Sus unidades ya no disparan este turno.")),
        ["INFILTRATORS"] = new("24.20", _ => T("Before the battle it may start almost anywhere, more than 8\" from the enemy's deployment zone and units.", "Antes de la batalla puede empezar casi en cualquier lugar, a más de 8\" de la zona de despliegue y de las unidades del rival.")),
        ["LEADER"] = new("24.22", _ => T("A character who may join a squad before the battle and fight as part of it.", "Un personaje que puede unirse a una escuadra antes de la batalla y combatir como parte de ella.")),
        ["LONE OPERATIVE"] = new("24.24", _ => T("Enemies only see it from 12\" or closer, unless it has joined a squad.", "Los enemigos solo la ven a 12\" o menos, salvo que se haya unido a una escuadra.")),
        ["SCOUTS"] = new("24.31", x => T($"It moves up to {x} before the first turn.", $"Se mueve hasta {x} antes del primer turno.")),
        ["STEALTH"] = new("24.33", _ => T("It always counts as in cover when somebody shoots at it.", "Siempre cuenta como si tuviera cobertura cuando le disparan.")),
        ["SUPPORT"] = new("24.34", _ => T("A character who may join a squad before the battle to help it.", "Un personaje que puede unirse a una escuadra antes de la batalla para ayudarla.")),
    });

    /// <summary>
    /// "RAPID FIRE 2", "Deadly Demise D3" or "DEVASTATING WOUNDS: INFANTRY". The name is returned as it was printed.
    /// An ability we do not know says so: no guessing.
    /// </summary>
    public static GetUnit.Keyword Explain(string printed)
    {
        var parts = printed.Split(':', 2, StringSplitOptions.TrimEntries);
        var ability = parts[0].Replace('‑', '-').ToUpperInvariant();
        var name = Entries.Value.Keys.Where(k => ability == k || ability.StartsWith(k + " ", StringComparison.Ordinal) || (k == "ANTI" && ability.StartsWith("ANTI-", StringComparison.Ordinal)))
            .MaxBy(k => k.Length);
        if (name is null) return new(printed, T("We have no explanation yet. Look it up on the datasheet.", "Todavía no tenemos una explicación. Búscala en la hoja de datos."), null);

        var (rule, means) = Entries.Value[name];
        var number = ability[name.Length..].Trim();
        var only = parts.Length == 1 ? ""
            : parts[1].StartsWith("NON-", StringComparison.OrdinalIgnoreCase) ? T($" Not against: {parts[1][4..]}.", $" No contra: {parts[1][4..]}.")
            : T($" Only against: {parts[1]}.", $" Solo contra: {parts[1]}.");
        return new(printed, means(number.Length > 0 ? number : "1") + only, rule.Length > 0 ? rule : null);
    }
}
