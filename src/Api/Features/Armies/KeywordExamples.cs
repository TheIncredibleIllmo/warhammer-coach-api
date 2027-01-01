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
            ? T($" (except against {target[4..]})", $" (salvo contra {target[4..]})")
            : T($" (only against {target})", $" (solo contra {target})");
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
        var rapid = name == "RAPID FIRE";
        var count = rapid ? Math.Max(1, weapon.Count) : 1;
        var printed = rapid ? weapon.RolledAttacks : weapon.RolledDamage;
        var fixedValue = rapid ? weapon.Attacks : weapon.Damage;
        var rolled = RolledNumber.Parse(printed);
        if (printed is not null && rolled is null) return null;

        string Label(int extra)
        {
            var amount = rolled is null ? (((long)fixedValue + extra) * count).ToString(CultureInfo.InvariantCulture)
                : extra == 0 ? printed! : $"{printed!.Split('+', 2)[0]}+{(long)rolled.Plus + extra}";
            if (rolled is not null && count > 1) amount = $"{count} × {amount}";
            return rapid ? DieCount(amount) : T($"{amount} damage", $"{amount} de daño");
        }

        var half = weapon.Range / 2.0;
        return new(rapid
            ? T($"Check the distance to the target before rolling for {weapon.Name}. If the target is at {half}\" or closer, use the larger number of dice shown.",
                $"Mide la distancia al blanco antes de tirar con {weapon.Name}. Si está a {half}\" o menos, usa la cantidad mayor de dados que muestra la imagen.")
            : T($"Check the distance to the target when using {weapon.Name}. If the target is at {half}\" or closer, use the higher damage shown for each attack.",
                $"Mide la distancia al blanco cuando uses {weapon.Name}. Si está a {half}\" o menos, usa el daño mayor que muestra la imagen para cada ataque."))
        {
            Distance = new(half, weapon.Range, Label(bonus), Label(0)),
        };
    }

    private static Example? TargetSize(string name, int bonus, Weapon weapon)
    {
        if (AverageAttacks(weapon) is not { } attacks) return null;
        var count = Math.Max(1, weapon.Count);
        var description = weapon.RolledAttacks is null
            ? T($"The bars show the attacks for {weapon.Name}.", $"Las barras muestran los ataques de {weapon.Name}.")
            : T($"The bars show the average attacks for {weapon.Name}.", $"Las barras muestran el promedio de ataques de {weapon.Name}.");
        var instruction = name == "CLEAVE"
            ? T("Aim all this weapon's attacks at the same unit. You get extra dice for each group of 5 models in that unit.", "Dirige todos los ataques de esta arma a la misma unidad. Ganas dados extra por cada grupo de 5 miniaturas de esa unidad.")
            : T("Count every 5 models in the target to see how many extra dice to roll.", "Cuenta cada grupo de 5 miniaturas en el blanco para saber cuántos dados extra tirar.");
        return new($"{description} {instruction}")
        {
            Bars = [new(T("4 models", "4 miniaturas"), attacks, false),
                    new(T("5 models", "5 miniaturas"), attacks + (double)count * bonus, false),
                    new(T("10 models", "10 miniaturas"), attacks + 2.0 * count * bonus, true)],
        };
    }

    private static Example? Torrent(Weapon weapon)
    {
        if (AverageAttacks(weapon) is not { } attacks) return null;
        return new(T($"With {weapon.Name}, every attack hits. The bars compare it with a weapon that needs a 3 or more to hit, so it misses sometimes.",
                     $"Con {weapon.Name}, todos los ataques impactan. Las barras la comparan con un arma que necesita 3 o más para impactar, así que a veces falla."))
        {
            Bars = [new(T("Hits on 3+", "Impacta con 3+"), attacks * 4 / 6, false), new("Torrent", attacks, true)],
        };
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
        var target = $"T{weapon.Strength}";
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
                Dice = [miss, new(3, true, T("Wounds after charging", "Hiere tras cargar"))],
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
                Dice = skill == 2 ? null : [new(skill - 1, false, T("Miss without bonus", "Falla sin bonificación")),
                                            new(skill - 1, true, T("Hit with bonus", "Impacta con bonificación"))],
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
        "LEADER" when value.Length == 0 => new(T("Before the battle, you can have this character join a squad. The character and the squad then fight as one unit.",
                                                  "Antes de la partida, puedes unir este personaje a una escuadra. El personaje y la escuadra pelean como una sola unidad.")),
        "FIGHTS FIRST" when value.Length == 0 => new(T("In the Fight phase, fight with this unit before units without Fights First.",
                                                        "En la fase de Combate, pelea con esta unidad antes que las unidades sin Fights First.")),
        _ => null,
    };

    private static Example SetupDistance(string name) => new(name == "DEEP STRIKE"
        ? T("When this unit arrives from reserve, place it more than 8\" from every enemy unit.",
            "Cuando esta unidad llegue de la reserva, colócala a más de 8\" de cada unidad enemiga.")
        : T("Place this unit before the battle. Stay more than 8\" from enemy units and the enemy deployment zone.",
            "Coloca esta unidad antes de la partida. Déjala a más de 8\" de las unidades enemigas y de la zona de despliegue rival."))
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

    private static double? AverageAttacks(Weapon weapon)
    {
        var attacks = weapon.RolledAttacks is null ? weapon.Attacks : RolledNumber.Parse(weapon.RolledAttacks)?.Average;
        return attacks * Math.Max(1, weapon.Count);
    }

    private static string DieCount(string amount) => amount == "1" ? T("1 dice", "1 dado") : T($"{amount} dice", $"{amount} dados");

    private static string MortalWounds(string amount) => amount == "1" ? T("1 mortal wound", "1 herida mortal")
        : T($"{amount} mortal wounds", $"{amount} heridas mortales");
}
