using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Client tích hợp OpenAlex — FR-INT-02 / Mục 8.2 SRS (cập nhật số trích dẫn hàng tuần).</summary>
public interface IOpenAlexClient
{
    /// <summary>
    /// Lấy số trích dẫn theo DOI. API lỗi/không phản hồi → trả NULL (giữ dữ liệu cũ,
    /// ghi log Warning, không crash luồng tính điểm — đúng Mục 8.2).
    /// </summary>
    Task<int?> TryGetCitationCountAsync(string doi, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực HTTP thật của IOpenAlexClient (endpoint api.openalex.org).</summary>
public sealed class OpenAlexClient : IOpenAlexClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAlexClient> _logger;

    public OpenAlexClient(HttpClient httpClient, ILogger<OpenAlexClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int?> TryGetCitationCountAsync(string doi, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"https://api.openalex.org/works?filter=doi:{Uri.EscapeDataString(doi)}";
            await using var stream = await _httpClient.GetStreamAsync(url, cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var results = document.RootElement.GetProperty("results");
            if (results.ValueKind != JsonValueKind.Array || results.GetArrayLength() == 0)
            {
                _logger.LogInformation("OpenAlex không có dữ liệu cho DOI {Doi} — giữ nguyên số trích dẫn cũ.", doi);
                return null;
            }

            var citedBy = results[0].GetProperty("cited_by_count").GetInt32();
            _logger.LogInformation("OpenAlex trả về {Citations} trích dẫn cho DOI {Doi}.", citedBy, doi);
            return citedBy;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            // Mục 8.2: API không phản hồi → giữ nguyên dữ liệu cũ, log warning, KHÔNG ném lỗi lên luồng tính điểm
            _logger.LogWarning(ex, "OpenAlex không phản hồi cho DOI {Doi} — giữ dữ liệu cũ (Mục 8.2 SRS).", doi);
            return null;
        }
    }
}
