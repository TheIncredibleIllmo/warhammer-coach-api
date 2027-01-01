using Api.Common;

namespace Api.Features.Training;

/// <param name="Lesson">The lesson that explains this skill step by step.</param>
/// <param name="Help">How to work out the answer, shown on request during a drill.</param>
public sealed record Skill(string Id, string Name, string Pitch, string Lesson, string Help)
{
    /// <summary>In the order a beginner should learn them.</summary>
    public static IReadOnlyList<Skill> All => Skills.Value;

    private static readonly PerLanguage<IReadOnlyList<Skill>> Skills = new(() =>
    [
        new("turn", T("Turn flow", "Orden del turno"), T("Know what your unit may do next.", "Saber qué puede hacer tu unidad después."), "turn",
            T("Say the phases in order: Command, Movement, Shooting, Charge, Fight. Then ask what the unit already did this turn. Moving fast or running away costs something later.", "Di las fases en orden: Mando, Movimiento, Disparo, Carga, Combate. Después pregunta qué hizo ya la unidad en este turno. Moverse rápido o escapar cuesta algo más tarde.")),
        new("move", T("Movement", "Movimiento"), T("How far, through what, and how close together.", "Cuánto, a través de qué y qué tan juntas."), "move",
            T("Start with the number after M. When you advance, add 1 dice. Then check three things: 1 squadmate within 2\", all models within 9\", and more than 2\" from enemies.", "Empieza con el número después de M. Si avanzas, suma 1 dado. Luego revisa tres cosas: 1 compañera a 2\" o menos, todas dentro de 9\" y a más de 2\" de los enemigos.")),
        new("hit", T("Hit rolls", "Tiradas para impactar"), T("Read the shot, then the cover.", "Mira el disparo y después la cobertura."), "shoot",
            T("Look at the skill of the weapon. That number or more hits. If the target is in cover, add 1 to the number you need.", "Mira la habilidad del arma. Ese número o más impacta. Si el blanco está en cobertura, súmale 1 al número que necesitas.")),
        new("wound", T("Wound rolls", "Tiradas para herir"), T("Strength against Toughness, by reflex.", "Fuerza contra Resistencia, por reflejo."), "shoot",
            T("Compare S with T. Equal needs 4+. Higher needs 3+, and double or more needs 2+. Lower needs 5+, and half or less needs 6+.", "Compara S con T. Si son iguales, necesitas 4+. Si S es mayor, 3+; si es el doble o más, 2+. Si es menor, 5+; si es la mitad o menos, 6+.")),
        new("save", T("Save rolls", "Tiradas de salvación"), T("Armor, AP and the save that ignores it.", "Armadura, AP y la salvación que lo ignora."), "shoot",
            T("Add the AP to the Save: 3+ against AP -1 becomes 4+. If that is worse than the invulnerable save, use the invulnerable save. More than 6 means no save.", "Suma el AP a la Salvación: 3+ contra AP -1 pasa a 4+. Si eso es peor que la salvación invulnerable, usa la invulnerable. Más de 6 significa que no hay salvación.")),
        new("charge", T("Charging", "Cargar"), T("Two dice, one distance.", "Dos dados, una distancia."), "charge",
            T("You roll two dice and add them. The total must reach the whole distance. Seven is the most common total: below it you usually make it, above it you usually do not.", "Tiras dos dados y los sumas. El total debe cubrir toda la distancia. El siete es el total más común: por debajo casi siempre lo logras, por encima casi nunca.")),
        new("fight", T("Fighting", "Combatir"), T("Who hits first, and who hits back.", "Quién pega primero y quién responde."), "fight",
            T("The order is: both sides step closer, chargers fight, then players take turns, then both sides step again.", "Primero los dos bandos se acercan y combaten los que cargaron. Luego los jugadores se turnan y ambos vuelven a dar un paso.")),
        new("control", T("Objectives", "Objetivos"), T("Count control and take the ground.", "Cuenta el control y toma el terreno."), "objective",
            T("For each side, multiply the models by their OC. Battle-shocked units count as zero. The higher total wins, and a tie belongs to nobody.", "Para cada bando, multiplica las miniaturas por su OC. Las unidades acobardadas cuentan como cero. Gana el total más alto, y un empate no es de nadie.")),
        new("stratagem", T("Stratagems", "Estratagemas"), T("The right trick at the right moment.", "El truco correcto en el momento correcto."), "stratagems",
            T("Ask two things: whose turn is it, and which phase is it? That leaves only one or two stratagems to choose from.", "Pregunta dos cosas: de quién es el turno y qué fase es. Eso deja solo una o dos estratagemas para elegir.")),
        new("opening", T("First turn", "Primer turno"), T("Safe, and close to objectives.", "A salvo y cerca de los objetivos."), "first-turn",
            T("Objectives before kills. To know if you are safe, add 12\" to the Move of the enemy: that is as far as it can move and charge.", "Los objetivos van antes que las bajas. Para saber si estás a salvo, suma 12\" al Movimiento del enemigo: hasta ahí puede mover y cargar.")),
    ]);
}
