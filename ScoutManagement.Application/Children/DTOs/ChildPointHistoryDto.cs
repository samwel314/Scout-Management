namespace ScoutManagement.Application.Children.DTOs;

public sealed record ChildPointHistoryDto(
    Guid Id,
    DateTime CreatedAt,
    string SessionName,
    bool IsAttendance,
    string? ActivityName,
    int Points,
    string? LeaderName);
