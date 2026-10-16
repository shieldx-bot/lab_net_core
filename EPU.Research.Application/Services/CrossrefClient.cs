using System.Text.Json;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Client tích hợp Crossref — FR-PUB-07 / FR-INT-01 / Mục 8.1 SRS.</summary>
public interface ICrossrefClient
{
    /// <summary>
    /// Lấy metadata ấn phẩm theo DOI. Lỗi 404 → "DOI không hợp lệ";
    /// timeout 5 giây / lỗi mạng → "Không thể kết nối đến Crossref" (Mục 8.1).
    /// </summary>
    Task<ExternalMetadataDto> FetchByDoiAsync(string doi, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực HTTP thật của ICrossrefClient (endpoint api.crossref.org).</summary>
public sealed class CrossrefClient : ICrossrefClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CrossrefClient> _logger;

    /// <summary>Timeout 5 giây đúng Mục 8.1 SRS.</summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

    public CrossrefClient(HttpClient httpClient, ILogger<CrossrefClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ExternalMetadataDto> FetchByDoiAsync(string doi, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.crossref.org/works/{Uri.EscapeDataString(doi)}");
        request.Headers.Add("User-Agent", "EPU.Research.Desktop/1.0 (mailto:contact@epu.edu.vn)");

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Mục 8.1: API timeout (5 giây) → thông báo "Không thể kết nối đến Crossref"
            _logger.LogWarning(ex, "Không kết nối được Crossref cho DOI {Doi}.", doi);
            throw ExternalServiceException.CrossrefUnreachable(ex);
        }

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // Mục 8.1: DOI không tồn tại (404) → thông báo "DOI không hợp lệ"
            throw ExternalServiceException.InvalidDoi();
        }
        if (!response.IsSuccessStatusCode)
        {
            throw ExternalServiceException.CrossrefUnreachable(
                new HttpRequestException($"Crossref trả về mã trạng thái {(int)response.StatusCode}."));
        }

        // Parse JSON trả về: message.title[], message."container-title"[], message.published... 
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var message = document.RootElement.GetProperty("message");

        var title = message.TryGetProperty("title", out var titleArray) &&
                    titleArray.ValueKind == JsonValueKind.Array &&
                    titleArray.GetArrayLength() > 0
            ? titleArray[0].GetString()
            : null;

        var venue = message.TryGetProperty("container-title", out var venueArray) &&
                    venueArray.ValueKind == JsonValueKind.Array &&
                    venueArray.GetArrayLength() > 0
            ? venueArray[0].GetString()
            : null;

        int? year = null;
        if (message.TryGetProperty("published", out var published) &&
            published.TryGetProperty("date-parts", out var dateParts) &&
            dateParts.ValueKind == JsonValueKind.Array &&
            dateParts.GetArrayLength() > 0 &&
            dateParts[0].ValueKind == JsonValueKind.Array &&
            dateParts[0].GetArrayLength() > 0)
        {
            year = dateParts[0][0].GetInt32();
        }

        var authors = new List<string>();
        if (message.TryGetProperty("author", out var authorArray) && authorArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var author in authorArray.EnumerateArray())
            {
                var given = author.TryGetProperty("given", out var g) ? g.GetString() : null;
                var family = author.TryGetProperty("family", out var f) ? f.GetString() : null;
                var fullName = string.Join(' ', new[] { given, family }.Where(s => !string.IsNullOrWhiteSpace(s)));
                if (!string.IsNullOrWhiteSpace(fullName))
                {
                    authors.Add(fullName);
                }
            }
        }

        _logger.LogInformation("Lấy metadata từ Crossref thành công cho DOI {Doi}: '{Title}'.", doi, title);
        return new ExternalMetadataDto(
            Title: title ?? doi,
            VenueName: venue,
            PublicationYear: year,
            Volume: message.TryGetProperty("volume", out var volume) ? volume.GetString() : null,
            Issue: message.TryGetProperty("issue", out var issue) ? issue.GetString() : null,
            Pages: message.TryGetProperty("page", out var pages) ? pages.GetString() : null,
            Doi: message.TryGetProperty("DOI", out var messageDoi) ? messageDoi.GetString() : doi,
            Issn: null,
            Authors: authors);
    }
}
