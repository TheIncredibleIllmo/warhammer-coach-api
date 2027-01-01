using System.Text;
using Api.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Api.UnitTests;

public sealed class LibraryTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private readonly FakeSource _source = new();
    private readonly FakeClock _clock = new();
    private readonly Library _library;

    public LibraryTests() => _library = new(_source, _clock, NullLogger<Library>.Instance);

    [Fact]
    public async Task Reads_the_texts_without_their_header_and_no_pictures()
    {
        _source.Files["tea/green.md"] = "---\nedition: 11\nsource: a tea book\n---\n# Green\n";
        _source.Files["tea/plain.txt"] = "Plain\n---\nnot a header\n";
        _source.Files["tea/notes.json"] = "{}";
        _source.Files["maps/one.png"] = "picture";

        var texts = await _library.ReadAsync(Ct);

        Assert.Equal(["tea/green.md", "tea/notes.json", "tea/plain.txt"], texts.All.Select(t => t.Name));
        Assert.Equal("# Green\n", texts.Find("tea/green.md"));
        Assert.Equal("Plain\n---\nnot a header\n", texts.Find("tea/plain.txt"));
        Assert.DoesNotContain("maps/one.png", _source.Asked);
    }

    [Fact]
    public async Task Leaves_the_archive_alone()
    {
        _source.Files["archive/tea.md"] = "Old";
        Assert.Empty((await _library.ReadAsync(Ct)).All);
        Assert.Empty(_source.Asked);
    }

    [Fact]
    public async Task Looks_for_changes_once_a_minute_and_reads_only_what_changed()
    {
        _source.Files["a.md"] = "one";
        _source.Files["b.md"] = "two";
        await _library.ReadAsync(Ct);
        _source.Files["a.md"] = "changed";
        _source.Files.Remove("b.md");
        _source.Files["c.md"] = "new";
        _source.Asked.Clear();

        _clock.Now += TimeSpan.FromSeconds(59);
        Assert.Equal("one", (await _library.ReadAsync(Ct)).Find("a.md"));
        Assert.Equal(1, _source.Lists);

        _clock.Now += TimeSpan.FromSeconds(2);
        var texts = await _library.ReadAsync(Ct);
        Assert.Equal(["a.md", "c.md"], texts.All.Select(t => t.Name));
        Assert.Equal("changed", texts.Find("a.md"));
        Assert.Equal(["a.md", "c.md"], _source.Asked.Order());
    }

    [Fact]
    public async Task Keeps_what_it_has_when_the_storage_is_away_and_asks_again_after_a_minute()
    {
        _source.Files["a.md"] = "one";
        await _library.ReadAsync(Ct);
        _source.Away = true;
        _source.Files["a.md"] = "changed";

        _clock.Now += TimeSpan.FromMinutes(2);
        Assert.Equal("one", (await _library.ReadAsync(Ct)).Find("a.md"));
        await _library.ReadAsync(Ct);
        Assert.Equal(2, _source.Lists);

        _source.Away = false;
        _clock.Now += TimeSpan.FromMinutes(2);
        Assert.Equal("changed", (await _library.ReadAsync(Ct)).Find("a.md"));
    }

    [Fact]
    public async Task Is_empty_when_the_storage_was_never_there()
    {
        _source.Away = true;
        Assert.Empty((await _library.ReadAsync(Ct)).All);
        Assert.Equal("library", (await _library.OpenAsync("maps/one.png", Ct)).MustFail().Code);
    }

    [Fact]
    public async Task Keeps_the_old_text_when_one_file_cannot_be_read()
    {
        _source.Files["a.md"] = "one";
        _source.Files["b.md"] = "two";
        await _library.ReadAsync(Ct);
        _source.Files["a.md"] = "changed";
        _source.Files["b.md"] = "changed";
        _source.Broken = "a.md";

        _clock.Now += TimeSpan.FromMinutes(2);
        var texts = await _library.ReadAsync(Ct);
        Assert.Equal(("one", "changed"), (texts.Find("a.md"), texts.Find("b.md")));

        _source.Broken = null;
        _clock.Now += TimeSpan.FromMinutes(2);
        Assert.Equal("changed", (await _library.ReadAsync(Ct)).Find("a.md"));
    }

    [Fact]
    public async Task Many_readers_at_once_ask_the_storage_once()
    {
        _source.Files["a.md"] = "one";
        _source.Wait = new TaskCompletionSource();
        var readers = Enumerable.Range(0, 20).Select(_ => _library.ReadAsync(Ct)).ToList();
        _source.Wait.SetResult();

        Assert.All(await Task.WhenAll(readers), texts => Assert.Equal("one", texts.Find("a.md")));
        Assert.Equal(1, _source.Lists);
    }

    [Fact]
    public async Task A_reader_that_leaves_does_not_spoil_it_for_the_others()
    {
        _source.Files["a.md"] = "one";
        _source.Wait = new TaskCompletionSource();
        using var impatient = new CancellationTokenSource();
        var leaves = _library.ReadAsync(impatient.Token);
        var stays = _library.ReadAsync(Ct);
        await impatient.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => leaves);
        _source.Wait.SetResult();

        Assert.Equal("one", (await stays).Find("a.md"));
    }

    [Theory]
    [InlineData("maps/two.png")]
    [InlineData("../maps/one.png")]
    [InlineData("maps/../maps/one.png")]
    [InlineData("archive/old.png")]
    [InlineData("")]
    public async Task Opens_only_what_the_library_lists(string name)
    {
        _source.Files["maps/one.png"] = "picture";
        _source.Files["archive/old.png"] = "picture";

        Assert.Equal("picture", Encoding.UTF8.GetString((await _library.OpenAsync("maps/one.png", Ct)).Must()));
        _source.Asked.Clear();
        Assert.Equal("library", (await _library.OpenAsync(name, Ct)).MustFail().Code);
        Assert.Empty(_source.Asked);
    }

    [Fact]
    public async Task A_folder_is_a_library_too()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(root.CreateSubdirectory("tea").FullName, "green.md"), "Green");
            FolderSource folder = new(root.FullName);
            var file = Assert.Single((await folder.ListAsync(Ct)).Must());

            Assert.Equal("tea/green.md", file.Name);
            Assert.Equal("Green", Encoding.UTF8.GetString((await folder.ReadAsync("tea/green.md", Ct)).Must()));
            Assert.Equal("library", (await folder.ReadAsync("tea/black.md", Ct)).MustFail().Code);
            Assert.Empty((await new FolderSource(Path.Combine(root.FullName, "nowhere")).ListAsync(Ct)).Must());
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeSource : ILibrarySource
    {
        private static readonly Error Gone = new(ErrorKind.Unreadable, "storage", "away");

        public Dictionary<string, string> Files { get; } = [];

        public List<string> Asked { get; } = [];

        public int Lists { get; private set; }

        public bool Away { get; set; }

        public string? Broken { get; set; }

        public TaskCompletionSource? Wait { get; set; }

        public async Task<Result<IReadOnlyList<LibraryFile>>> ListAsync(CancellationToken ct)
        {
            Lists++;
            if (Wait is not null) await Wait.Task.WaitAsync(ct);
            return Away ? Gone : Result.Ok<IReadOnlyList<LibraryFile>>([.. Files.Select(f => new LibraryFile(f.Key, f.Value))]);
        }

        public Task<Result<byte[]>> ReadAsync(string name, CancellationToken ct)
        {
            lock (Asked) Asked.Add(name);
            return Task.FromResult<Result<byte[]>>(Away || name == Broken ? Gone : Encoding.UTF8.GetBytes(Files[name]));
        }
    }
}
