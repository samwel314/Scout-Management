using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Sessions.DTOs;
using ScoutManagement.Domain.Entities;

public interface ISessionService
{
    Task<Result<IReadOnlyList<SessionDto>>> GetAllAsync(
        Guid? stageId = null,
        SessionStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<Result<SessionDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> OpenAsync(
        Guid stageId,
        CancellationToken cancellationToken = default);

    Task<Result> CompleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}