namespace EPU.Research.Infrastructure.Exceptions;

/// <summary>
/// Ngoại lệ gốc của tầng Data (DAL) — Mục 4.5/Câu 40 SRS: DAL bắt lỗi CSDL
/// (SqlException...), đóng gói thành DataAccessException rồi ném lên BLL,
/// giữ nguyên inner exception để bảo toàn stack trace (Câu 9: throw; thay vì throw ex).
/// </summary>
public class DataAccessException : Exception
{
    public DataAccessException(string message) : base(message) { }

    public DataAccessException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>Ném khi dữ liệu đọc từ CSDL vi phạm mapping (enum lạ, JSON hỏng...).</summary>
public sealed class DataMappingException : DataAccessException
{
    public DataMappingException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>Ném khi bản ghi cần thiết không tồn tại trong CSDL.</summary>
public sealed class RecordNotFoundException : DataAccessException
{
    public RecordNotFoundException(string message) : base(message) { }
}
