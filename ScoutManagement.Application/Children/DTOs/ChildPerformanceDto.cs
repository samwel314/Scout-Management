namespace ScoutManagement.Application.Children.DTOs;

public sealed record ChildPerformanceDto(
    int TotalPoints,
    int TotalSessions,
    int AttendedSessions,
    decimal AttendancePercentage,
    int ActivitiesCount
);