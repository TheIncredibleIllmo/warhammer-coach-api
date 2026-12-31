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
            "HAZARDOUS" => new(T($"After attacking with {gun}, roll once for each one you used. A 1 or 2 costs 1 mortal wound, or 3 if every model in your unit is a monster or vehicle.",
                                  $"Después de atacar con {gun}, tira una vez por cada arma que usaste. Con 1 o 2 sufres 1 herida mortal, o 3 si todas las miniaturas de tu unidad son monstruos o vehículos."))
            {
                Dice = [new(1, false, T("Fails hazard roll", "Falla por riesgo")), new(3, true, T("Passes hazard roll", "Supera el riesgo"))],
            },
            "ASSAULT" => new(T($"If your unit advanced, shoot only with Assault weapons like {gun}.",
                                $"Si tu unidad avanzó, dispara solo con armas Assault como {gun}.")),
            "CLOSE-QUARTERS" or "PISTOL" => new(T($"While your unit is in combat, shoot {gun} only at the unit it is fighting and only if your unit did not advance.",
                                                   $"Si tu unidad está trabada en combate, dispara {gun} solo contra la unidad con la que combate y solo si tu unidad no avanzó.")),
            "ONE SHOT" => new(T($"You can shoot {gun} once in the battle, so save it for a target that matters.",
                                 $"Puedes disparar {gun} una vez en toda la partida, así que guárdala para un blanco que importe.")),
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
            ? T($"The picture shows how many dice to roll for {weapon.Name}. Check whether the target is within {half}\" before you roll.",
                $"La imagen muestra cuántos dados tirar con {weapon.Name}. Antes de tirar, fíjate si el blanco está a {half}\" o menos.")
            : T($"The picture shows damage per attack with {weapon.Name}. Use the higher damage within {half}\".",
                $"La imagen muestra el daño por ataque con {weapon.Name}. Usa el daño mayor a {half}\" o menos."))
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
            ? T("Put all its attacks into one unit to gain dice for every 5 models in it.", "Dirige todos sus ataques a una sola unidad para ganar dados por cada 5 miniaturas que tenga.")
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
        return new(T($"The bars compare average hits for the same attacks at 3+ and with {weapon.Name}. Count every attack with {weapon.Name} as a hit.",
                     $"Las barras comparan el promedio de impactos con la misma cantidad de ataques a 3+ y con {weapon.Name}. Cuenta cada ataque de {weapon.Name} como un impacto."))
        {
            Bars = [new(T("Hit roll of 3+", "Impacta con 3+"), attacks * 4 / 6, false), new("Torrent", attacks, true)],
        };
    }

    private static Example? HitRoll(Weapon weapon, int? bonus)
    {
        if (weapon.Torrent)
            return new(T($"{weapon.Name} hits automatically, so skip the hit roll.", $"{weapon.Name} impacta automáticamente, así que omite la tirada para impactar."));
        if (weapon.Skill is < 2 or > 6) return null;

        var text = bonus is null
            ? T($"A 6 with {weapon.Name} wounds on its own. Skip the wound roll for that hit.",
                $"Un 6 con {weapon.Name} hiere por sí solo. Omite la tirada para herir de ese impacto.")
            : T($"A 6 with {weapon.Name} adds {bonus} to your hits. Count the original hit too.",
                $"Un 6 con {weapon.Name} suma {bonus} a tus impactos. Cuenta también el impacto original.");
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
            return new(T($"Against {target}, a 3 with {weapon.Name} misses the wound roll. Reroll it and a 4 wounds.",
                         $"Contra {target}, un 3 con {weapon.Name} falla al herir. Vuelve a tirar y con un 4 hieres."))
            { Dice = [miss, wound] };
        if (name == "LANCE")
            return new(T($"Against {target}, a 3 with {weapon.Name} wounds only if your unit charged this turn. Add 1 to the wound roll when it charged.",
                         $"Contra {target}, un 3 con {weapon.Name} hiere solo si tu unidad cargó este turno. Si cargó, suma 1 a la tirada para herir."))
            {
                Dice = [miss, new(3, true, T("Wounds after charging", "Hiere tras cargar"))],
            };

        if (weapon.RolledDamage is { } rolled && RolledNumber.Parse(rolled) is null) return null;
        var damage = weapon.RolledDamage ?? weapon.Damage.ToString(CultureInfo.InvariantCulture);
        return new(T($"Against {target}, {weapon.Name} wounds on a 4 or better. On a 6, skip the save and deal its damage as mortal wounds.",
                     $"Contra {target}, {weapon.Name} hiere con 4 o más. Con un 6, omite la salvación y aplica su daño como heridas mortales."))
        {
            Dice = [new(6, true, MortalWounds(damage)), wound, miss],
        };
    }

    private static Example Anti(Weapon weapon, string target, int threshold) => new(T(
        $"Against {target}, count a wound roll of {threshold} or more with {weapon.Name} as a critical wound, whatever the target's Toughness.",
        $"Contra {target}, cuenta una tirada para herir de {threshold} o más con {weapon.Name} como herida crítica, sea cual sea la Resistencia del blanco."))
    {
        Dice = [new(threshold - 1, false, T("No critical wound", "Sin herida crítica")), new(threshold, true, T("Critical wound", "Herida crítica"))],
    };

    private static Example? HitModifier(string name, Weapon weapon)
    {
        if (weapon.Torrent || weapon.Skill is < 2 or > 6) return null;
        var skill = weapon.Skill;
        if (name == "HEAVY")
            return new(T($"Add 1 to hit with {weapon.Name} if your unit is out of combat, wasn't set up this turn, and no model moved more than 3\". A 1 still misses.",
                         $"Suma 1 para impactar con {weapon.Name} si tu unidad está fuera de combate, no se colocó este turno y ninguna miniatura se movió más de 3\". Un 1 siempre falla."))
            {
                Dice = skill == 2 ? null : [new(skill - 1, false, T("Miss without bonus", "Falla sin bonificación")),
                                            new(skill - 1, true, T("Hit with bonus", "Impacta con bonificación"))],
            };

        return new(T($"Cover makes the hit harder for other weapons. Use the printed {skill}+ for {weapon.Name} even when the target is in cover.",
                     $"La cobertura dificulta el impacto con otras armas. Usa el {skill}+ impreso de {weapon.Name} aunque el blanco esté en cobertura."))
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
            "When this unit is destroyed, roll one die. On a 6, deal the shown mortal wounds to every unit within 6\", including yours.",
            "Cuando destruyan esta unidad, tira un dado. Con un 6, aplica las heridas mortales indicadas a todas las unidades a 6\" o menos, incluidas las tuyas."))
        {
            Dice = [new(6, true, MortalWounds(value)), new(5, false, T("No explosion", "No explota"))],
        },
        "FEEL NO PAIN" when Threshold(value) is >= 2 and <= 6 => FeelNoPain(Threshold(value)),
        "SCOUTS" when Inches(value) > 0 => new(T($"Before the first turn, you can move this unit up to {Inches(value)}\".",
                                                    $"Antes del primer turno, puedes mover esta unidad hasta {Inches(value)}\".")),
        "FIRING DECK" when Positive(value) > 0 => new(T($"Choose up to {value} models inside to shoot from the transport. Their units can't shoot on their own that turn.",
                                                        $"Elige hasta {value} miniaturas para disparar desde el transporte. Sus unidades no pueden disparar por su cuenta ese turno.")),
        "STEALTH" when value.Length == 0 => new(T("When the enemy shoots at this unit, worsen the enemy's BS by 1.",
                                                  "Cuando el rival dispare contra esta unidad, empeora su BS en 1.")),
        "LEADER" when value.Length == 0 => new(T("Before the battle, you can attach this character to a squad so they fight as one unit.",
                                                  "Antes de la partida, puedes unir este personaje a una escuadra para que combatan como una sola unidad.")),
        "FIGHTS FIRST" when value.Length == 0 => new(T("In the Fight phase, fight with this unit before units without Fights First.",
                                                        "En la fase de Combate, pelea con esta unidad antes que las unidades sin Fights First.")),
        _ => null,
    };

    private static Example SetupDistance(string name) => new(name == "DEEP STRIKE"
        ? T("When this unit arrives from reserve, place it more than 8\" from every enemy unit.",
            "Cuando esta unidad llegue de la reserva, colócala a más de 8\" de cada unidad enemiga.")
        : T("Before the battle, place this unit more than 8\" from enemy units and the enemy deployment zone.",
            "Antes de la partida, coloca esta unidad a más de 8\" de las unidades enemigas y de la zona de despliegue del rival."))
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
        $"When this unit would lose a wound, roll one die. On {threshold}+ it keeps the wound.",
        $"Cuando esta unidad vaya a perder una herida, tira un dado. Con {threshold}+ conserva la herida."))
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

    private static string DieCount(string amount) => amount == "1" ? T("1 die", "1 dado") : T($"{amount} dice", $"{amount} dados");

    private static string MortalWounds(string amount) => amount == "1" ? T("1 mortal wound", "1 herida mortal")
        : T($"{amount} mortal wounds", $"{amount} heridas mortales");
}
