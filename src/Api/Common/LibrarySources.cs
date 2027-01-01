using System.Net.Sockets;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Api.Common;

/// <summary>A folder with texts, for tests. Without the folder the library is empty.</summary>
public sealed class FolderSource(string root) : ILibrarySource
{
    public Task<Result<IReadOnlyList<LibraryFile>>> ListAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var files = new List<LibraryFile>();
        try
        {
            if (IsFolder(root))
            {
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    AttributesToSkip = FileAttributes.ReparsePoint,
                    IgnoreInaccessible = false,
                };
                foreach (var file in new DirectoryInfo(root).EnumerateFiles("*", options))
                {
                    ct.ThrowIfCancellationRequested();
                    var name = Path.GetRelativePath(root, file.FullName).Replace(Path.DirectorySeparatorChar, '/');
                    files.Add(new(name, FormattableString.Invariant($"{file.LastWriteTimeUtc.Ticks}:{file.Length}")));
                }
            }
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException)
        {
            if (Directory.Exists(root))
                return Task.FromResult<Result<IReadOnlyList<LibraryFile>>>(Library.Unreadable);
            files.Clear();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult<Result<IReadOnlyList<LibraryFile>>>(Library.Unreadable);
        }

        return Task.FromResult(Result.Ok<IReadOnlyList<LibraryFile>>(files));
    }

    public async Task<Result<byte[]>> ReadAsync(string name, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (name.Length == 0) return Library.Missing;

        try
        {
            if (!IsFolder(root)) return Library.Missing;

            var path = root;
            var invalid = Path.GetInvalidFileNameChars();
            foreach (var part in name.Split('/'))
            {
                if (part is "" or "." or ".." || part.IndexOfAny(invalid) >= 0 ||
                    (OperatingSystem.IsWindows() && part[^1] is '.' or ' '))
                    return Library.Missing;

                path = Path.Join(path, part);
                if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return Library.Missing;
            }

            if (Directory.Exists(path)) return Library.Missing;
            return await File.ReadAllBytesAsync(path, ct);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return Library.Missing;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Library.Unreadable;
        }
    }

    private static bool IsFolder(string path) => !string.IsNullOrWhiteSpace(path) &&
        (File.GetAttributes(Path.TrimEndingDirectorySeparator(path)) & (FileAttributes.Directory | FileAttributes.ReparsePoint))
            == FileAttributes.Directory;
}

/// <summary>The owner's private storage account, container <c>library</c>.</summary>
public sealed class BlobSource(BlobContainerClient container) : ILibrarySource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Signs in as the person who ran <c>az login</c>.</summary>
    public static BlobSource Of(string account) => new(new BlobContainerClient(
        new Uri($"https://{account}.blob.core.windows.net/library"),
        new AzureCliCredential(new AzureCliCredentialOptions { ProcessTimeout = Timeout }),
        new BlobClientOptions { Retry = { MaxRetries = 0, NetworkTimeout = Timeout } }));

    public async Task<Result<IReadOnlyList<LibraryFile>>> ListAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        try
        {
            var files = new List<LibraryFile>();
            await foreach (var page in container.GetBlobsAsync(new GetBlobsOptions(), timeout.Token).AsPages())
            {
                foreach (var blob in page.Values)
                    files.Add(new(blob.Name, blob.Properties.ETag.ToString() ?? ""));

                timeout.CancelAfter(Timeout);
            }

            return Result.Ok<IReadOnlyList<LibraryFile>>(files);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && IsUnreadable(ex))
        {
            return Library.Unreadable;
        }
    }

    public async Task<Result<byte[]>> ReadAsync(string name, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        try
        {
            var blob = await container.GetBlobClient(name).DownloadContentAsync(timeout.Token);
            return blob.Value.Content.ToArray();
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && IsUnreadable(ex))
        {
            return Library.Unreadable;
        }
    }

    private static bool IsUnreadable(Exception ex) =>
        ex is RequestFailedException or AuthenticationFailedException or HttpRequestException or SocketException
            or IOException or TimeoutException or OperationCanceledException ||
        (ex is AggregateException multiple && multiple.InnerExceptions.All(IsUnreadable));
}
