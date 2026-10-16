using System.Net;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace EPU.Research.Tests.Services;

/// <summary>Test tích hợp Crossref/OpenAlex với HttpClient giả lập — Mục 8.1/8.2 SRS.</summary>
public class IntegrationClientTests
{
    /// <summary>HttpMessageHandler giả lập trả về phản hồi cấu hình sẵn — không gọi mạng thật.</summary>
    private sealed class FakeHandler(HttpStatusCode statusCode, string payload, bool throwOnSend = false) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (throwOnSend)
            {
                throw new HttpRequestException("Mạng bị ngắt");
            }

            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    [Fact]
    public async Task Crossref_Do404_ThrowsFriendlyInvalidDoiMessage()
    {
        // Mục 8.1: DOI không tồn tại (404) → thông báo "DOI không hợp lệ"
        var client = new CrossrefClient(
            new HttpClient(new FakeHandler(HttpStatusCode.NotFound, "{}")),
            NullLogger<CrossrefClient>.Instance);

        var exception = await Assert.ThrowsAsync<ExternalServiceException>(
            () => client.FetchByDoiAsync("10.9999/missing"));

        Assert.Contains("DOI không hợp lệ", exception.Message);
    }

    [Fact]
    public async Task Crossref_NetworkFailure_ThrowsFriendlyUnreachableMessage()
    {
        // Mục 8.1: API timeout/lỗi mạng → "Không thể kết nối đến Crossref"
        var client = new CrossrefClient(
            new HttpClient(new FakeHandler(HttpStatusCode.OK, "{}", throwOnSend: true)),
            NullLogger<CrossrefClient>.Instance);

        var exception = await Assert.ThrowsAsync<ExternalServiceException>(
            () => client.FetchByDoiAsync("10.1000/ok"));

        Assert.Contains("Không thể kết nối đến Crossref", exception.Message);
    }

    [Fact]
    public async Task Crossref_SuccessResponse_ParsesMetadata()
    {
        const string payload = """
            {
              "status": "ok",
              "message": {
                "title": ["Machine Learning for Smart Grids"],
                "container-title": ["IEEE Transactions"],
                "published": { "date-parts": [[2024, 6, 15]] },
                "volume": "12",
                "issue": "3",
                "page": "100-110",
                "DOI": "10.1000/parsed.1",
                "author": [
                  { "given": "Van A", "family": "Nguyen" },
                  { "given": "Thi B", "family": "Tran" }
                ]
              }
            }
            """;

        var client = new CrossrefClient(
            new HttpClient(new FakeHandler(HttpStatusCode.OK, payload)),
            NullLogger<CrossrefClient>.Instance);

        var metadata = await client.FetchByDoiAsync("10.1000/parsed.1");

        Assert.Equal("Machine Learning for Smart Grids", metadata.Title);
        Assert.Equal("IEEE Transactions", metadata.VenueName);
        Assert.Equal(2024, metadata.PublicationYear);
        Assert.Equal("12", metadata.Volume);
        Assert.Equal("100-110", metadata.Pages);
        Assert.Equal(2, metadata.Authors.Count);
        Assert.Equal("Van A Nguyen", metadata.Authors[0]);
    }

    [Fact]
    public async Task OpenAlex_Failure_ReturnsNull_KeepsOldData()
    {
        // Mục 8.2: API không phản hồi → giữ dữ liệu cũ (trả NULL), không ném exception
        var client = new OpenAlexClient(
            new HttpClient(new FakeHandler(HttpStatusCode.OK, "{}", throwOnSend: true)),
            NullLogger<OpenAlexClient>.Instance);

        var result = await client.TryGetCitationCountAsync("10.1000/old");

        Assert.Null(result);
    }

    [Fact]
    public async Task OpenAlex_Success_ParsesCitationCount()
    {
        const string payload = """
            { "results": [ { "id": "W1", "cited_by_count": 42 } ] }
            """;

        var client = new OpenAlexClient(
            new HttpClient(new FakeHandler(HttpStatusCode.OK, payload)),
            NullLogger<OpenAlexClient>.Instance);

        var result = await client.TryGetCitationCountAsync("10.1000/ok");

        Assert.Equal(42, result);
    }

    [Fact]
    public async Task OpenAlex_EmptyResults_ReturnsNull()
    {
        const string payload = """{ "results": [] }""";

        var client = new OpenAlexClient(
            new HttpClient(new FakeHandler(HttpStatusCode.OK, payload)),
            NullLogger<OpenAlexClient>.Instance);

        var result = await client.TryGetCitationCountAsync("10.1000/none");

        Assert.Null(result);
    }
}
