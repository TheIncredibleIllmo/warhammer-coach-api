namespace Api.Data;

/// <summary>The army list the player pasted, as the official app exports it. One for each player.</summary>
public sealed class SavedList
{
    public int PlayerId { get; set; }

    public required string Text { get; set; }
}
