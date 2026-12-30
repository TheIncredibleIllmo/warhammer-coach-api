namespace Api.Features.Stratagems;

/// <summary>
/// The stratagems every army has, in our own words. <paramref name="Level"/> is the coach's advice on when to
/// learn it: 1 first, 3 last. <paramref name="Needs"/> lists keywords of which the unit must have one.
/// </summary>
public sealed record Stratagem(string Id, string Name, int Cost, string Turn, string Phase, int Level, string Rule)
{
    public const string YourTurn = "Your turn";
    public const string TheirTurn = "Opponent's turn";
    public const string EitherTurn = "Either turn";
    public const string Core = "Core";

    public required string Does { get; init; }

    /// <summary>A moment on the table where this is the right one.</summary>
    public required string Moment { get; init; }

    public required string Tip { get; init; }

    public IReadOnlyList<string> Needs { get; init; } = [];

    /// <summary>Where it comes from: every army has the core ones, the others belong to one detachment.</summary>
    public string Source { get; init; } = Core;

    public static readonly IReadOnlyList<Stratagem> All =
    [
        new("command-reroll", "Command Re-roll", 1, EitherTurn, "Any", 1, "15.02")
        {
            Does = "Roll one die again. For a charge, both dice.",
            Moment = "Your best unit rolls too low for its charge",
            Tip = "The most useful one. Save it for a roll that really matters: a charge, or a save on your best unit.",
        },
        new("explosives", "Explosives", 1, YourTurn, "Shooting", 1, "15.05")
        {
            Does = "Six dice at an enemy you see within 8\". Each 4 or more is a wound that no armour can stop.",
            Moment = "It is your Shooting phase and tough armour stands 7\" from your squad",
            Tip = "About three wounds for one point. Great against tough units. Your squad must not have advanced, and neither side may be in combat.",
            Needs = ["EXPLOSIVES", "GRENADES"],
        },
        new("insane-bravery", "Insane Bravery", 1, YourTurn, "Command", 1, "15.04")
        {
            Does = "One unit passes its battle-shock roll without rolling.",
            Moment = "The unit on your main objective must take a battle-shock roll",
            Tip = "Only once per battle, and before you roll. It cannot help a unit that is already battle-shocked.",
        },
        new("smokescreen", "Smokescreen", 1, TheirTurn, "Shooting", 2, "15.10")
        {
            Does = "A unit with smoke, and units it hides, are harder to hit for the whole phase.",
            Moment = "Your opponent starts the Shooting phase and your tank stands in the open",
            Tip = "Use it at the start of their Shooting phase, before they pick a target.",
            Needs = ["SMOKE"],
        },
        new("fire-overwatch", "Fire Overwatch", 1, TheirTurn, "Movement", 2, "15.08")
        {
            Does = "One of your units shoots at an enemy within 24\", but only a 6 hits.",
            Moment = "Your opponent has finished moving and a weak unit stands close to your guns",
            Tip = "Best with many dice. The rules are not clear about flamers here, so agree with your opponent first.",
        },
        new("crushing-impact", "Crushing Impact", 1, YourTurn, "Charge", 2, "15.06")
        {
            Does = "After a charge, a vehicle or monster rolls as many dice as its Toughness. Each 5 or more wounds them, each 1 wounds you.",
            Moment = "Your walker has just finished its charge",
            Tip = "The tougher the machine, the more dice, up to 6 wounds. Careful when it has few wounds left.",
            Needs = ["VEHICLE", "MONSTER"],
        },
        new("rapid-ingress", "Rapid Ingress", 1, TheirTurn, "Movement", 3, "15.07")
        {
            Does = "A unit in reserve arrives at the end of your opponent's Movement phase.",
            Moment = "Your opponent has moved and left a gap where your reserves could land",
            Tip = "Not in the first round. Your unit is then ready to move and charge in your own turn.",
        },
        new("heroic-intervention", "Heroic Intervention", 1, TheirTurn, "Charge", 3, "15.11")
        {
            Does = "A unit close by charges an enemy that has just charged.",
            Moment = "Your opponent has charged your weakest squad and your best fighters stand beside it",
            Tip = "Your unit must be within 12\" and not in combat. Of your vehicles, only walkers and characters can do it.",
        },
        new("epic-challenge", "Epic Challenge", 1, EitherTurn, "Fight", 3, "15.03")
        {
            Does = "Your character's attacks can pick out the enemy character in a squad.",
            Moment = "Your hero is about to fight a squad that hides its leader",
            Tip = "Only worth it when their leader matters more than the squad.",
            Needs = ["CHARACTER"],
        },
        new("counteroffensive", "Counteroffensive", 2, TheirTurn, "Fight", 3, "15.12")
        {
            Does = "After an enemy unit has fought, one of your units fights next, before their other chargers.",
            Moment = "Two enemy units charged. The first has fought and the second is about to",
            Tip = "Costs two points, so plan ahead. It can save your best unit.",
        },
    ];
}
