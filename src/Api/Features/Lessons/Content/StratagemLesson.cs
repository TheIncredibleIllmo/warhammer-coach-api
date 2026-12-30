using Api.Features.Stratagems;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class StratagemLesson
{
    private const int ExplosiveDice = 6;
    private const int ExplosiveTarget = 4;

    public static IEnumerable<Step> Steps(Scene scene)
    {
        var dice = Throw(ExplosiveDice, scene.Random);
        var good = dice.Count(d => d >= ExplosiveTarget);
        var throwers = scene.Army.With("EXPLOSIVES", "GRENADES");
        var smokers = scene.Army.With("SMOKE");
        var expensive = Stratagem.All.MaxBy(s => s.Cost)!;

        yield return new(T("A trick you pay for", "Un truco que se paga"), T("A stratagem is a special trick. You pay with Command Points (CP), and each one says when you may use it. You have ten that every army knows. Start with three.", "Una estratagema es un truco especial. Pagas con Puntos de Mando (CP), y cada una dice cuándo puedes usarla. Hay diez que conoce todo ejército. Empieza con tres."), "15.01")
        {
            Table = [.. Stratagem.All.Where(s => s.Level == 1).Select(s => new Row(s.Name, s.Does))],
            Ask = new(T($"You have 1 CP. {expensive.Name} costs {expensive.Cost}. Can you use it?", $"Tienes 1 CP. {expensive.Name} cuesta {expensive.Cost}. ¿Puedes usarla?"), YesNo, No, T("No credit here. Without enough points you cannot use it.", "Aquí no se fía. Sin puntos suficientes no puedes usarla.")) { Help = T($"Compare the CP you have with the cost of {expensive.Name}.", $"Compara los CP que tienes con el costo de {expensive.Name}.") },
        };
        yield return new(T("Three limits", "Tres límites"), T("Remember these and nobody will stop you at the table.", "Recuérdalos y nadie te detendrá en la mesa."), "15.01")
        {
            Table =
            [
                new(T("The same stratagem", "La misma estratagema"), T("Once in a phase", "Una vez por fase")), new(T("One unit", "Una unidad"), T("One stratagem in a phase", "Una estratagema por fase")), new(T("A battle-shocked unit", "Una unidad acobardada"), T("None at all", "Ninguna")),
            ],
            Ask = new(T("You used Command Re-roll in your Shooting phase. May you use it again in your Charge phase?", "Usaste Command Re-roll en tu fase de Disparo. ¿Puedes usarla otra vez en tu fase de Carga?"), YesNo, Yes, T("The limit is once in each phase, and the Charge phase is a new one.", "El límite es una vez en cada fase, y la fase de Carga es una nueva.")) { Help = T("Find the line for using the same stratagem, then compare the phases named in the question.", "Busca la línea sobre usar la misma estratagema y compara las fases nombradas en la pregunta.") },
        };
        yield return new("1. Command Re-roll", T("Did a roll go wrong? Pay 1 CP and roll that die again. For a charge you roll both dice again. It works in both turns.", "¿Salió mal una tirada? Paga 1 CP y vuelve a tirar ese dado. En una carga vuelves a tirar los dos dados. Funciona en los dos turnos."), "15.02")
        {
            Ask = new(T("Which roll does the coach save it for?", "¿Para qué tirada la guarda el entrenador?"), [T("A charge that must work", "Una carga que debe funcionar"), T("The first miss of the game", "El primer fallo de la partida")], T("A charge that must work", "Una carga que debe funcionar"), T("You get about two points in a round. Spend them where one die changes the battle.", "Recibes unos dos puntos por ronda. Gástalos donde un dado cambia la batalla.")) { Help = T("Think about which roll matters most before spending a point to roll again.", "Piensa qué tirada importa más antes de gastar un punto para volver a tirar.") },
            Tip = T("It does not work for battle-shock. The third stratagem of this lesson does.", "No funciona con el acobardamiento. La tercera estratagema de esta lección sí."),
        };
        yield return new("2. Explosives", T("Throw six dice at an enemy you can see within 8\". Each 4 or more is a mortal wound: 1 damage that no armor can stop.", "Tira seis dados contra un enemigo que veas a 8\" o menos. Cada 4 o más es una herida mortal: 1 de daño que ninguna armadura detiene."), "15.05")
        {
            Look = [new(T("Your units", "Tus unidades"), T("Can throw", "Pueden lanzar"), $"{throwers.Count}", throwers.Count == 0 ? T("none in this army", "ninguna en este ejército") : string.Join(", ", throwers.Select(u => u.Name)))],
            Ask = new(T("Which target is worth it?", "¿Qué blanco vale la pena?"), [T("A tank with great armor", "Un tanque con gran armadura"), T("A weak squad in the open", "Una escuadra débil al descubierto")], T("A tank with great armor", "Un tanque con gran armadura"), T("Armor does not help against mortal wounds, so use them where your guns fail.", "La armadura no ayuda contra las heridas mortales, así que úsalas donde tus armas fallan.")) { Help = T("Read what a mortal wound does, then compare the two targets.", "Lee qué hace una herida mortal y compara los dos blancos.") },
            Roll = new(true, dice, ExplosiveTarget, T($"{Count(good, "mortal wound")} for 1 CP. Three is normal.", $"{Count(good, "herida mortal")} por 1 CP. Tres es lo normal.")),
            Tip = T("Not after an advance, and not from combat or into combat.", "No después de avanzar, ni desde un combate ni hacia un combate."),
        };
        yield return new("3. Insane Bravery", T("A unit must test its nerve, and an objective depends on it? Pay 1 CP before you roll, and it passes.", "¿Una unidad debe probar sus nervios y de ella depende un objetivo? Paga 1 CP antes de tirar, y la supera."), "15.04")
        {
            Table = [new(T("When", "Cuándo"), T("Before the roll", "Antes de la tirada")), new(T("How often", "Cuántas veces"), T("Once in the whole battle", "Una vez en toda la batalla")), new(T("Already battle-shocked", "Ya acobardada"), T("Too late", "Demasiado tarde"))],
            Ask = new(T("You rolled and failed. May you use it now?", "Tiraste y fallaste. ¿Puedes usarla ahora?"), YesNo, No, T("It comes before the roll. Decide first, then roll.", "Va antes de la tirada. Primero decide, después tira.")) { Help = T("Find the timing in the table and compare it with what you have already done.", "Busca el momento en la tabla y compáralo con lo que ya hiciste.") },
        };
        yield return new(T("In their turn", "En el turno de tu rival"), T("You get a point in their Command phase too, because tricks also work in their turn. Learn these next.", "También recibes un punto en su fase de Mando, porque los trucos funcionan también en su turno. Aprende estos después."), "15.10")
        {
            Table = [.. Stratagem.All.Where(s => s.Level == 2).Select(s => new Row(s.Name, s.Does))],
            Look = [new(T("Your units", "Tus unidades"), T("Have smoke", "Tienen humo"), $"{smokers.Count}", smokers.Count == 0 ? T("none in this army", "ninguna en este ejército") : string.Join(", ", smokers.Select(u => u.Name)))],
            Tip = T("Keep one point for their turn. The Stratagems page shows all of them, with the units that can use them.", "Guarda un punto para el turno de tu rival. La página Estratagemas las muestra todas, con las unidades que pueden usarlas."),
        };
    }
}
