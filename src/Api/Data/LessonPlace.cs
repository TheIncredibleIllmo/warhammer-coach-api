namespace Api.Data;

/// <summary>Where the player stopped in a lesson. Gone once the lesson is finished.</summary>
public sealed class LessonPlace
{
    public int PlayerId { get; set; }
    public required string LessonId { get; set; }

    /// <summary>Rolls the same dice again.</summary>
    public int Seed { get; set; }

    /// <summary>The step on screen, from 0.</summary>
    public int Step { get; set; }

    /// <summary>How many steps the lesson had.</summary>
    public int Steps { get; set; }

    /// <summary>The option picked at each step, from 0, and -1 where nothing was picked. Numbers, because the words depend on the language.</summary>
    public List<int> Picks { get; set; } = [];

    /// <summary>The steps whose dice were rolled.</summary>
    public List<int> Rolled { get; set; } = [];

    /// <summary>Who attacks whom, in the lessons about attacks.</summary>
    public string? Unit { get; set; }
    public string? Weapon { get; set; }
    public string? Target { get; set; }
}
