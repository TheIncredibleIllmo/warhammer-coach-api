using System.Globalization;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class CommandLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var unit = scene.Holder;
        var (full, things) = unit.Models > 1 ? (unit.Models, T("models", "miniaturas")) : (unit.Stats.Wounds, T("wounds", "heridas"));
        var left = full / 2;
        var half = (full / 2.0).ToString("0.#", CultureInfo.InvariantCulture);
        var nerve = unit.Stats.Leadership;
        var dice = Throw(2, scene.Random);
        var brave = dice.Sum() >= nerve;

        yield return new(T("Take your Command Point", "Toma tu Punto de Mando"), T("Both players gain one Command Point (CP). It happens in your Command phase and again in your opponent's.", "Los dos jugadores ganan un Punto de Mando (CP). Pasa en tu fase de Mando y otra vez en la de tu rival."), "08.02")
        {
            Table = [new(T("Your Command phase", "Tu fase de Mando"), T("+1 for you, +1 for them", "+1 para ti, +1 para tu rival")), new(T("Their Command phase", "Su fase de Mando"), T("+1 for you, +1 for them", "+1 para ti, +1 para tu rival"))],
            Ask = new(T("How many do you gain in a whole battle round?", "¿Cuántos ganas en una ronda de batalla completa?"), Near(2, 1, 3), "2", T("One in your Command phase and one in theirs.", "Uno en tu fase de Mando y uno en la de tu rival.")) { Help = T("A round has your turn and your rival's turn. Add your gains from both lines of the table.", "Una ronda tiene tu turno y el de tu rival. Suma lo que ganas en las dos líneas de la tabla.") },
            Tip = T("Keep a dice beside the table that shows your points.", "Ten un dado al lado de la mesa que muestre tus puntos."),
        };
        yield return new(T("Who must test its nerve?", "¿Quién debe probar sus nervios?"), T("Units that are down to half of their models, or fewer. A single model, such as a tank, tests when it is down to half of its wounds, or fewer. Units that are still battle-shocked test again.", "Las unidades a las que les queda la mitad de sus miniaturas, o menos. Una sola miniatura, como un tanque, hace la prueba cuando le queda la mitad de sus heridas o menos. Las unidades que siguen acobardadas la repiten."), "08.03")
        {
            Look = [new(unit.Name, T("Started with", "Empezó con"), $"{full}", things), new(unit.Name, T("Left", "Quedan"), $"{left}", things)],
            Ask = new(T($"Must {unit.Name} test?", $"¿Debe hacer la prueba {unit.Name}?"), YesNo, Yes, T($"Half of {full} is {half}, and {left} is half or less.", $"La mitad de {full} es {half}, y {left} es la mitad o menos.")) { Help = T($"Find half of {full}, then compare it with the {left} {things} left.", $"Calcula la mitad de {full} y compárala con las {left} {things} que quedan.") },
        };
        yield return new(T("The test", "La prueba"), T("Roll two dice and add them up. Reach the unit's Leadership (LD) and it stays calm. This is called a battle-shock roll.", "Tira dos dados y súmalos. Si llegas al Liderazgo (LD) de la unidad, mantiene la calma. Esto se llama tirada de acobardamiento."), "01.07")
        {
            Look = [new(unit.Name, "LD", $"{nerve}+", T("the total you need", "el total que necesitas"))],
            Ask = new(T("What must the two dice add up to?", "¿Cuánto deben sumar los dos dados?"), [.. Near(nerve, nerve - 2, nerve + 2).Select(n => T($"{n} or more", $"{n} o más"))], T($"{nerve} or more", $"{nerve} o más"), T($"LD {nerve}+ means {nerve} or more, for both dice together.", $"LD {nerve}+ significa {nerve} o más, con los dos dados juntos.")) { Help = T($"Look at {unit.Name}'s LD. The plus sign means the total can also be higher.", $"Mira el LD de {unit.Name}. El signo más indica que la suma también puede ser mayor.") },
            Roll = new(true, dice, nerve, brave ? T($"{dice.Sum()}. {unit.Name} stays calm.", $"{dice.Sum()}. {unit.Name} mantiene la calma.") : T($"{dice.Sum()}. {unit.Name} is battle-shocked.", $"{dice.Sum()}. {unit.Name} queda acobardada.")) { Together = true },
        };
        yield return new(T("What if it fails?", "¿Y si falla?"), T("The unit stays on the table and can still move, shoot and fight. But it is battle-shocked, and that costs you three things.", "La unidad se queda en la mesa y todavía puede mover, disparar y combatir. Pero está acobardada, y eso te cuesta tres cosas."), "01.07")
        {
            Table =
            [
                new(T("Objectives", "Objetivos"), T("Its models count for nothing", "Sus miniaturas no cuentan nada")), new(T("Stratagems", "Estratagemas"), T("You cannot use one on it", "No puedes usar ninguna en ella")), new(T("Actions", "Acciones"), T("It cannot start or finish a mission task", "No puede empezar ni terminar una tarea de la misión")),
            ],
            Ask = new(T("Your battle-shocked unit stands alone on an objective. Do you control it?", "Tu unidad acobardada está sola en un objetivo. ¿Lo controlas?"), YesNo, No, T("It counts for zero, and zero controls nothing. Send another unit to help.", "Cuenta como cero, y cero no controla nada. Manda otra unidad a ayudar.")) { Help = T("Find the objectives line in the table and consider who else is there.", "Busca la línea de objetivos en la tabla y piensa quién más está ahí.") },
            Tip = T("It tests again in your next Command phase. Pass, and it is back to normal. If it must leave combat before that, every model rolls 1 dice, and each 1 or 2 hurts the unit.", "Repite la prueba en tu próxima fase de Mando. Si la supera, vuelve a la normalidad. Si antes debe salir del combate, cada miniatura tira 1 dado, y cada 1 o 2 hiere a la unidad."),
        };
    }
}
