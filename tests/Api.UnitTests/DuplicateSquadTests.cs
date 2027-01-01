using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class DuplicateSquadTests
{
    private const string Twins = """
        Twins (200 Points)

        Line Squad (100 Points)
        • 5x Trooper
        ◦ 5x Rifle
        ◦ 5x Blade

        Line Squad (100 Points)
        • 5x Trooper
        ◦ 5x Rifle
        ◦ 5x Blade
        """;

    private static readonly Unit Sheet = new("Line Squad", 1, new(6, 4, 3, 2, 6, 2))
    {
        Weapons = [new("Rifle", 24, 2, 3, 4, 1, 1), new("Blade", 0, 2, 3, 4, 0, 1)],
        Keywords = ["INFANTRY"],
    };

    /// <summary>Units are records: two squads that compare as equal would leave a lesson with nobody to fight.</summary>
    [Fact]
    public void A_list_with_two_identical_squads_has_every_lesson()
    {
        var army = ArmyListReader.Read(Twins, [Sheet]);

        Assert.Equal(2, army.Units.Count);
        Assert.Contains(Lesson.For(army), l => l.Id == "play-turn");
        Assert.All(Lesson.For(army), lesson =>
        {
            var scene = new Scene(army, new Random(1)) { Opponents = [PracticeOpponent.Opponent] };
            Assert.NotEmpty(GetLesson.Build(new(lesson.Id, null, null, null), scene).Must().Steps);
        });
    }
}
