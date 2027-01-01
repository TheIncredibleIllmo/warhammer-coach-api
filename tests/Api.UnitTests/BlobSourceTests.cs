using System.Net;
using System.Text;
using Api.Common;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Xunit;

namespace Api.UnitTests;

/// <summary>The storage as the app sees it, with a stand-in for the network. Nothing leaves the computer.</summary>
public sealed class BlobSourceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Network(Func<Uri, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<Uri> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Asked.Add(request.RequestUri!);
            return Task.FromResult(answer(request.RequestUri!));
        }
    }

    private static BlobSource Source(Network network) => new(new BlobContainerClient(
        new Uri("https://teashop.example/library"),
        new BlobClientOptions { Transport = new HttpClientTransport(new HttpClient(network)), Retry = { MaxRetries = 0 } }));

    private static HttpResponseMessage Page(string name, string version, string next) => new(HttpStatusCode.OK)
    {
        Content = new StringContent($"""
            <?xml version="1.0" encoding="utf-8"?>
            <EnumerationResults ServiceEndpoint="https://teashop.example/" ContainerName="library"><Blobs><Blob><Name>{name}</Name>
            <Properties><Etag>{version}</Etag><BlobType>BlockBlob</BlobType></Properties></Blob></Blobs><NextMarker>{next}</NextMarker></EnumerationResults>
            """, Encoding.UTF8, "application/xml"),
    };

    [Fact]
    public async Task Lists_every_page_with_the_version_of_each_file()
    {
        var network = new Network(uri => uri.Query.Contains("marker=more")
            ? Page("tea/black.md", "0x2", "")
            : Page("tea/green.md", "0x1", "more"));
        var files = (await Source(network).ListAsync(Ct)).Must();
        Assert.Equal([("tea/green.md", "0x1"), ("tea/black.md", "0x2")], files.Select(f => (f.Name, f.Version)));
        Assert.All(network.Asked, uri => Assert.Equal("/library", uri.AbsolutePath));
    }

    [Fact]
    public async Task Reads_one_file()
    {
        var network = new Network(_ => new(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent("Tea"u8.ToArray()),
            Headers = { { "x-ms-blob-type", "BlockBlob" } },
        });
        Assert.Equal("Tea"u8.ToArray(), (await Source(network).ReadAsync("tea/green leaf.md", Ct)).Must());
        Assert.Equal("/library/tea/green%20leaf.md", Uri.UnescapeDataString(Assert.Single(network.Asked).AbsolutePath).Replace(" ", "%20"));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task A_refusal_is_an_error_and_not_an_exception(HttpStatusCode status)
    {
        var source = Source(new Network(_ => new(status)));
        Assert.Equal(ErrorKind.Unreadable, (await source.ListAsync(Ct)).MustFail().Kind);
        Assert.Equal(ErrorKind.Unreadable, (await source.ReadAsync("tea/green.md", Ct)).MustFail().Kind);
    }

    [Fact]
    public async Task No_network_is_an_error_and_not_an_exception()
    {
        var source = Source(new Network(_ => throw new HttpRequestException("No such host is known.")));
        Assert.Equal(ErrorKind.Unreadable, (await source.ListAsync(Ct)).MustFail().Kind);
        Assert.Equal(ErrorKind.Unreadable, (await source.ReadAsync("tea/green.md", Ct)).MustFail().Kind);
    }
}
