namespace EPU.Research.Application.Exceptions;

/// <summary>Cấu hình thuật toán MCDA không hợp lệ (FR-RANK-01: tổng trọng số phải bằng 1.0).</summary>
public sealed class AlgorithmConfigurationException : ResearchSystemException
{
    public AlgorithmConfigurationException(string message) : base(message) { }

    public AlgorithmConfigurationException(string message, Exception innerException)
        : base(message, innerException) { }
}
