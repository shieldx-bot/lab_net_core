namespace EPU.Research.Domain.Entities;

/// <summary>
/// Kết quả tính điểm đóng góp nghiên cứu của một người dùng — Mục 6.1 bảng score_results SRS.
/// 5 điểm thành phần tương ứng 5 tiêu chí MCDA (Mục 5 SRS):
/// quantity (α), quality (β), citation (γ), role (δ), recency (ε).
/// Thang điểm 0..100 cho từng thành phần và tổng điểm.
/// </summary>
public class ScoreResult
{
    /// <summary>PK — định danh kết quả (UUID).</summary>
    public Guid ResultId { get; set; } = Guid.NewGuid();

    /// <summary>FK users — người được tính điểm.</summary>
    public Guid UserId { get; set; }

    /// <summary>FK algorithm_configs — phiên bản cấu hình thuật toán đã dùng để tính.</summary>
    public int ConfigId { get; set; }

    /// <summary>Tổng điểm = Σ wᵢ × scoreᵢ (wᵢ là trọng số, tổng wᵢ = 1.0).</summary>
    public decimal TotalScore { get; set; }

    /// <summary>Điểm số lượng ấn phẩm (α).</summary>
    public decimal ScoreQuantity { get; set; }

    /// <summary>Điểm chất lượng ấn phẩm (β).</summary>
    public decimal ScoreQuality { get; set; }

    /// <summary>Điểm trích dẫn (γ).</summary>
    public decimal ScoreCitation { get; set; }

    /// <summary>Điểm vai trò tác giả (δ).</summary>
    public decimal ScoreRole { get; set; }

    /// <summary>Điểm tính gần đây của ấn phẩm (ε).</summary>
    public decimal ScoreRecency { get; set; }

    /// <summary>Thời điểm tính (timestamp để phục vụ biểu đồ xu hướng — FR-RANK-04).</summary>
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}
