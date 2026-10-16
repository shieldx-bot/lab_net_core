namespace EPU.Research.Domain.Entities;

/// <summary>
/// Cấu hình thuật toán đánh giá (MCDA) — Mục 6.1 bảng algorithm_configs SRS.
/// Params lưu dạng JSON (map từ JSONB của SRS): trọng số α β γ δ ε,
/// bảng hệ số chất lượng, cửa sổ thời gian... (FR-RANK-01).
/// </summary>
public class AlgorithmConfig
{
    /// <summary>PK — IDENTITY tự tăng trong CSDL.</summary>
    public int ConfigId { get; set; }

    /// <summary>Ký hiệu phiên bản cấu hình (ví dụ "v1.0").</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>Chuỗi JSON chứa toàn bộ tham số thuật toán (schema xem AlgorithmParamsDto).</summary>
    public string ParamsJson { get; set; } = string.Empty;

    /// <summary>Cấu hình đang áp dụng (tại mỗi thời điểm chỉ có 1 bản ghi active).</summary>
    public bool IsActive { get; set; }

    /// <summary>Thời điểm tạo.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
