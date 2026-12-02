namespace ScoutManagement.Application.Children.DTOs;

public sealed record ChildDetailsDto(
    Guid Id,
    string Name,
    Guid StageId,
    string StageName,
    string Address,
    string SchoolStage,
    DateTime? DateOfBirth,
    string? PersonalPhoneNumber,
    string? GuardianPhoneNumber,
    string? Notes,
    int TotalPoints
);