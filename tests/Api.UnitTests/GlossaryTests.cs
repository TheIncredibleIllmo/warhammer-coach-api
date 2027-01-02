using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

public sealed class GlossaryTests
{
    private static readonly ArmyNotes Notes = ArmyNotes.Read("""
        { "words": [{ "name": "War songs", "means": "A song for the whole crew. Pick one.", "forms": ["war song", "war songs"],
                      "choices": [{ "name": "Loud", "means": "Run faster" }, { "name": "Quiet", "means": "Hide better" }] }] }
        """).Must();

    private static string[] Names(params string?[] texts) => [.. Glossary.In(Notes, texts).Select(w => w.Name)];

    [Fact]
    public void Finds_each_word_once_and_those_of_the_army_first() =>
        Assert.Equal(["War songs", "Mortal wounds", "D3"], Names("It suffers D3 mortal wounds.", "A War Song may stop a mortal wound."));

    [Fact]
    public void A_choice_comes_with_everything_the_player_can_pick()
    {
        var song = Glossary.In(Notes, "Start a war song.").Single();

        Assert.Equal([new("Loud", "Run faster"), new("Quiet", "Hide better")], song.Choices);
    }

    [Theory]
    [InlineData("You discover a map.")] // no "cover"
    [InlineData("The shape is flat.")] // no "AP"
    [InlineData("A D30 would be odd.")] // no "D3"
    [InlineData("An octopus, oc.")] // "OC" only in capitals
    [InlineData(null)]
    public void A_part_of_a_word_is_not_the_word(string? text) => Assert.Empty(Names(text));

    [Fact]
    public void Dice_in_front_or_a_number_behind_still_count() => Assert.Equal(["D3", "D6"], Names("Roll 2D6 or D3+3."));

    [Fact]
    public void Spanish_finds_its_own_words() =>
        Assert.Equal(["Heridas mortales", "Cobertura"], Helpers.In("es-419", () => Names("Sin cobertura sufre una herida mortal.")));

    [Fact]
    public void Old_notes_without_words_still_work() => Assert.Empty(ArmyNotes.Read("{}").Must().Words);

    /// <summary>An ability without our own words is shown as printed, in English, on the Spanish page too.</summary>
    [Fact]
    public void A_printed_english_text_finds_its_words_in_spanish() =>
        Assert.Equal(["Heridas mortales"], Helpers.In(Api.Common.Language.Spanish, () => Names("It suffers 2 mortal wounds.")));
}
