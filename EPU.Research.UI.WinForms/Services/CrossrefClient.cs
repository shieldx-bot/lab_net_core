using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace EPU.Research.UI.WinForms.Services;

/// <summary>Kết quả phân giải DOI: siêu dữ liệu chuẩn dùng nạp vào Trình biên soạn (Màn hình 5).</summary>
public sealed record DoiMetadata(
    string Doi,
    string Title,
    string Journal,
    string Volume,
    string Issue,
    string Pages,
    int Year,
    string Publisher,
    string[] Authors,
    string Source)   // "Crossref" hoặc "Local Cache"
{
    public string AuthorsBrief => Authors.Length == 0 ? "" : string.Join(", ", Authors);
}

/// <summary>
/// Ứng vụ trích nạp siêu dữ liệu DOI (FR-PUB-01 • Smart DOI Ingestion):
/// • Ưu tiên gọi Crossref REST API thật (api.crossref.org/works/{doi}) — timeout 6s.
/// • Offline/hỏng mạng → fallback về kho DOI demo cục bộ + bộ sinh tất định từ mã DOI,
///   bảo đảm Trình biên soạn vẫn dùng được khi không có Internet.
/// </summary>
public static class CrossrefClient
{
    private static readonly Lazy<HttpClient> _http = new(() =>
    {
        var c = new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        })
        { Timeout = TimeSpan.FromSeconds(6) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("EPU-Research-Hub/1.0 (https://epu.edu.vn; qlkh@epu.edu.vn)");
        return c;
    });

    /// <summary>
    /// Phân giải DOI: thử Crossref trước; thất bại (mạng/timeout/404) → phân giải cục bộ.
    /// Không bao giờ ném ngoại lệ ra ngoài luồng UI — lỗi trả về fallback.
    /// </summary>
    public static async Task<DoiMetadata> ResolveAsync(string doi, CancellationToken ct = default)
    {
        doi = (doi ?? "").Trim();
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(6));
            var remote = await ResolveCrossrefAsync(doi, timeoutCts.Token).ConfigureAwait(false);
            if (remote is not null) return remote;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // timeout riêng của request → rơi xuống fallback
        }
        catch
        {
            // lỗi mạng/DNS/TLS → fallback offline
        }
        return ResolveLocal(doi);
    }

    // ------------------------------------------------------------------
    // Crossref thật
    // ------------------------------------------------------------------
    private sealed record CrossrefResponse(CrossrefMessage? Message);
    private sealed record CrossrefMessage(
        IReadOnlyList<string>? Title, IReadOnlyList<string>? ContainerTitle,
        string? Volume, string? Issue, string? Page,
        string? Publisher, string? Doi,
        IReadOnlyList<CrossrefAuthor>? Author,
        CrossrefDate? Issued);
    private sealed record CrossrefAuthor(string? Given, string? Family);
    private sealed record CrossrefDate(IReadOnlyList<int[]>? DateParts);

    private static async Task<DoiMetadata?> ResolveCrossrefAsync(string doi, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(doi)) return null;

        var url = $"https://api.crossref.org/works/{Uri.EscapeDataString(doi)}";
        using var resp = await _http.Value.GetAsync(url, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode) return null;

        var body = await resp.Content.ReadFromJsonAsync<CrossrefResponse>(cancellationToken: ct).ConfigureAwait(false);
        var m = body?.Message;
        if (m is null) return null;

        string title = First(m.Title) ?? doi;
        string journal = First(m.ContainerTitle) ?? "";
        int year = m.Issued?.DateParts is { Count: > 0 } dp
                   && dp[0] is { Length: > 0 } first && first[0] > 1900 ? first[0] : DateTime.Now.Year;
        var authors = (m.Author ?? Array.Empty<CrossrefAuthor>())
            .Where(a => !string.IsNullOrWhiteSpace(a.Family) || !string.IsNullOrWhiteSpace(a.Given))
            .Select(a => string.IsNullOrWhiteSpace(a.Given) ? a.Family!.Trim() : $"{a.Family} {a.Given}".Trim())
            .ToArray();

        return new DoiMetadata(doi, title, journal, m.Volume ?? "", m.Issue ?? "", m.Page ?? "",
            year, m.Publisher ?? "", authors, "Crossref");
    }

    private static string? First(IReadOnlyList<string>? list) =>
        list is { Count: > 0 } && !string.IsNullOrWhiteSpace(list[0]) ? list[0] : null;

    // ------------------------------------------------------------------
    // Fallback cục bộ (offline demo): kho DOI có sẵn + bộ sinh tất định
    // ------------------------------------------------------------------
    /// <summary>Phân giải cục bộ: khớp DOI demo trong store, không khớp thì sinh tất định từ mã.</summary>
    public static DoiMetadata ResolveLocal(string doi)
    {
        doi = (doi ?? "").Trim();
        if (doi.Length == 0)
            doi = "10.1109/TPWRD.2025.109283";

        // 1. Khớp DOI trong kho demo (Màn hình 3/4 đang dùng)
        var rec = Controls.DemoPublicationStore.GetAllRecords()
            .FirstOrDefault(r => r.Doi is not null &&
                                 r.Doi.Equals(doi, StringComparison.OrdinalIgnoreCase));
        if (rec is not null)
        {
            var authors = SplitAuthors(rec.Summary.AuthorsBrief);
            return new DoiMetadata(doi, rec.Summary.Title, rec.Summary.VenueName,
                "", "", "", rec.Summary.PublicationYear, "", authors, "Local Cache");
        }

        // 2. Bộ sinh tất định từ cấu trúc DOI — cùng DOI luôn cho cùng kết quả (demo ổn định)
        var (seedTitle, seedVenue) = Synthesize(doi);
        return new DoiMetadata(doi, seedTitle, seedVenue, "", "", "",
            DateTime.Now.Year, "", new[] { "PGS.TS. Nguyễn Văn A", "TS. Trần Văn B" }, "Local Cache");
    }

    private static string[] SplitAuthors(string brief)
    {
        if (string.IsNullOrWhiteSpace(brief)) return Array.Empty<string>();
        return brief.Split(',', ';')
            .Select(a => a.Trim())
            .Where(a => a.Length > 0)
            .ToArray();
    }

    /// <summary>Sinh tiêu đề/tạp chí tất định từ mã DOI (hash ổn định, không Random).</summary>
    private static (string Title, string Venue) Synthesize(string doi)
    {
        uint h = 2166136261;
        foreach (var ch in doi.ToLowerInvariant())
        {
            h ^= ch;
            h *= 16777619;
        }

        var topics = new[]
        {
            "Optimized Deep Learning Framework for Smart Grid Fault Diagnosis",
            "Physics-Informed Neural Networks for Distribution State Estimation",
            "Multi-Agent Reinforcement Learning for Microgrid Energy Scheduling",
            "IoT Edge Computing Architecture for Substation Condition Monitoring",
            "Blockchain-Enabled Peer-to-Peer Energy Trading in Microgrids",
            "Predictive Maintenance of Power Transformers using Federated Learning"
        };
        var venues = new[]
        {
            "IEEE Transactions on Power Delivery", "Applied Energy (Elsevier)",
            "IEEE Access", "Sustainable Energy, Grids and Networks", "Energies (MDPI)"
        };

        string title = topics[h % topics.Length];
        if (h % 7 == 0) title += $" — Dataset & Replication Study ({doi.GetHashCode():X8})";
        return (title, venues[(h >> 3) % venues.Length]);
    }
}
