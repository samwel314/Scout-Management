using ScoutManagement.Application.Children.DTOs;
using ScoutManagement.Application.Common;
using ScoutManagement.Application.Common.Results;

namespace ScoutManagement.Application.Children.Interfaces;

public interface IChildService
{
    // Children List
    public  Task<Result<IReadOnlyList<ChildListItemDto>>> GetByStageAsync(
      Guid stageId,
      string? search = null,
      CancellationToken cancellationToken = default);

    // Child Profile
    Task<Result<ChildDetailsDto>> GetDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    // Child Performance
    Task<ChildPerformanceDto?> GetPerformanceAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    // Child Session History
    Task<IReadOnlyList<ChildSessionHistoryDto>> GetSessionHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    // Child Points History
    Task<IReadOnlyList<ChildPointHistoryDto>> GetPointHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    // Create & Update
    Task<Result<ChildDetailsDto>> CreateAsync(
        CreateChildRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ChildDetailsDto>> UpdateAsync(
        Guid id,
        UpdateChildRequest request,
        CancellationToken cancellationToken = default);
}