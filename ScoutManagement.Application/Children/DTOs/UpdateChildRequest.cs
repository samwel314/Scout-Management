using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Children.DTOs;

public sealed record UpdateChildRequest(
    string Name,
    Guid StageId,
    string Address,
    SchoolStage SchoolStage,
    DateTime? DateOfBirth,
    string? PersonalPhoneNumber,
    string? GuardianPhoneNumber,
    string? Notes
);