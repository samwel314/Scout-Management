namespace ScoutManagement.Application.Children.DTOs;

public sealed record ChildSessionHistoryDto(
    Guid SessionId,
    string SessionName,
    DateTime SessionDate,
    bool IsPresent,
    int AttendancePoints,
    int TotalPoints
);