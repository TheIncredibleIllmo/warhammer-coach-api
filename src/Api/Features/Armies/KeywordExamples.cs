using System.Globalization;
using static Api.Features.Armies.GetUnit;

namespace Api.Features.Armies;

/// <summary>One small case for each ability of the core rules, with the numbers of the weapon that has it. Null when we have no case: never a guess.</summary>
public static class KeywordExamples
{
    public static Example? For(string printed, Weapon? weapon)
    {
        var parts = printed.Split(':', 2, StringSplitOptions.TrimEntries);
        var name = parts[0].Replace('‑', '-').ToUpperInvariant();
        var value = "";
        var space = name.LastIndexOf(' ');
        if (space >= 0 && (char.IsAsciiDigit(name[space + 1]) || RolledNumber.Parse(name[(space + 1)..]) is not null))
        {
            value = name[(space + 1)..];
            name = name[..space].TrimEnd();
        }

        var example = Core(name, value) ?? (weapon is null ? null : WithWeapon(name, value, weapon));
        if (example is null || parts.Length == 1 || parts[1].Length == 0) return example;

        var target = parts[1];
        var only = target.StartsWith("NON-", StringComparison.OrdinalIgnoreCase)
            ? T($" (except against {KeywordLibrary.Kinds(target[4..])})", $" (salvo contra {KeywordLibrary.Kinds(target[4..])})")
            : T($" (only against {KeywordLibrary.Kinds(target)})", $" (solo contra {KeywordLibrary.Kinds(target)})");
        return example with { Text = example.Text.TrimEnd('.') + only + "." };
    }

    private static Example? WithWeapon(string name, string value, Weapon weapon)
    {
        var number = value.Length == 0 ? 1 : Positive(value);
        var gun = weapon.Name;
        return name switch
        {
            "RAPID FIRE" or "MELTA" when number > 0 && weapon.Range > 0 => HalfRange(name, number, weapon),
            "BLAST" or "CLEAVE" when number > 0 => TargetSize(name, number, weapon),
            "SUSTAINED HITS" when number > 0 => HitRoll(weapon, number),
            _ when name.StartsWith("ANTI-", StringComparison.Ordinal) && name.Length > 5
                && Threshold(value) is >= 2 and <= 6 => Anti(weapon, name[5..], Threshold(value)),
            _ when value.Length > 0 => null,
            "LETHAL HITS" => HitRoll(weapon, null),
            "DEVASTATING WOUNDS" or "TWIN-LINKED" or "LANCE" when weapon.Strength > 0 => WoundRoll(name, weapon),
            "HEAVY" or "IGNORES COVER" => HitModifier(name, weapon),
            "TORRENT" => Torrent(weapon),
            "HAZARDOUS" => new(T($"After attacking with {gun}, roll 1 dice per weapon of this type you used. A 1 or 2 costs your unit 1 mortal wound. Your unit takes 3 instead if every model in it is a monster or vehicle.",
                                  $"Después de atacar con {gun}, tira 1 dado por cada arma de ese tipo que usaste. Si sacas un 1 o un 2, tu unidad sufre 1 herida mortal. Sufre 3 en su lugar si todas sus miniaturas son monstruos o vehículos."))
            {
                Dice = [new(1, false, T("Takes mortal wounds", "Sufre heridas mortales")), new(3, true, T("No mortal wounds", "Sin heridas mortales"))],
            },
            "ASSAULT" => new(T($"If your unit advanced, shoot only with Assault weapons like {gun}.",
                                $"Si tu unidad avanzó, dispara solo con armas Assault como {gun}.")),
            "CLOSE-QUARTERS" or "PISTOL" => new(T($"You can shoot {gun} in combat only if your unit didn't advance. Shoot only at the unit it is fighting.",
                                                   $"Solo puedes disparar {gun} en combate si tu unidad no avanzó. Dispara solo contra la unidad con la que está trabada.")),
            "ONE SHOT" => new(T($"Save {gun} for a target that matters. You can fire this weapon once in the whole battle.",
                                 $"Guarda {gun} para un blanco que importe. Puedes disparar esta arma una sola vez en toda la partida.")),
            "PRECISION" => new(T($"When you attack with {gun}, you can pick a character you can see in the target unit.",
                                  $"Cuando ataques con {gun}, puedes elegir a un personaje visible en la unidad enemiga.")),
            "PSYCHIC" => new(T($"When you attack with {gun}, you can ignore anything that changes its hit roll.",
                                $"Cuando ataques con {gun}, puedes ignorar lo que cambie su tirada para impactar.")),
            "EXTRA ATTACKS" => new(T($"Fight with {gun} and one other melee weapon that the same model carries.",
                                      $"Combate con {gun} y otra arma de combate que lleve la misma miniatura.")),
            _ => null,
        };
    }

    private static Example? HalfRange(string name, int bonus, Weapon weapon)
    {
        var half = weapon.Range / 2.0;
        var near = WorkedSum(T($"The target is at {half}\" or closer", $"El blanco está a {half}\" o menos"), (name, bonus), weapon);
        var far = WorkedSum(T("The target is farther away", "El blanco está más lejos"), (name, 0), weapon);
        if (near is null || far is null) return null;

        var distance = new ExampleDistance(half, weapon.Range, near.Result, far.Result);
        if (name == "MELTA")
        {
            var perAttack = T(" for each attack", " por ataque");
            near = near with { Result = near.Result + perAttack };
            far = far with { Result = far.Result + perAttack };
        }

        return new(T("Measure the distance to the target before you roll.", "Mide la distancia al blanco antes de tirar."))
        {
            Distance = distance,
            Sums = [near, far],
        };
    }

    private static ExampleSum? WorkedSum(string when, (string Name, long Extra) bonus, Weapon weapon)
    {
        var melta = bonus.Name == "MELTA";
        var count = melta ? 1 : Math.Max(1, weapon.Count);
        var printed = melta ? weapon.RolledDamage : weapon.RolledAttacks;
        var fixedValue = melta ? weapon.Damage : weapon.Attacks;
        var rolled = RolledNumber.Parse(printed);
        if (printed is not null && rolled is null) return null;

        var baseAmount = printed ?? fixedValue.ToString(CultureInfo.InvariantCulture);
        var parts = melta ? T($"{baseAmount} damage", $"{baseAmount} de daño")
            : baseAmount == "1" ? T("1 attack", "1 ataque") : T($"{baseAmount} attacks", $"{baseAmount} ataques");
        if (bonus.Extra > 0)
            parts += T($" + {bonus.Extra} from {bonus.Name}", $" + {bonus.Extra} por {bonus.Name}");
        if (count > 1)
        {
            if (bonus.Extra > 0) parts = $"({parts})";
            parts += T($" × {count} weapons", $" × {count} armas");
        }

        var total = rolled is null ? (((decimal)fixedValue + bonus.Extra) * count).ToString(CultureInfo.InvariantCulture)
            : bonus.Extra == 0 ? baseAmount : $"{baseAmount.Split('+', 2)[0]}+{rolled.Plus + bonus.Extra}";
        if (rolled is not null && count > 1) total = total.Contains('+') ? $"{count} × ({total})" : $"{count} × {total}";

        var result = bonus.Name switch
        {
            "MELTA" => T($"{total} damage", $"{total} de daño"),
            "TORRENT" when total == "1" => T("1 hit", "1 impacto"),
            "TORRENT" => T($"{total} hits", $"{total} impactos"),
            _ => DieCount(total),
        };
        return new(when, parts, result);
    }

    private static Example? TargetSize(string name, int bonus, Weapon weapon)
    {
        var text = T("Count the models in the enemy unit before you roll.", "Cuenta las miniaturas de la unidad enemiga antes de tirar.");
        if (name == "CLEAVE")
            text += T(" Aim all attacks at that one unit.", " Dirige todos los ataques a esa unidad.");

        var sums = new List<ExampleSum>();
        foreach (var models in new[] { 4, 5, 10 })
        {
            var when = name == "CLEAVE"
                ? T($"You attack {models} enemy models", $"Atacas a {models} miniaturas enemigas")
                : T($"You shoot at {models} enemy models", $"Le disparas a {models} miniaturas enemigas");
            var sum = WorkedSum(when, (name, models / 5 * (long)bonus), weapon);
            if (sum is null) return null;
            sums.Add(sum);
        }
        return new(text) { Sums = sums };
    }

    private static Example? Torrent(Weapon weapon)
    {
        var when = weapon.Count <= 1 ? T("You shoot with one", "Disparas con una")
            : T($"You shoot with all {weapon.Count}", $"Disparas con las {weapon.Count}");
        if (weapon.Blast > 0) when += T(" at 4 enemy models", " a 4 miniaturas enemigas");
        var sum = WorkedSum(when, ("TORRENT", 0), weapon);
        if (sum is null) return null;

        var text = T($"Every attack with {weapon.Name} hits. Roll those hits to wound.",
                     $"Todos los ataques con {weapon.Name} impactan. Tira para herir con esos impactos.");
        if (weapon.Blast > 0)
            text += T(" Against 5 or more models, first add the extra dice from BLAST.",
                      " Contra 5 miniaturas o más, primero suma los dados extra por BLAST.");
        return new(text) { Sums = [sum] };
    }

    private static Example? HitRoll(Weapon weapon, int? bonus)
    {
        if (weapon.Torrent)
            return new(T($"Every attack with {weapon.Name} hits. Skip the hit roll.", $"Todos los ataques con {weapon.Name} impactan. Sáltate la tirada para impactar."));
        if (weapon.Skill is < 2 or > 6) return null;

        var text = bonus is null
            ? T($"Roll a 6 to hit with {weapon.Name} and that hit wounds automatically. Skip the wound roll for that hit.",
                $"Si sacas un 6 al tirar para impactar con {weapon.Name}, ese impacto hiere sin tirar. Sáltate la tirada para herir de ese impacto.")
            : T($"If you roll a 6 to hit with {weapon.Name}, count that hit. Then add {bonus} to your total hits.",
                $"Si sacas un 6 al tirar para impactar con {weapon.Name}, cuenta ese impacto. Luego suma {bonus} al total de impactos.");
        var critical = new ExampleDie(6, true, bonus is null ? T("Wounds without rolling", "Hiere sin tirar")
            : T($"{1L + bonus.Value} total hits", $"{1L + bonus.Value} impactos totales"));
        var miss = new ExampleDie(weapon.Skill - 1, false, T("No hit", "Sin impacto"));
        return new(text)
        {
            Dice = weapon.Skill == 6 ? [critical, miss] : [critical, new(weapon.Skill, true, T("1 hit", "1 impacto")), miss],
        };
    }

    private static Example? WoundRoll(string name, Weapon weapon)
    {
        var target = T($"an enemy with toughness {weapon.Strength} (T{weapon.Strength})", $"un enemigo con resistencia {weapon.Strength} (T{weapon.Strength})");
        var miss = new ExampleDie(3, false, T("No wound", "No hiere"));
        var wound = new ExampleDie(4, true, T("Normal wound", "Herida normal"));
        if (name == "TWIN-LINKED")
            return new(T($"Against {target}, a 3 on the wound roll with {weapon.Name} fails. If you roll again and get a 4, you wound.",
                         $"Contra {target}, un 3 falla al tirar para herir con {weapon.Name}. Si vuelves a tirar y sacas un 4, hieres."))
            { Dice = [miss, wound] };
        if (name == "LANCE")
            return new(T($"If your unit charged this turn, add 1 to the wound roll with {weapon.Name}. Against {target}, a 3 wounds only with that bonus.",
                         $"Si tu unidad cargó este turno, suma 1 a la tirada para herir con {weapon.Name}. Contra {target}, un 3 solo hiere con esa ventaja."))
            {
                Dice = [new(3, false, T("3: no wound", "3: no hiere")), new(3, true, T("3 + 1 = 4: wound", "3 + 1 = 4: hiere"))],
            };

        if (weapon.RolledDamage is { } rolled && RolledNumber.Parse(rolled) is null) return null;
        var damage = weapon.RolledDamage ?? weapon.Damage.ToString(CultureInfo.InvariantCulture);
        return new(T($"Against {target}, {weapon.Name} wounds on a 4 or more. On a 6, the target skips its save. Deal the weapon's damage as mortal wounds for that attack.",
                     $"Contra {target}, {weapon.Name} hiere con un 4 o más. Con un 6, el blanco no tira salvación. Aplica el daño del arma como heridas mortales para ese ataque."))
        {
            Dice = [new(6, true, MortalWounds(damage)), wound, miss],
        };
    }

    private static Example Anti(Weapon weapon, string target, int threshold) => new(T(
        $"Check your wound roll with {weapon.Name} against {target}. On a {threshold} or more, you score a critical wound, whatever the target's Toughness.",
        $"Revisa tu tirada para herir con {weapon.Name} contra {target}. Si sacas {threshold} o más, logras una herida crítica sin importar la Resistencia del blanco."))
    {
        Dice = [new(threshold - 1, false, T("No critical wound", "Sin herida crítica")), new(threshold, true, T("Critical wound", "Herida crítica"))],
    };

    private static Example? HitModifier(string name, Weapon weapon)
    {
        if (weapon.Torrent || weapon.Skill is < 2 or > 6) return null;
        var skill = weapon.Skill;
        if (name == "HEAVY")
            return new(T($"Your unit must be out of combat and must not have been set up this turn. If none of its models moved more than 3\", add 1 to the hit roll with {weapon.Name}. A 1 still misses.",
                         $"Tu unidad debe estar fuera de combate y no debe haberse colocado este turno. Si ninguna miniatura se movió más de 3\", suma 1 a la tirada para impactar con {weapon.Name}. Un 1 siempre falla."))
            {
                Dice = skill == 2 ? null : [new(skill - 1, false, T($"{skill - 1}: miss", $"{skill - 1}: falla")),
                                            new(skill - 1, true, T($"{skill - 1} + 1 = {skill}: hit", $"{skill - 1} + 1 = {skill}: impacta"))],
            };

        return new(T($"Cover makes it harder for other weapons to hit. With {weapon.Name}, you still hit on the listed {skill}+ when the target has cover.",
                     $"Con otras armas cuesta más impactar a un blanco en cobertura. Con {weapon.Name}, impactas con el {skill}+ indicado aunque el blanco tenga cobertura."))
        {
            Dice = skill == 6 ? null : [new(skill, false, T("Miss in cover", "Falla con cobertura")),
                                        new(skill, true, T("Hit ignoring cover", "Impacta sin cobertura"))],
        };
    }

    private static Example? Core(string name, string value) => name switch
    {
        "DEEP STRIKE" or "INFILTRATORS" when value.Length == 0 => SetupDistance(name),
        "LONE OPERATIVE" when value.Length == 0 => LoneOperative(12),
        "LONE OPERATIVE" when Inches(value) > 0 => LoneOperative(Inches(value)),
        "DEADLY DEMISE" when Positive(value) > 0 || RolledNumber.Parse(value) is not null => new(T(
            "When this unit is destroyed, roll 1 dice. On a 6, every unit within 6\", including yours, takes the mortal wounds shown below.",
            "Cuando destruyan esta unidad, tira 1 dado. Si sacas un 6, cada unidad a 6\" o menos sufre las heridas mortales indicadas, incluidas las tuyas."))
        {
            Dice = [new(6, true, MortalWounds(value)), new(5, false, T("No explosion", "No explota"))],
        },
        "FEEL NO PAIN" when Threshold(value) is >= 2 and <= 6 => FeelNoPain(Threshold(value)),
        "SCOUTS" when Inches(value) > 0 => new(T($"Before the first turn, you can move this unit up to {Inches(value)}\".",
                                                    $"Antes del primer turno, puedes mover esta unidad hasta {Inches(value)}\".")),
        "FIRING DECK" when Positive(value) > 0 => new(T($"Pick who shoots from inside the transport, up to {value} in all. Their units can't shoot on their own that turn.",
                                                        $"Elige quién dispara desde adentro del transporte, hasta {value} en total. Sus unidades no pueden disparar por su cuenta ese turno.")),
        "STEALTH" when value.Length == 0 => new(T("When an enemy shoots at this unit, it needs a higher roll to hit. For example, a BS of 3+ becomes 4+.",
                                                  "Cuando un enemigo le dispara a esta unidad, necesita una tirada más alta para impactar. Por ejemplo, un BS de 3+ pasa a 4+.")),
        "FIGHTS FIRST" when value.Length == 0 => new(T("In the Fight phase, fight with this unit before units without Fights First.",
                                                        "En la fase de Combate, pelea con esta unidad antes que las unidades sin Fights First.")),
        _ => null,
    };

    private static Example SetupDistance(string name) => new(name == "INFILTRATORS"
        ? T("Measure to the closest enemy model and to your opponent's deployment zone. The shorter distance counts.",
            "Mide hasta la miniatura enemiga más cercana y hasta la zona de despliegue rival. Cuenta la distancia más corta.")
        : T("Measure to the closest enemy model before you place the unit.",
            "Mide hasta la miniatura enemiga más cercana antes de colocar la unidad."))
    {
        Distance = new(8, 24, T("Too close to place", "Demasiado cerca"), T("Can place here", "Puedes colocarla aquí")),
    };

    private static Example LoneOperative(int inches) => new(T(
        $"If this unit hasn't joined a squad, enemies only see it from {inches}\" or closer. Stay farther away to use Lone Operative.",
        $"Si esta unidad no se unió a una escuadra, el rival solo la ve a {inches}\" o menos. Quédate más lejos para usar Lone Operative."))
    {
        Distance = new(inches, inches * 2, T("Enemy can see it", "El rival puede verla"), T("Enemy can't see it", "El rival no puede verla")),
    };

    private static Example FeelNoPain(int threshold) => new(T(
        $"When this unit is about to lose a wound, roll 1 dice. On a {threshold} or more, the unit keeps that wound.",
        $"Cuando esta unidad esté por perder una herida, tira 1 dado. Si sacas {threshold} o más, la unidad conserva esa herida."))
    {
        Dice = [new(threshold, true, T("Keeps the wound", "Conserva la herida")), new(threshold - 1, false, T("Loses the wound", "Pierde la herida"))],
    };

    private static int Positive(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : 0;

    private static int Threshold(string value) => value.EndsWith('+') ? Positive(value[..^1]) : 0;

    private static int Inches(string value) => Positive(value.TrimEnd('"'));

    private static string DieCount(string amount) => amount == "1" ? T("1 dice", "1 dado") : T($"{amount} dice", $"{amount} dados");

    private static string MortalWounds(string amount) => amount == "1" ? T("1 mortal wound", "1 herida mortal")
        : T($"{amount} mortal wounds", $"{amount} heridas mortales");
}
