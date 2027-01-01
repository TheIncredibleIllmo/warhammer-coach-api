using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class UnitLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var unit = scene.Holder;
        var (name, stats) = (unit.Name, unit.Stats);
        var weapon = unit.Weapons.MaxBy(w => w.Range)!;

        yield return new(T("This is your unit", "Esta es tu unidad"), T($"{name} is one unit of {Count(unit.Models, "model")}. They move, shoot and fight together. The unit's datasheet has a row of numbers. Let's read them one by one.", $"{name} es una unidad de {Count(unit.Models, "miniatura")}. Mueven, disparan y combaten juntas. Su hoja de datos tiene una fila de números. Los vemos uno por uno."), "01.02")
        {
            Table =
            [
                new("M", T("How far it moves", "Cuánto mueve")), new("T", T("How hard it is to hurt", "Qué tan difícil es herirla")), new("SV", T("Its armor", "Su armadura")),
                new("W", T("What one model can take", "Lo que aguanta una miniatura")), new("LD", T("Its nerve", "Sus nervios")), new("OC", T("How much it counts on an objective", "Cuánto cuenta en un objetivo")),
            ],
        };
        yield return new(T("M: Move", "M: Movimiento"), T("How far each model may walk in a normal move, in inches. Measure from the base.", "Cuánto puede caminar cada miniatura en un movimiento normal, en pulgadas. Mide desde la base."), "09.05")
        {
            Look = [new(name, MoveLabel, $"{stats.Move}\"", T("inches for each model", "pulgadas por cada miniatura"))],
            Ask = new(T("How far may each model go?", "¿Cuánto puede mover cada miniatura?"), [.. Near(stats.Move, stats.Move - 2, stats.Move * 2).Select(n => $"{n}\"")], $"{stats.Move}\"", T($"The number after M is the distance: {stats.Move}\".", $"El número después de M es la distancia: {stats.Move}\"."))
            { Help = T($"Look at the M value shown for {name} above. That single number in inches is the distance for a normal move.", $"Mira el valor de M que aparece para {name} arriba. Ese número en pulgadas es la distancia de un movimiento normal.") },
        };
        yield return new(T("W: Wounds", "W: Heridas"), T("How much damage one model can take before you remove it. Damage stays on the model.", "Cuánto daño aguanta una miniatura antes de que la retires. El daño se queda en la miniatura."), "05.04")
        {
            Look = [new(name, "W", $"{stats.Wounds}", T("for each model", "por cada miniatura"))],
            Ask = new(T("One model takes 1 damage. Do you remove it?", "Una miniatura recibe 1 de daño. ¿La retiras?"), YesNo, stats.Wounds == 1 ? Yes : No,
                stats.Wounds == 1 ? T("It had only 1 wound, so it is gone.", "Solo tenía 1 herida, así que desaparece.") : T($"It had {stats.Wounds}, so it stays with {stats.Wounds - 1} left. Put a dice beside it to remember.", $"Tenía {stats.Wounds}, así que se queda con {stats.Wounds - 1}. Pon un dado a su lado para recordarlo."))
            { Help = T($"Compare 1 damage with the Wounds (W) of {name} shown above. A model is only removed when its damage reaches W.", $"Compara 1 de daño con las Heridas (W) de {name} arriba. Una miniatura solo se retira cuando su daño llega a W.") },
        };
        yield return new(T("SV: Save", "SV: Salvación"), T("The dice roll that stops a wound. A plus means \"or more\". So a LOWER number is better, because more rolls reach it.", "La tirada que detiene una herida. El signo más significa \"o más\". Así que un número MÁS BAJO es mejor, porque más resultados lo alcanzan."), "05.04")
        {
            Look = [new(name, "SV", $"{stats.Save}+", T($"a {stats.Save} or more stops the wound", $"un {stats.Save} o más detiene la herida"))],
            Ask = new(T("Which armor is better?", "¿Qué armadura es mejor?"), ["2+", "5+"], "2+", T("2+ works on five of the six sides of a dice. 5+ works on only two.", "2+ funciona en cinco de las seis caras de un dado. 5+ funciona solo en dos."))
            { Help = T("Each number means that result or higher stops the wound. Count how many sides of a six-sided dice reach each one.", "Cada número significa que ese resultado o mayor detiene la herida. Cuenta cuántas caras de un dado de seis alcanzan cada uno.") },
        };
        yield return new(T("OC: Objective Control", "OC: Control de Objetivos"), T("How much each model counts when you stand on an objective. Add up the OC of all the models that are there.", "Cuánto cuenta cada miniatura cuando estás en un objetivo. Suma el OC de todas las miniaturas que están ahí."), "14.02")
        {
            Look = [new(name, "OC", $"{stats.Control}", T("for each model", "por cada miniatura")), new(name, T("Models", "Miniaturas"), $"{unit.Models}", T("in the unit", "en la unidad"))],
            Ask = new(T("The whole unit stands on an objective. What does it count for?", "Toda la unidad está en un objetivo. ¿Cuánto cuenta?"), Near(unit.Control, stats.Control, unit.Models, unit.Control + 2), $"{unit.Control}",
                T($"{unit.Models} × {stats.Control} = {unit.Control}. The side with more takes the objective.", $"{unit.Models} × {stats.Control} = {unit.Control}. El bando con más toma el objetivo."))
            { Help = T($"Find OC ({stats.Control}) and Models ({unit.Models}) for {name} above. Multiply those two numbers to get the total.", $"Busca OC ({stats.Control}) y Miniaturas ({unit.Models}) de {name} arriba. Multiplica esos dos números para sacar el total.") },
        };
        yield return new(T("A weapon line", "La línea de un arma"), T($"Weapons have their own row. This is the {weapon.Name}. You read it from left to right while you attack.", $"Las armas tienen su propia fila. Esta es {weapon.Name}. La lees de izquierda a derecha mientras atacas."), "04.03")
        {
            Look =
            [
                new(weapon.Name, T("Range", "Alcance"), weapon.Melee ? T("Melee", "Combate") : $"{weapon.Range}\"", T("how far it reaches", "hasta dónde llega")),
                new(weapon.Name, "A", weapon.RolledAttacks ?? $"{weapon.Attacks}", T("how many dice", "cuántos dados")),
                new(weapon.Name, weapon.Melee ? "WS" : "BS", weapon.Torrent ? "-" : $"{weapon.Skill}+", T("what you need to hit", "lo que necesitas para impactar")),
                new(weapon.Name, "S", $"{weapon.Strength}", T("compared with their T, to wound", "se compara con su T, para herir")),
                new(weapon.Name, ApLabel, Ap(weapon.Ap), T("makes their armor worse", "empeora su armadura")),
                new(weapon.Name, "D", weapon.RolledDamage ?? $"{weapon.Damage}", T("damage for each wound that gets through", "daño por cada herida que pasa")),
            ],
            Ask = new(T("Which number do you compare with the enemy's Toughness?", "¿Qué número comparas con la Resistencia del enemigo?"), ["A", "S", "AP"], "S", T("Strength against Toughness tells you what you need to wound. You will do it in the shooting lesson.", "La Fuerza contra la Resistencia te dice qué necesitas para herir. Lo harás en la lección de disparo."))
            { Help = T("Read the notes under the weapon's stat letters above. Find the note that mentions Toughness (T).", "Lee las notas debajo de las letras del arma. Busca la nota que menciona la Resistencia (T).") },
        };
    }
}
