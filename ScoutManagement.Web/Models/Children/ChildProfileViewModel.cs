using ScoutManagement.Application.Children.DTOs;

namespace ScoutManagement.Web.Models.Children;

public sealed record ChildProfileViewModel(
    ChildDetailsDto Child,
    ChildPerformanceDto Performance,
    IReadOnlyList<ChildSessionHistoryDto> SessionHistory,
    IReadOnlyList<ChildPointHistoryDto> PointHistory);
