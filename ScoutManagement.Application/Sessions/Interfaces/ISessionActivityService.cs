using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Sessions.DTOs;

namespace ScoutManagement.Application.Sessions.Interfaces;

public interface ISessionActivityService
{
    Task<Result<IReadOnlyList<SessionActivityDto>>> GetBySessionAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    Task<Result<SessionActivityDto>> RecordAsync(
        Guid sessionId,
        Guid childId,
        Guid activityId,
        CancellationToken cancellationToken = default);

    Task<Result> RemoveAsync(
        Guid sessionId,
        Guid recordId,
        CancellationToken cancellationToken = default);
}
