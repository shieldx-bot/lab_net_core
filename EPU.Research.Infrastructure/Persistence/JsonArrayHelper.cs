using System.Text.Json;
using EPU.Research.Infrastructure.Exceptions;

namespace EPU.Research.Infrastructure.Persistence;

/// <summary>
/// Chuyển đổi mảng chuỗi (string[]) ↔ chuỗi JSON lưu trong CSDL.
/// </summary>
/// <remarks>
/// SRS Mục 6.1 dùng kiểu TEXT[] (mảng gốc PostgreSQL). Trên SQL Server không có kiểu mảng,
/// quy ước mapping: TEXT[] → NVARCHAR(MAX) chứa mảng JSON, ví dụ ["AI","NLP"].
/// Chỉ dùng cho các cột: keywords, research_fields, credit_roles.
/// </remarks>
public static class JsonArrayHelper
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        // Chuỗi tiếng Việt giữ nguyên dấu, viết gọn để tiết kiệm lưu lượng
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    /// <summary>Serialize mảng chuỗi thành JSON, mảng rỗng/NULL → NULL trong CSDL.</summary>
    public static string? ToDbJson(string[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(values, SerializerOptions);
    }

    /// <summary>Deserialize chuỗi JSON từ CSDL thành mảng chuỗi; NULL/hỏng → NULL (không làm vỡ luồng đọc dữ liệu).</summary>
    public static string[]? FromDbJson(string? dbJson)
    {
        if (string.IsNullOrWhiteSpace(dbJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(dbJson, SerializerOptions);
        }
        catch (JsonException ex)
        {
            // Dữ liệu hỏng không được làm sập truy vấn đọc — trả NULL và để tầng trên quyết định (policy.md Mục 7)
            throw new DataMappingException("Cột JSON trong CSDL không đúng định dạng mảng JSON.", ex);
        }
    }
}
