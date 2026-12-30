using Api.Features.Armies;
using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons;

/// <summary>Takes the player through one attack, one roll at a time.</summary>
public static class AttackSteps
{
    public static IEnumerable<Step> For(Attack attack, Random random)
    {
        attack = attack.RollAttacks(random);
        var roll = attack.Example(random);

        if (attack.Rolled is not null) yield return RollAttacks(attack);
        yield return CountDice(attack);
        yield return Hit(attack, roll);
        if (roll.Hits == 0)
        {
            yield return Stop(T("No hits, so nobody rolls to wound. That is normal with few dice.", "Ningún impacto, así que nadie tira para herir. Es normal con pocos dados."), "05.01");
            yield break;
        }

        yield return Wound(attack, roll);
        if (roll.Wounds == 0)
        {
            yield return Stop(T($"{Count(roll.Hits, "hit")}, but nothing hurt the target. There is nothing to save, so the attack is over.", $"{Count(roll.Hits, "impacto")}, pero nada hirió al blanco. No hay nada que salvar, así que el ataque terminó."), "05.02");
            yield break;
        }

        yield return Save(attack, roll);
        if (roll.Through == 0)
        {
            yield return Stop(T("Every wound was saved. Good armor does that. A weapon with better AP would help here.", "Todas las heridas se salvaron. Eso hace una buena armadura. Aquí ayudaría un arma con mejor AP."), "05.04");
            yield break;
        }

        if (roll.DamageDice.Count > 0) yield return RollDamage(attack, roll);
        yield return Damage(attack, roll);
        yield return Recap(attack, roll);
    }

    private static string DescribeRoll(RolledNumber number)
    {
        var die = number.Sides == 3
            ? T("A D3 is a six-sided die, halved and rounded up, so it gives 1 to 3.", "Un D3 es un dado de seis caras dividido entre dos y redondeado hacia arriba, así que da de 1 a 3.")
            : T("A D6 is a normal six-sided die.", "Un D6 es un dado normal de seis caras.");
        if (number.Dice > 1) die += T($" {number.Dice}D{number.Sides} means {number.Dice} of them, added up.", $" {number.Dice}D{number.Sides} significa {number.Dice} de ellos, sumados.");
        if (number.Plus > 0) die += T($" Then add {number.Plus}.", $" Luego suma {number.Plus}.");
        return die;
    }

    private static Step RollAttacks(Attack attack)
    {
        var (weapon, dice) = (attack.Weapon, attack.Rolled!);
        var number = RolledNumber.Parse(weapon.RolledAttacks)!;
        var plus = number.Plus > 0 ? $" + {number.Plus}" : "";
        var results = dice.Chunk(number.Dice).Select(own => (Sum: string.Join(" + ", own) + plus, Total: own.Sum() + number.Plus)).ToList();
        var total = results.Sum(r => r.Total);

        var die = DescribeRoll(number);
        if (weapon.Count > 1) die += T(" Each weapon rolls for itself.", " Cada arma tira por su cuenta.");

        var single = number.Dice == 1 && number.Plus == 0;
        var sums = string.Join("; ", results.Select(r => single ? r.Sum : $"{r.Sum} = {r.Total}"));
        var all = T($"{Count(total, "attack")}{(weapon.Count > 1 ? " in all" : "")}{(weapon.Blast > 0 ? ", before Blast" : "")}.", $"{Count(total, "ataque")}{(weapon.Count > 1 ? " en total" : "")}{(weapon.Blast > 0 ? ", antes de Blast" : "")}.");

        return new Step(T("How many attacks?", "¿Cuántos ataques?"),
            T($"This weapon has no fixed number of attacks: you roll for it. {die}", $"Esta arma no tiene un número fijo de ataques: se decide con una tirada. {die}"), "01.05")
        {
            Look =
            [
                new(attack.Attacker.Name, T("Weapons", "Armas"), $"{weapon.Count}", weapon.Name),
                new(weapon.Name, T("Attacks (A)", "Ataques (A)"), weapon.RolledAttacks!, T("roll for each weapon", "tira por cada arma")),
            ],
            Roll = new(true, dice, null, single ? all : $"{sums}. {all}") { Together = true },
        };
    }

    private static Step CountDice(Attack attack)
    {
        var (attacker, weapon, target) = attack;
        var blast = weapon.Blast * (target.Models / 5);
        var number = RolledNumber.Parse(weapon.RolledAttacks);
        var rolled = attack.Rolled;
        List<Look> look =
        [
            new(attacker.Name, T("Weapons", "Armas"), $"{weapon.Count}", T($"{weapon.Name}, in the whole unit", $"{weapon.Name}, en toda la unidad")),
            new(weapon.Name, T("Attacks (A)", "Ataques (A)"), weapon.RolledAttacks ?? $"{weapon.Attacks}", rolled is not null ? T("roll for each weapon", "tira por cada arma") : T("dice for each weapon", "dados por cada arma")),
        ];
        if (rolled is not null && number is not null)
        {
            var results = Enumerable.Range(0, weapon.Count).Select(i => rolled.Skip(i * number.Dice).Take(number.Dice).Sum() + number.Plus);
            look.Add(new(weapon.Name, T("Attacks rolled", "Ataques obtenidos"), string.Join(", ", results), T("attacks for each weapon, before Blast", "ataques por cada arma, antes de Blast")));
        }
        if (weapon.Blast > 0)
        {
            look.Add(new(weapon.Name, "Blast", $"{weapon.Blast}", T("more dice per weapon for every 5 models in the target", "dados más por arma por cada 5 miniaturas del blanco")));
            look.Add(new(target.Name, T("Models", "Miniaturas"), $"{target.Models}", T("models in the target", "miniaturas del blanco")) { Enemy = true });
        }

        var rolledSum = rolled is not null && number is not null
            ? $"{rolled.Sum()}" + (number.Plus > 0 ? $" + {weapon.Count} × {number.Plus}" : "")
            : "";
        var sum = rolled is not null
            ? rolledSum + (blast > 0 ? T($" + {weapon.Count} × {blast} for Blast", $" + {weapon.Count} × {blast} por Blast") : "")
            : blast > 0 ? T($"{weapon.Count} × ({weapon.Attacks} + {blast} for Blast)", $"{weapon.Count} × ({weapon.Attacks} + {blast} por Blast)") : $"{weapon.Count} × {weapon.Attacks}";
        var text = rolled is not null
            ? T($"One die is one attack. Add the attacks rolled for each weapon.{(weapon.Blast > 0 ? " Add extra dice from Blast." : "")}", $"Un dado es un ataque. Suma los ataques obtenidos por cada arma.{(weapon.Blast > 0 ? " Suma los dados extra de Blast." : "")}")
            : T("One die is one attack. Multiply the number of weapons by their Attacks.", "Un dado es un ataque. Multiplica el número de armas por sus Ataques.");
        var help = rolled is not null
            ? T($"Add the attacks obtained for each weapon above.{(weapon.Blast > 0 ? " Add the extra dice from Blast for each weapon." : "")}", $"Suma los ataques obtenidos por cada arma arriba.{(weapon.Blast > 0 ? " Suma los dados extra de Blast por cada arma." : "")}")
            : T($"One {weapon.Name} rolls as many dice as its Attacks (A). Multiply Weapons by A.{(weapon.Blast > 0 ? " Add the extra dice from Blast to A first." : "")}", $"Cada {weapon.Name} tira tantos dados como sus Ataques (A). Multiplica Armas por A.{(weapon.Blast > 0 ? " Suma primero los dados extra de Blast a A." : "")}");
        var options = rolled is not null && number is not null
            ? Near(attack.Dice, weapon.Count * (number.Dice + number.Plus + blast), weapon.Count * (number.Dice * number.Sides + number.Plus + blast))
            : Near(attack.Dice, weapon.Count, weapon.Count + weapon.Attacks, attack.Dice + weapon.Count);

        return new Step(T("Count your dice", "Cuenta tus dados"), text + (weapon.Melee ? T(" Here every model is close enough to fight.", " Aquí todas las miniaturas están lo bastante cerca para combatir.") : ""), "04.03")
        {
            Look = look,
            Ask = new(T("How many dice do you roll?", "¿Cuántos dados tiras?"),
                options, $"{attack.Dice}", T($"{sum} = {(attack.Dice == 1 ? "1 die" : $"{attack.Dice} dice")}.", $"{sum} = {Count(attack.Dice, "dado")}."))
            { Help = help },
            Tip = weapon.RapidFire > 0 ? T($"Rapid Fire gives {weapon.RapidFire} more per weapon within half range. This target is farther away than that.", $"Rapid Fire da {weapon.RapidFire} más por arma a la mitad del alcance o menos. Este blanco está más lejos que eso.") : null,
        };
    }

    private static Step Hit(Attack attack, AttackRoll roll)
    {
        var weapon = attack.Weapon;
        if (attack.HitNeeded is not { } needed)
        {
            return new Step(T("Roll 1 of 3: to hit", "Tirada 1 de 3: impactar"), T($"{weapon.Name} has [TORRENT]. It fills the area, so nobody aims: {(attack.Dice == 1 ? "your attack hits" : $"all {attack.Dice} attacks hit")}. Skip this roll.", $"{weapon.Name} tiene [TORRENT]. Llena toda la zona, así que nadie apunta: {(attack.Dice == 1 ? "tu ataque impacta" : $"los {attack.Dice} ataques impactan")}. Sáltate esta tirada.") + (weapon.Lethal ? T(" Lethal Hits needs a 6 to hit, but Torrent does not roll to hit.", " Lethal Hits necesita un 6 para impactar, pero Torrent no tira para impactar.") : ""), "24.37")
            {
                Look = [new(weapon.Name, T("Skill", "Habilidad"), T("none", "ninguna"), T("no roll to hit", "sin tirada para impactar"))],
            };
        }

        var skill = weapon.Melee ? T("Weapon Skill (WS)", "Habilidad de Armas (WS)") : T("Ballistic Skill (BS)", "Habilidad de Proyectiles (BS)");
        var sixes = roll.Hit.Count(d => d == 6);
        var extra = weapon.SustainedHits > 0 && sixes > 0 ? T($" Each 6 adds {weapon.SustainedHits} more, because of Sustained Hits.", $" Cada 6 suma {weapon.SustainedHits} más, por Sustained Hits.") : "";
        var lethal = roll.Lethal > 0 ? T($" Lethal Hits: {Count(roll.Lethal, "wound")} without a roll.", $" Lethal Hits: {Count(roll.Lethal, "herida")} sin tirar.") : "";
        var explain = weapon.Lethal ? T(" With Lethal Hits, each 6 wounds by itself: no wound roll for it.", " Con Lethal Hits, cada 6 hiere por sí solo: no se tira para herir.") : "";
        if (weapon.Lethal && weapon.SustainedHits > 0) explain += T(" The extra hits still roll.", " Los impactos extra sí tiran.");

        return new Step(T("Roll 1 of 3: to hit", "Tirada 1 de 3: impactar"), T($"Do you hit at all? Look at the {skill} of your weapon. Every die that shows this number or more is a hit.", $"¿Llegas a impactar? Mira la {skill} de tu arma. Cada dado que saque ese número o más es un impacto.") + explain, "05.01")
        {
            Look = [new(weapon.Name, skill, $"{needed}+", T("the lowest die that hits", "el dado más bajo que impacta"))],
            Ask = new(T("Which dice hit?", "¿Qué dados impactan?"), Dice.Targets, $"{needed}+",
                T($"The {skill} is {needed}+, so {needed} or more hits. A 1 always misses and a 6 always hits.", $"La {skill} es {needed}+, así que {needed} o más impacta. Un 1 siempre falla y un 6 siempre impacta."))
            { Help = T($"Read the {skill} line above for {weapon.Name}. The plus sign means that number or higher on the die counts as a hit.", $"Lee la línea de {skill} arriba para {weapon.Name}. El signo más significa que ese número o uno mayor en el dado cuenta como impacto.") },
            Roll = new(true, roll.Hit, needed, T($"{Count(roll.Hits, "hit")}.{extra}{lethal} The dice that missed are out.", $"{Count(roll.Hits, "impacto")}.{extra}{lethal} Los dados que fallaron quedan fuera.")),
        };
    }

    private static Step Wound(Attack attack, AttackRoll roll)
    {
        var (strength, toughness, needed) = (attack.Weapon.Strength, attack.Target.Stats.Toughness, attack.WoundNeeded);
        var remaining = roll.Hits - roll.Lethal;
        if (remaining == 0)
        {
            return new Step(T("Roll 2 of 3: to wound", "Tirada 2 de 3: herir"), T("Lethal Hits did the work: every hit already wounded.", "Lethal Hits hizo el trabajo: todos los impactos ya hirieron."), "05.02")
            {
                Tip = T("So nobody rolls to wound this time.", "Así que esta vez nadie tira para herir."),
            };
        }

        var text = roll.Lethal > 0
            ? T($"{Count(roll.Lethal, "wound")} already, from Lethal Hits. Roll for {(remaining == 1 ? "the other hit" : $"the other {remaining} hits")} and compare Strength with Toughness.", $"Ya hay {Count(roll.Lethal, "herida")} por Lethal Hits. Tira por {(remaining == 1 ? "el otro impacto" : $"los otros {remaining} impactos")} y compara la Fuerza con la Resistencia.")
            : T($"You hit. But does it hurt? Roll your {Count(roll.Hits, "hit")} again and compare Strength with Toughness.", $"Impactaste. ¿Pero duele? Vuelve a tirar por {Count(roll.Hits, "impacto")} y compara la Fuerza con la Resistencia.");
        if (attack.Weapon.Devastating) text += T(" With Devastating Wounds, each 6 skips the save. Its damage comes last, and removes one model at most.", " Con Devastating Wounds, cada 6 se salta la salvación. Su daño va al final y retira una miniatura como máximo.");

        var counted = roll.Lethal > 0 ? T(", counting Lethal Hits", ", contando Lethal Hits") : "";
        var critical = roll.Critical > 0 ? T($" Devastating Wounds: {(roll.Critical == 1 ? "1 skips" : $"{roll.Critical} skip")} the save.", $" Devastating Wounds: {(roll.Critical == 1 ? "1 se salta" : $"{roll.Critical} se saltan")} la salvación.") : "";
        var next = roll.Critical > 0 && roll.Critical == roll.Wounds
            ? T(" None can be saved.", " Ninguna se puede salvar.")
            : T(" Now your opponent gets a chance to stop them.", " Ahora tu rival puede intentar detenerlas.");

        return new Step(T("Roll 2 of 3: to wound", "Tirada 2 de 3: herir"), text, "05.02")
        {
            Look =
            [
                new(attack.Weapon.Name, T("Strength (S)", "Fuerza (S)"), $"{strength}", T("how hard it hits", "qué tan fuerte pega")),
                new(attack.Target.Name, T("Toughness (T)", "Resistencia (T)"), $"{toughness}", T("how hard it is to hurt", "qué tan difícil es herirla")) { Enemy = true },
            ],
            Table =
            [
                new(T("S is double T, or more", "S es el doble de T, o más"), "2+", needed == 2),
                new(T("S is higher than T", "S es mayor que T"), "3+", needed == 3),
                new(T("S and T are equal", "S y T son iguales"), "4+", needed == 4),
                new(T("S is lower than T", "S es menor que T"), "5+", needed == 5),
                new(T("S is half of T, or less", "S es la mitad de T, o menos"), "6+", needed == 6),
            ],
            Ask = new(T($"S {strength} against T {toughness}. What do you need?", $"S {strength} contra T {toughness}. ¿Qué necesitas?"), Dice.Targets, $"{needed}+", Compare(strength, toughness))
            { Help = T($"Compare {strength} (S) with {toughness} (T) from top to bottom in the table above. Stop at the first line that fits.", $"Compara {strength} (S) con {toughness} (T) de arriba abajo en la tabla de arriba. Detente en la primera línea que aplique.") },
            Roll = new(true, roll.Wound, needed, T($"{Count(roll.Wounds, "wound")}{counted}.{(attack.Weapon.TwinLinked ? " Twin-linked let you roll the failed dice again." : "")}{critical}{next}", $"{Count(roll.Wounds, "herida")}{counted}.{(attack.Weapon.TwinLinked ? " Twin-linked te dejó repetir los dados fallados." : "")}{critical}{next}"))
            {
                Again = roll.WoundAgain,
            },
        };
    }

    private static string Compare(int strength, int toughness)
    {
        var needed = WoundDeck.Needed(strength, toughness);
        var words = needed switch
        {
            2 => T($"{strength} is at least double {toughness}", $"{strength} es al menos el doble de {toughness}"),
            3 => T($"{strength} is higher than {toughness}, but not double", $"{strength} es mayor que {toughness}, pero no el doble"),
            4 => T("They are equal", "Son iguales"),
            5 => T($"{strength} is lower than {toughness}, but more than half", $"{strength} es menor que {toughness}, pero más de la mitad"),
            _ => T($"{strength} is half of {toughness}, or less", $"{strength} es la mitad de {toughness}, o menos"),
        };
        return T($"{words}, so you need {needed}+.", $"{words}, así que necesitas {needed}+.");
    }

    private static Step Save(Attack attack, AttackRoll roll)
    {
        var (stats, ap) = (attack.Target.Stats, attack.Weapon.Ap);
        var armour = stats.Save + ap;
        List<Look> look =
        [
            new(attack.Target.Name, T("Save (SV)", "Salvación (SV)"), $"{stats.Save}+", T("their armor", "su armadura")) { Enemy = true },
            new(attack.Weapon.Name, "AP", Ap(ap), ap == 0 ? T("does not weaken armor", "no debilita la armadura") : T("makes the armor that much worse", "empeora la armadura en esa cantidad")),
        ];
        if (stats.Invulnerable is { } ward) look.Add(new(attack.Target.Name, "Invulnerable", $"{ward}+", T("a second save that ignores AP", "una segunda salvación que ignora el AP")) { Enemy = true });

        var worn = armour > 6 ? T($"AP {Ap(ap)} turns the {stats.Save}+ armor into {armour}+, which no die can reach.", $"AP {Ap(ap)} convierte la armadura de {stats.Save}+ en {armour}+, y ningún dado llega a eso.") : T($"Armor {stats.Save}+ with AP {Ap(ap)} needs {armour}+.", $"Armadura {stats.Save}+ con AP {Ap(ap)} necesita {armour}+.");
        var better = stats.Invulnerable is { } other ? T($" The invulnerable save stays {other}+. They use the better one.", $" La salvación invulnerable se queda en {other}+. Usan la mejor.") : "";
        var answer = attack.SaveNeeded is { } needed ? $"{needed}+" : Dice.NoSave;

        var remaining = roll.Wounds - roll.Critical;
        if (remaining == 0)
        {
            return new Step(T("Roll 3 of 3: the save", "Tirada 3 de 3: la salvación"), T("Every wound was a 6, and Devastating Wounds skips the save for those.", "Todas las heridas fueron un 6, y con Devastating Wounds esas se saltan la salvación."), "05.04")
            {
                Tip = T("So nobody rolls to save this time.", "Así que esta vez nadie tira para salvar."),
            };
        }

        var text = T($"The dice change hands. Your opponent rolls one die for each of your {Count(roll.Wounds, "wound")} and tries to stop it.", $"Los dados cambian de manos. Tu rival tira un dado por cada una de tus heridas ({roll.Wounds}) e intenta detenerlas.");
        if (roll.Critical > 0)
        {
            text = T($"{Count(roll.Critical, "wound")} {(roll.Critical == 1 ? "skips" : "skip")} the save because of Devastating Wounds.", $"{Count(roll.Critical, "herida")} {(roll.Critical == 1 ? "se salta" : "se saltan")} la salvación por Devastating Wounds.")
                + (attack.SaveNeeded is null
                    ? T(" The rest have no save either.", " Las demás tampoco tienen salvación.")
                    : T($" Your opponent rolls one die for {(remaining == 1 ? "the other one" : $"each of the other {remaining}")}.", $" Tu rival tira un dado por {(remaining == 1 ? "la otra" : $"cada una de las otras {remaining}")}."));
        }

        var step = new Step(T("Roll 3 of 3: the save", "Tirada 3 de 3: la salvación"), text, "05.04")
        {
            Look = look,
            Ask = new(T("What does your opponent need?", "¿Qué necesita tu rival?"), Dice.SaveTargets, answer, worn + better)
            { Help = T($"Make their Save (SV) of {stats.Save}+ worse by the number in AP ({Ap(ap)}), so the target goes up. Over 6+ means no normal save.{(stats.Invulnerable is not null ? " Compare with Invulnerable, which ignores AP, and keep the lower number." : "")}", $"Empeora su Salvación (SV) de {stats.Save}+ según el número de AP ({Ap(ap)}), subiendo el número que necesitan. Más de 6+ es sin salvación normal.{(stats.Invulnerable is not null ? " Compárala con Invulnerable, que ignora el AP, y elige la menor." : "")}") },
        };

        return attack.SaveNeeded is { } target
            ? step with { Roll = new(false, roll.Save, target, T($"{Count(roll.Wounds - roll.Through, "wound")} stopped, {roll.Through} got through.", $"Heridas detenidas: {roll.Wounds - roll.Through}. Heridas que pasaron: {roll.Through}.")) }
            : step with { Tip = T($"No roll this time: all {roll.Wounds} get through.", $"Esta vez no hay tirada: pasan las {roll.Wounds}.") };
    }

    private static Step RollDamage(Attack attack, AttackRoll roll)
    {
        var weapon = attack.Weapon;
        var number = RolledNumber.Parse(weapon.RolledDamage)!;
        var plus = number.Plus > 0 ? $" + {number.Plus}" : "";
        var single = number.Dice == 1 && number.Plus == 0;
        var sums = string.Join("; ", roll.DamageDice.Chunk(number.Dice).Select(own => single ? $"{own[0]}" : $"{string.Join(" + ", own)}{plus} = {own.Sum() + number.Plus}"));
        var list = string.Join(", ", roll.Damage);
        var result = single ? T($"Damage: {list}.", $"Daño: {list}.") : T($"{sums}. Damage: {list}.", $"{sums}. Daño: {list}.");

        return new Step(T("How much damage?", "¿Cuánto daño?"),
            T($"This weapon has no fixed damage: every attack that got through rolls its own. {DescribeRoll(number)}", $"Esta arma no tiene un daño fijo: cada ataque que pasó tira el suyo. {DescribeRoll(number)}"), "05.04")
        {
            Look =
            [
                new(T("This attack", "Este ataque"), T("Got through", "Pasaron"), $"{roll.Through}", T("wounds that were not saved", "heridas que no se salvaron")),
                new(weapon.Name, T("Damage (D)", "Daño (D)"), weapon.RolledDamage!, T("roll for each one", "tira por cada una")),
            ],
            Roll = new(true, roll.DamageDice, null, result),
            Tip = roll.Through > 1 ? T("At the table, roll for one attack at a time, right when it takes wounds off a model. Here you see them all at once.", "En la mesa, tira por un ataque a la vez, justo cuando le quita heridas a una miniatura. Aquí los ves todos juntos.") : null,
        };
    }

    private static Step Damage(Attack attack, AttackRoll roll)
    {
        var (damage, wounds, target) = (attack.Weapon.Damage, attack.Target.Stats.Wounds, attack.Target);
        var (fallen, remaining) = attack.Take(roll.Damage);
        var hurt = remaining > 0 && remaining < wounds ? T($" One more is hurt and has {remaining} left.", $" Otra está herida y le quedan {remaining}.") : "";
        var rolled = roll.DamageDice.Count > 0;
        var damageList = string.Join(", ", roll.Damage);
        var each = rolled ? 0 : (int)Math.Ceiling(wounds / (double)damage);

        return new Step(T("Take off the damage", "Resta el daño"), T("Each wound that got through does its Damage to one model. Finish that model before you start on the next. Damage left over from a hit is lost.", "Cada herida que pasó le hace su Daño a una miniatura. Termina con esa miniatura antes de empezar con la siguiente. El daño que sobra de un golpe se pierde.") + (roll.Critical > 0 ? T(" Take normal damage first, then Devastating Wounds.", " Resta primero el daño normal y luego Devastating Wounds.") : ""), "05.04")
        {
            Look =
            [
                new(T("This attack", "Este ataque"), T("Got through", "Pasaron"), $"{roll.Through}", T("wounds that were not saved", "heridas que no se salvaron")),
                rolled
                    ? new(attack.Weapon.Name, T("Damage rolled", "Daño obtenido"), damageList, T("for each one, in order", "por cada una, en orden"))
                    : new(attack.Weapon.Name, T("Damage (D)", "Daño (D)"), $"{damage}", T("taken off for each one", "se resta por cada una")),
                new(target.Name, T("Wounds (W)", "Heridas (W)"), $"{wounds}", T("what one model can take", "lo que aguanta una miniatura")) { Enemy = true },
            ],
            Ask = new(T($"How many of the {Count(target.Models, "model")} fall?", $"¿Cuántas caen, de {Count(target.Models, "miniatura")}?"), Near(fallen, fallen - 1, Math.Min(fallen + 1, target.Models), Math.Min(roll.Through, target.Models)), $"{fallen}",
                rolled
                    ? T($"Take them in order: {damageList}. Each model has {wounds} W, and leftover damage is lost when it falls. {Count(fallen, "model")} fall{(fallen == 1 ? "s" : "")}.{hurt}", $"Aplícalos en orden: {damageList}. Cada miniatura tiene {wounds} W, y el daño que sobra se pierde cuando cae. Miniaturas que caen: {fallen}.{hurt}")
                    : T($"One model has {wounds} W, so it takes {Count(each, "wound")} of {damage} damage to remove it. {Count(fallen, "model")} fall{(fallen == 1 ? "s" : "")}.{hurt}", $"Una miniatura tiene {wounds} W, así que hace falta {Count(each, "herida")} de {damage} de daño para retirarla. Miniaturas que caen: {fallen}.{hurt}"))
            {
                Help = rolled
                    ? T($"Go through the damage numbers in order, taking each one from the current model's {wounds} W. When a model hits 0 or less, remove it and start the next one fresh.", $"Recorre los números de daño en orden y resta cada uno a las {wounds} W de la miniatura actual. Cuando una llegue a 0 o menos, retírala y empieza la siguiente desde el principio.")
                    : T($"Work out how many wounds of {damage} D it takes to reach {wounds} W and remove one model. Then see how many full models {Count(roll.Through, "wound")} can finish.", $"Calcula cuántas heridas de {damage} D hacen falta para llegar a {wounds} W y retirar una miniatura. Luego mira cuántas miniaturas completas alcanzan a caer con {roll.Through}."),
            },
            Fallen = fallen,
        };
    }

    private static Step Recap(Attack attack, AttackRoll roll)
    {
        var (fallen, _) = attack.Take(roll.Damage);
        return new(T("The whole attack", "El ataque completo"), T($"This is always the order: hit, wound, save, damage. On average {attack.Average()} get through here. This example has {roll.Through}. Cover and the special abilities of units are left out here.", $"Este es siempre el orden: impactar, herir, salvar, daño. En promedio aquí pasan {attack.Average()}. En este ejemplo pasaron {roll.Through}. La cobertura y las habilidades especiales de las unidades no se cuentan aquí."), "05.01")
        {
            Fallen = fallen,
            Table =
            [
                new(T("Dice", "Dados"), $"{attack.Dice}"),
                new(T("Hits", "Impactos"), $"{roll.Hits}"),
                new(T("Wounds", "Heridas"), $"{roll.Wounds}"),
                new(T("Got through the save", "Pasaron la salvación"), $"{roll.Through}"),
                new(T("Models removed", "Miniaturas retiradas"), $"{fallen}", Applies: true),
            ],
            Tip = attack.Average() < 1
                ? T("This weapon is a poor match for that target. Look for more Strength or better AP.", "Esta arma no va bien contra ese blanco. Busca más Fuerza o mejor AP.")
                : T("Dice disappear at every step, and in a real match an attack may stop at any of them. Bring many dice, or a few very strong ones.", "En cada paso desaparecen dados, y en una partida real un ataque puede detenerse en cualquiera. Lleva muchos dados, o unos pocos muy fuertes."),
        };
    }

    private static Step Stop(string text, string rule) => new(T("The attack stops here", "El ataque termina aquí"), text, rule);
}
