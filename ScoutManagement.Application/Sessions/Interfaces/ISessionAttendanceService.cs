using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Sessions.DTOs;

namespace ScoutManagement.Application.Sessions.Interfaces;

public interface ISessionAttendanceService
{
    Task<Result<IReadOnlyList<SessionAttendanceDto>>> GetSessionRosterAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    Task<Result<SessionAttendanceDto>> SetAttendanceAsync(
        Guid sessionId,
        Guid childId,
        bool isPresent,
        CancellationToken cancellationToken = default);
}