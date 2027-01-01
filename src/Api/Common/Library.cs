namespace Api.Common;

/// <param name="Name">The path inside the library, with forward slashes: <c>core-rules/terrain.txt</c>.</param>
/// <param name="Version">Changes when the file changes.</param>
public sealed record LibraryFile(string Name, string Version);

/// <summary>Where the library is kept: the owner's private storage, or a folder with invented texts in a test.</summary>
public interface ILibrarySource
{
    Task<Result<IReadOnlyList<LibraryFile>>> ListAsync(CancellationToken ct);

    Task<Result<byte[]>> ReadAsync(string name, CancellationToken ct);
}

/// <summary>One text of the library, without the header on top of it.</summary>
public sealed record LibraryText(string Name, string Body)
{
    public string Folder => Name.Contains('/') ? Name[..Name.LastIndexOf('/')] : "";
}

/// <summary>Every text of the library at one moment, ordered by name.</summary>
public sealed class LibraryTexts(IEnumerable<LibraryText> texts)
{
    public static LibraryTexts None { get; } = new([]);

    public IReadOnlyList<LibraryText> All { get; } = [.. texts.OrderBy(t => t.Name, StringComparer.Ordinal)];

    /// <summary>The texts directly in a folder, as <c>.txt</c> or <c>.md</c>.</summary>
    public IEnumerable<LibraryText> In(string folder) =>
        All.Where(t => t.Folder == folder && Path.GetExtension(t.Name) is ".txt" or ".md");

    public string? Find(string name) => All.FirstOrDefault(t => t.Name == name)?.Body;
}

/// <summary>
/// The only reader of the owner's texts and maps. Texts stay in memory and never on disk. It looks for changes at
/// most once a minute, and keeps what it has when the storage cannot be reached.
/// </summary>
public sealed class Library(ILibrarySource source, TimeProvider clock, ILogger<Library> log)
{
    private sealed record CachedText(string Version, LibraryText Text);

    private sealed record Snapshot(HashSet<string> Names, Dictionary<string, CachedText> Cache, LibraryTexts Texts);

    private readonly object _gate = new();
    private Snapshot _snapshot = new([], [], LibraryTexts.None);
    private Task<Snapshot>? _refresh;
    private DateTimeOffset _nextLook;

    public static Error Missing => Error.NotFound("library", T("This is not in your library.", "Esto no está en tu biblioteca."));

    internal static Error Unreadable => new(ErrorKind.Unreadable, "library",
        T("Your library could not be read.", "No se pudo leer tu biblioteca."));

    public async Task<LibraryTexts> ReadAsync(CancellationToken ct) => (await LookAsync(ct)).Texts;

    /// <summary>A file that is not a text, such as a map. Only a name that the library lists is ever asked for.</summary>
    public async Task<Result<byte[]>> OpenAsync(string name, CancellationToken ct)
    {
        var snapshot = await LookAsync(ct);
        return snapshot.Names.Contains(name) ? await source.ReadAsync(name, ct) : Missing;
    }

    private Task<Snapshot> LookAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var now = clock.GetUtcNow();
            if (_refresh is null || (_refresh.IsCompleted && now >= _nextLook))
            {
                _nextLook = now.AddMinutes(1);
                _refresh = RefreshAsync();
            }

            return _refresh.WaitAsync(ct);
        }
    }

    private async Task<Snapshot> RefreshAsync()
    {
        var listed = await source.ListAsync(CancellationToken.None);
        if (!listed.Get(out var files, out _))
        {
            log.LogWarning("Could not list the library.");
            return _snapshot;
        }

        var active = files.Where(file => !file.Name.StartsWith("archive/", StringComparison.Ordinal)).ToList();
        var cache = new Dictionary<string, CachedText>(StringComparer.Ordinal);
        var texts = active.Where(file => Path.GetExtension(file.Name) is ".txt" or ".md" or ".json");
        foreach (var batch in texts.Chunk(4))
        {
            var loaded = await Task.WhenAll(batch.Select(LoadTextAsync));
            foreach (var text in loaded)
            {
                if (text is not null) cache[text.Text.Name] = text;
            }
        }

        _snapshot = new(
            active.Select(file => file.Name).ToHashSet(StringComparer.Ordinal),
            cache,
            new LibraryTexts(cache.Values.Select(entry => entry.Text)));
        return _snapshot;
    }

    private async Task<CachedText?> LoadTextAsync(LibraryFile file)
    {
        _snapshot.Cache.TryGetValue(file.Name, out var old);
        if (old?.Version == file.Version) return old;

        var read = await source.ReadAsync(file.Name, CancellationToken.None);
        if (!read.Get(out var bytes, out _))
        {
            log.LogWarning("Could not read a library text.");
            return old;
        }

        using var reader = new StreamReader(new MemoryStream(bytes));
        var body = reader.ReadToEnd();
        if (Path.GetExtension(file.Name) is ".txt" or ".md") body = WithoutHeader(body);
        return new(file.Version, new(file.Name, body));
    }

    private static string WithoutHeader(string text)
    {
        var remaining = text.AsSpan();
        var opening = true;
        while (!remaining.IsEmpty)
        {
            var end = remaining.IndexOfAny('\r', '\n');
            var line = end < 0 ? remaining : remaining[..end];
            var delimiter = line.SequenceEqual("---");
            if (opening && !delimiter) return text;

            var newline = end >= 0 && remaining[end..].StartsWith("\r\n", StringComparison.Ordinal) ? 2 : 1;
            remaining = end < 0 ? [] : remaining[(end + newline)..];
            if (!opening && delimiter) return remaining.ToString();
            opening = false;
        }

        return text;
    }
}
