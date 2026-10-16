namespace EPU.Research.Domain.Exceptions;

/// <summary>
/// Ném khi một hành vi nghiệp vụ vi phạm state machine của thực thể
/// (ví dụ: phê duyệt một ấn phẩm đã Published — FR-PUB-02).
/// Ngoại lệ đặt tại Domain vì đây là "bất biến miền" (domain invariant) của thực thể,
/// không phụ thuộc tầng nào khác (policy.md Mục 5: state machine tường minh).
/// </summary>
public sealed class InvalidStateTransitionException : Exception
{
    /// <summary>Tên trạng thái hiện tại đang bị cấm chuyển tiếp.</summary>
    public string CurrentState { get; }

    public InvalidStateTransitionException(string currentState)
        : base($"Không thể chuyển trạng thái từ '{currentState}' — hành động không hợp lệ theo quy trình nghiệp vụ.")
    {
        CurrentState = currentState;
    }
}
