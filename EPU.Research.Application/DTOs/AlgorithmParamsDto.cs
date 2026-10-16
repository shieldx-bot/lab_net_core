using System.Text.Json.Serialization;

namespace EPU.Research.Application.DTOs;

/// <summary>
/// Bộ tham số thuật toán đánh giá MCDA (Mục 5 SRS — dạng cấu hình được, FR-RANK-01).
/// Tổng trọng số (α + β + γ + δ + ε) bắt buộc bằng 1.0.
/// Thuộc tính JSON viết thường để khớp chuỗi params lưu trong bảng algorithm_configs.
/// </summary>
public sealed record AlgorithmParamsDto
{
    // ===== Trọng số 5 tiêu chí MCDA (tổng phải = 1.0) =====
    [JsonPropertyName("weights")]
    public McdaWeightsDto Weights { get; init; } = new();

    /// <summary>Bảng hệ số chất lượng theo xếp hạng tạp chí (0..100).</summary>
    [JsonPropertyName("qualityMapQuartile")]
    public QuartileQualityMapDto QualityMapQuartile { get; init; } = new();

    /// <summary>Bảng hệ số chất lượng theo loại ấn phẩm khi không có quartile (0..100).</summary>
    [JsonPropertyName("qualityMapPubType")]
    public Dictionary<string, decimal> QualityMapPubType { get; init; } = new()
    {
        ["journal_article"] = 10m,
        ["conference_paper"] = 20m,
        ["book"] = 60m,
        ["book_chapter"] = 40m,
        ["thesis"] = 50m,
        ["technical_report"] = 30m
    };

    /// <summary>Điểm mỗi ấn phẩm đóng góp vào tiêu chí số lượng (điểm/ấn phẩm).</summary>
    [JsonPropertyName("quantityScorePerPublication")]
    public decimal QuantityScorePerPublication { get; init; } = 10m;

    /// <summary>Điểm mỗi lượt trích dẫn đóng góp vào tiêu chí trích dẫn (điểm/trích dẫn).</summary>
    [JsonPropertyName("citationScorePerCitation")]
    public decimal CitationScorePerCitation { get; init; } = 2m;

    [JsonPropertyName("roleScoreFirstAuthor")]
    public decimal RoleScoreFirstAuthor { get; init; } = 100m;

    [JsonPropertyName("roleScoreSecondAuthor")]
    public decimal RoleScoreSecondAuthor { get; init; } = 70m;

    [JsonPropertyName("roleScoreOtherAuthor")]
    public decimal RoleScoreOtherAuthor { get; init; } = 50m;

    [JsonPropertyName("roleScoreCorrespondingBonus")]
    public decimal RoleScoreCorrespondingBonus { get; init; } = 10m;

    /// <summary>Cửa sổ thời gian tính "gần đây" (năm) — FR-RANK-01.</summary>
    [JsonPropertyName("recencyWindowYears")]
    public int RecencyWindowYears { get; init; } = 5;

    /// <summary>Cấu hình mặc định khi seed CSDL (trọng số đều 0.2 — lựa chọn của nhóm).</summary>
    public static AlgorithmParamsDto Default { get; } = new();
}

/// <summary>
/// Trọng số 5 tiêu chí MCDA (Mục 5 SRS). Mỗi trọng số đại diện một tiêu chí
/// và tổng phải bằng 1.0 (policy.md Mục 4 bắt buộc ghi chú rõ cho từng trọng số).
/// </summary>
public sealed record McdaWeightsDto
{
    /// <summary>α — trọng số tiêu chí SỐ LƯỢNG ấn phẩm.</summary>
    [JsonPropertyName("alpha")]
    public decimal Alpha { get; init; } = 0.2m;

    /// <summary>β — trọng số tiêu chí CHẤT LƯỢNG ấn phẩm (quartile/loại).</summary>
    [JsonPropertyName("beta")]
    public decimal Beta { get; init; } = 0.2m;

    /// <summary>γ — trọng số tiêu chí TRÍCH DẪN.</summary>
    [JsonPropertyName("gamma")]
    public decimal Gamma { get; init; } = 0.2m;

    /// <summary>δ — trọng số tiêu chí VAI TRÒ tác giả.</summary>
    [JsonPropertyName("delta")]
    public decimal Delta { get; init; } = 0.2m;

    /// <summary>ε — trọng số tiêu chí TÍNH GẦN ĐÂY của ấn phẩm.</summary>
    [JsonPropertyName("epsilon")]
    public decimal Epsilon { get; init; } = 0.2m;

    /// <summary>Tổng trọng số (phải bằng 1.0 — FR-RANK-01).</summary>
    [JsonIgnore]
    public decimal Sum => Alpha + Beta + Gamma + Delta + Epsilon;
}

/// <summary>Hệ số chất lượng theo quartile (0..100) — Q1 cao nhất.</summary>
public sealed record QuartileQualityMapDto
{
    [JsonPropertyName("Q1")] public decimal Q1 { get; init; } = 100m;
    [JsonPropertyName("Q2")] public decimal Q2 { get; init; } = 75m;
    [JsonPropertyName("Q3")] public decimal Q3 { get; init; } = 50m;
    [JsonPropertyName("Q4")] public decimal Q4 { get; init; } = 25m;
    [JsonPropertyName("NA")] public decimal NA { get; init; } = 10m;

    /// <summary>Lấy hệ số theo quartile (NULL → coi như NA).</summary>
    public decimal ValueOf(Domain.Enums.VenueQuartile? quartile) => quartile switch
    {
        Domain.Enums.VenueQuartile.Q1 => Q1,
        Domain.Enums.VenueQuartile.Q2 => Q2,
        Domain.Enums.VenueQuartile.Q3 => Q3,
        Domain.Enums.VenueQuartile.Q4 => Q4,
        _ => NA
    };
}
