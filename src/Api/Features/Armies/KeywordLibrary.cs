using Api.Common;

namespace Api.Features.Armies;

/// <summary>Weapon abilities and core abilities in our own words, each checked against section 24 of the core rules.</summary>
public static class KeywordLibrary
{
    private static string Dice(string count) => count == "1" ? T("1 more dice", "1 dado más") : T($"{count} more dice", $"{count} dados más");

    /// <param name="Means">Gets the number of the ability, such as "2" or "D3", and returns the explanation.</param>
    private sealed record Entry(string Rule, Func<string, string> Means);

    private static readonly PerLanguage<Dictionary<string, Entry>> Entries = new(() => new()
    {
        ["ANTI"] = new("24.03", _ => T("This weapon is very good against the kind of unit in its name. Against that kind, a wound roll of the number shown or more is a critical wound. It does not matter how tough the target is.", "Esta arma es muy buena contra el tipo de unidad que dice su nombre. Contra ese tipo, una tirada para herir con el número indicado o más es una herida crítica. No importa qué tan resistente sea el blanco.")),
        ["ASSAULT"] = new("24.04", _ => T("You may still shoot this weapon after the unit advanced.", "Puedes disparar esta arma aunque la unidad haya avanzado.")),
        ["BLAST"] = new("24.05", x => T($"This weapon is good against big squads. For each group of 5 models in the target unit, roll {Dice(x)} per weapon.", $"Esta arma es buena contra escuadras grandes. Por cada grupo de 5 miniaturas de la unidad enemiga, tira {Dice(x)} por arma.")),
        ["CLEAVE"] = new("24.06", x => T($"This weapon is good against big squads in combat. Aim all its attacks at a single unit to get extra dice. For each group of 5 models in that unit, roll {Dice(x)} per weapon.", $"Esta arma es buena contra escuadras grandes en combate. Dirige todos sus ataques a una sola unidad para ganar dados. Por cada grupo de 5 miniaturas de esa unidad, tira {Dice(x)} por arma.")),
        ["CLOSE-QUARTERS"] = new("24.07", _ => T("You may shoot this weapon while your unit is in combat. Outside combat, choose between these weapons and its other guns for each model on foot.", "Puedes disparar esta arma mientras tu unidad está trabada en combate. Fuera del combate, elige para cada miniatura a pie entre estas armas y sus otras armas de disparo.")),
        ["PISTOL"] = new("24.27", _ => T("You may shoot this weapon while your unit is in combat. Pistol is the older name for Close-quarters.", "Puedes disparar esta arma mientras tu unidad está trabada en combate. Pistol es el nombre anterior de Close-quarters.")),
        ["DEVASTATING WOUNDS"] = new("24.10", _ => T("This weapon can get past any armor. On a critical wound, normally a 6 on the wound roll, the target cannot save. The damage counts as mortal wounds, and one attack removes one model at most.", "Esta arma puede pasar cualquier armadura. Con una herida crítica, normalmente un 6 al tirar para herir, el blanco no puede salvarse. El daño cuenta como heridas mortales, y un ataque retira como máximo una miniatura.")),
        ["EXTRA ATTACKS"] = new("24.11", _ => T("The model fights with this weapon and with one of its other melee weapons too.", "La miniatura combate con esta arma y además con otra de sus armas de combate.")),
        ["HAZARDOUS"] = new("24.15", _ => T("This weapon is powerful, but it can hurt your unit. After your unit attacks, make a hazard roll for each of these weapons you used.", "Esta arma es potente, pero puede lastimar a tu unidad. Cuando tu unidad termine de atacar, haz una tirada de riesgo por cada arma de este tipo que usaste.")),
        ["HEAVY"] = new("24.16", _ => T("This weapon is easier to aim when your unit stands still. Add 1 to the hit roll if no model in the unit moved more than 3\". The unit must also be out of combat, and it cannot have arrived this turn.", "Es más fácil apuntar con esta arma si tu unidad se queda quieta. Suma 1 a la tirada para impactar si ninguna miniatura de la unidad se movió más de 3\". Además, la unidad debe estar fuera de combate y no haber llegado en este turno.")),
        ["HUNTER"] = new("", _ => T("Use this weapon profile only against the targets named here.", "Usa este perfil del arma solo contra los blancos que se indican aquí.")),
        ["IGNORES COVER"] = new("24.18", _ => T("This weapon can hit targets in cover just as easily. When you shoot, the target gets no benefit from cover.", "Con esta arma es igual de fácil impactar a un blanco en cobertura. Al disparar, el blanco no recibe el beneficio de la cobertura.")),
        ["INDIRECT FIRE"] = new("24.19", _ => T("You can shoot at units you can't see. Follow the special rules for Indirect Fire when you do.", "Puedes disparar a unidades que no ves. Cuando lo hagas, sigue las reglas de Indirect Fire.")),
        ["LANCE"] = new("24.21", _ => T("This weapon is best when you charge. In the turn its unit charged, add 1 to its wound rolls.", "Esta arma es mejor cuando cargas. En el turno en que cargó su unidad, suma 1 a las tiradas para herir con esta arma.")),
        ["LETHAL HITS"] = new("24.23", _ => T("This weapon helps against tough targets. A critical hit, normally a 6 on the hit roll, may wound without a wound roll.", "Esta arma te ayuda contra blancos resistentes. Un impacto crítico, normalmente un 6 al tirar para impactar, puede herir sin que tires para herir.")),
        ["MELTA"] = new("24.25", x => T($"This weapon does more damage up close. If the target is at half range or closer, add {x} to the damage.", $"Esta arma hace más daño de cerca. Si el blanco está a la mitad del alcance o menos, suma {x} al daño.")),
        ["ONE SHOT"] = new("24.26", _ => T("Save this weapon for a target that matters. You may shoot it once in the whole battle.", "Guarda esta arma para un blanco que importe. Puedes dispararla una vez en toda la partida.")),
        ["PRECISION"] = new("24.28", _ => T("This weapon helps you single out a character in a squad. If you can see the character, you may aim at that character instead of the squad.", "Esta arma te sirve para atacar a un personaje dentro de una escuadra. Si ves al personaje, puedes apuntarle en vez de apuntar a la escuadra.")),
        ["PSYCHIC"] = new("24.29", _ => T("This is a psychic attack. You may ignore anything that makes its hit roll better or worse. But watch out: some units have a special defense against psychic attacks.", "Este es un ataque psíquico. Puedes ignorar todo lo que mejore o empeore su tirada para impactar. Pero ojo: algunas unidades tienen una defensa especial contra los ataques psíquicos.")),
        ["RAPID FIRE"] = new("24.30", x => T($"This weapon gets more shots up close. If the target is at half range or closer, roll {Dice(x)} per weapon.", $"Con esta arma haces más disparos de cerca. Si el blanco está a la mitad del alcance o menos, tira {Dice(x)} por arma.")),
        ["SUSTAINED HITS"] = new("24.36", x => T($"Your best rolls hit more than once. For each critical hit, normally a 6 on the hit roll, add {x} to your total hits.", $"Tus mejores tiradas dan más de un impacto. Por cada impacto crítico, normalmente un 6 al tirar para impactar, suma {x} al total de impactos.")),
        ["TORRENT"] = new("24.37", _ => T("This weapon fills the whole area, so every attack hits. Skip the hit roll.", "Esta arma llena toda la zona, así que cada ataque impacta. Sáltate la tirada para impactar.")),
        ["TWIN-LINKED"] = new("24.38", _ => T("You may roll a failed wound roll again.", "Puedes volver a tirar una tirada para herir fallada.")),

        ["DAMAGED"] = new("", x => T($"This unit gets weaker when it has {x} wounds left or fewer. Check its datasheet to see what changes.", $"Esta unidad se debilita cuando le quedan {x} heridas o menos. Revisa su hoja de datos para ver qué cambia.")),
        ["DEADLY DEMISE"] = new("24.08", x => T($"This unit can explode. When it is destroyed, roll 1 dice. On a 6 it explodes, and every unit within 6\" suffers {x} mortal wounds, yours too.", $"Esta unidad puede explotar. Cuando la destruyan, tira 1 dado. Con un 6 explota, y cada unidad a 6\" o menos sufre {x} heridas mortales, también las tuyas.")),
        ["DEEP STRIKE"] = new("24.09", _ => T("This unit can land almost anywhere. You may keep it off the battlefield in reserve. When it arrives, place it more than 8\" from every enemy unit.", "Esta unidad puede llegar a casi cualquier parte de la mesa. Puedes dejarla fuera de la mesa en reserva. Cuando llegue, colócala a más de 8\" de cada unidad enemiga.")),
        ["FEEL NO PAIN"] = new("24.12", x => T($"This unit can shrug off damage. Roll 1 dice for each wound it is about to lose. On {x}, it keeps that wound.", $"Esta unidad puede aguantar el daño. Tira 1 dado por cada herida que está por perder. Con {x}, no pierde esa herida.")),
        ["FIGHTS FIRST"] = new("24.13", _ => T("This unit gets an early chance to fight. In the Fight phase, it fights before units without Fights First.", "Esta unidad puede pelear antes que otras. En la fase de Combate, pelea antes que las unidades sin Fights First.")),
        ["FIRING DECK"] = new("24.14", x => T($"Your models can shoot from inside this transport. You may choose who shoots from inside, up to {x} in all. Their units can't shoot again this turn.", $"Tus miniaturas pueden disparar desde el transporte. Puedes elegir quién dispara desde adentro, hasta {x} en total. Sus unidades ya no pueden disparar este turno.")),
        ["INFILTRATORS"] = new("24.20", _ => T("This unit can start almost anywhere. You may place it before the battle. Stay more than 8\" from the enemy's deployment zone and every enemy unit.", "Esta unidad puede empezar casi en cualquier parte de la mesa. Puedes colocarla antes de la partida. Déjala a más de 8\" de la zona de despliegue rival y de cada unidad enemiga.")),
        ["LEADER"] = new("24.22", _ => T("This character can fight as part of a squad. Before the battle, you may have the character join a squad.", "Este personaje puede pelear como parte de una escuadra. Antes de la partida, puedes unirlo a una escuadra.")),
        ["LONE OPERATIVE"] = new("24.24", _ => T("Enemies only see it from 12\" or closer, unless it has joined a squad.", "Los enemigos solo la ven a 12\" o menos, salvo que se haya unido a una escuadra.")),
        ["SCOUTS"] = new("24.31", x => T($"This unit gets a head start. Before the first turn, move this unit up to {x}.", $"Esta unidad se adelanta. Antes del primer turno, mueve esta unidad hasta {x}.")),
        ["STEALTH"] = new("24.33", _ => T("This unit is hard to shoot. It always counts as in cover when an enemy shoots at it.", "Es difícil dispararle a esta unidad. Siempre cuenta como si tuviera cobertura cuando un enemigo le dispara.")),
        ["SUPPORT"] = new("24.34", _ => T("This character can help a squad. Before the battle, you may have the character join that squad.", "Este personaje puede ayudar a una escuadra. Antes de la partida, puedes unirlo a esa escuadra.")),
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
            : parts[1].StartsWith("NON-", StringComparison.OrdinalIgnoreCase) ? T($" This ability doesn't work against {parts[1][4..]}.", $" Esta habilidad no funciona contra {parts[1][4..]}.")
            : T($" This ability only works against {parts[1]}.", $" Esta habilidad solo funciona contra {parts[1]}.");
        return new(printed, means(number.Length > 0 ? number : "1") + only, rule.Length > 0 ? rule : null);
    }
}
