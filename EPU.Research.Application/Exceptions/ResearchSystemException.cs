namespace EPU.Research.Application.Exceptions;

/// <summary>
/// Ngoại lệ gốc của toàn bộ hệ thống (policy.md Mục 7). Tầng UI bắt loại này
/// để hiển thị thông báo thân thiện thay vì để ứng dụng crash (Câu 40 SRS).
/// </summary>
public abstract class ResearchSystemException : Exception
{
    protected ResearchSystemException(string message) : base(message) { }

    protected ResearchSystemException(string message, Exception innerException)
        : base(message, innerException) { }
}
