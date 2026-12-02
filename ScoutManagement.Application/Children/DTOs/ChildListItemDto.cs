namespace ScoutManagement.Application.Children.DTOs;

public sealed record ChildListItemDto(
    Guid Id,
    string Name,
    string SchoolStage,
    int TotalPoints
);
