namespace ScoutManagement.Application.Sessions.DTOs;

public sealed record SessionActivityDto(
    Guid Id,
    Guid ChildId,
    string ChildName,
    Guid ActivityId,
    string ActivityName,
    int PointsAwarded,
    DateTime RecordedAt);
