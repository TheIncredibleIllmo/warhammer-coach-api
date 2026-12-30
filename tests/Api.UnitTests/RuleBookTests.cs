using Api.Features.Rules;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Api.UnitTests;

/// <summary>The text here is invented. Real rules never enter the repo.</summary>
public sealed class RuleBookTests
{
    private const string Text = """
        CONTENTS
        ▪ Tea Break 91.02
        [PDF page 7]
        91
        TEA BREAK
        MAKING TEA 91.01
        Before the battle, boil some
        water (see Tea Break, 91.02).
        It takes:
        ▪ One cup
        for each player.
        ▪
        A spoon.
        1. Pour: Fill the cup. This can
        take a moment.
        2. Wait: Do nothing.
        41

        [PDF page 8]
        ▪ Biscuits 91.03
        2 TEA BREAK 91.02
        Drink it.
        QUICK TEA 91.03 1CP
        CORE STRATAGEM
        WHEN: Any phase.
        [HOT‑WATER] 91.04
        It is hot.
        SUGAR 91.05
        MILK 91.06
        White, both of them.
        [PDF page 9]
        TEA SEQUENCE EXAMPLES
        Somebody boils water.
        """;

    private static Rule Find(string section) => RuleBook.Find(Text, section)!;

    [Fact]
    public void Joins_broken_lines_and_starts_a_new_one_at_each_point()
    {
        var rule = Find("91.01");

        Assert.Equal(("91.01", "Making tea"), (rule.Section, rule.Title));
        Assert.Equal(
            [
                "Before the battle, boil some water (see Tea Break, 91.02). It takes:",
                "▪ One cup for each player.",
                "▪ A spoon.",
                "1. Pour: Fill the cup. This can take a moment.",
                "2. Wait: Do nothing.",
            ],
            rule.Paragraphs);
    }

    [Theory]
    [InlineData("91.02", "Tea break", "Drink it.")] // the heading, not the line in the contents
    [InlineData("91.03", "Quick tea", "CORE STRATAGEM|WHEN: Any phase.")]
    [InlineData("91.05", "Sugar", "MILK 91.06|White, both of them.")] // two columns, two headings above the text of both
    [InlineData("91.04", "[HOT‑WATER]", "It is hot.")] // names of abilities keep their capitals
    public void Finds_every_kind_of_heading(string section, string title, string paragraphs)
    {
        Assert.Equal(title, Find(section).Title);
        Assert.Equal(paragraphs.Split('|'), Find(section).Paragraphs);
    }

    [Theory]
    [InlineData("91.09")]
    [InlineData("91.0")]
    [InlineData("")]
    [InlineData(".*")]
    public void An_unknown_section_is_not_there(string section) => Assert.Null(RuleBook.Find(Text, section));

    [Fact]
    public void Reads_the_files_on_this_computer_and_says_so_when_there_are_none()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            RuleBook book = new(new ConfigurationBuilder().AddInMemoryCollection([new("Army:Folder", root.FullName)]).Build());
            Assert.Equal("rule", book.Read("91.02").MustFail().Code);

            File.WriteAllText(Path.Combine(root.CreateSubdirectory("core-rules").FullName, "1-tea.txt"), Text);
            Assert.Equal("Tea break", book.Read("91.02").Must().Title);
            Assert.Equal("rule", book.Read("../91.02").MustFail().Code);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
