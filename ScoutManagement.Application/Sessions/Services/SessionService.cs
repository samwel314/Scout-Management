using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Sessions.DTOs;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Sessions.Services;

public sealed class SessionService : ISessionService
{
    private readonly IScoutManagementDbContext _context;
    private readonly ILogger<SessionService> _logger;

    public SessionService(
        IScoutManagementDbContext context,
        ILogger<SessionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SessionDto>>> GetAllAsync(
        Guid? stageId = null,
        SessionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Retrieving sessions. StageId: {StageId}, Status: {Status}",
            stageId,
            status);

        var query = _context.Sessions
            .AsNoTracking()
            .AsQueryable();

        if (stageId.HasValue)
        {
            query = query.Where(
                session => session.StageId == stageId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(
                session => session.Status == status.Value);
        }

        var sessions = await query
            .OrderByDescending(session => session.SessionDate)
            .ThenByDescending(session => session.StartedAt)
            .Select(session => new SessionDto(
                session.Id,
                session.StageId,
                session.Stage.Name,
                session.SessionDate,
                session.StartedAt,
                session.CompletedAt,
                session.Status))
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Retrieved {Count} sessions successfully.",
            sessions.Count);

        return Result<IReadOnlyList<SessionDto>>.Success(sessions);
    }

    public async Task<Result<SessionDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Retrieving session. SessionId: {SessionId}",
            id);

        var session = await _context.Sessions
            .AsNoTracking()
            .Where(session => session.Id == id)
            .Select(session => new SessionDto(
                session.Id,
                session.StageId,
                session.Stage.Name,
                session.SessionDate,
                session.StartedAt,
                session.CompletedAt,
                session.Status))
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            _logger.LogWarning(
                "Session was not found. SessionId: {SessionId}",
                id);

            return Result<SessionDto>.Failure(
                ResultError.NotFound,
                "Session was not found.");
        }

        return Result<SessionDto>.Success(session);
    }

    public async Task<Result<Guid>> OpenAsync(
        Guid stageId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Opening session. StageId: {StageId}",
            stageId);

        if (stageId == Guid.Empty)
        {
            return Result<Guid>.Failure(
                ResultError.Validation,
                "A valid sector must be selected.");
        }

        var stageExists = await _context.Stages
            .AnyAsync(
                stage => stage.Id == stageId,
                cancellationToken);

        if (!stageExists)
        {
            _logger.LogWarning(
                "Session opening failed. Stage was not found. StageId: {StageId}",
                stageId);

            return Result<Guid>.Failure(
                ResultError.NotFound,
                "The selected sector was not found.");
        }

        var startedAt = DateTime.Now;
        var sessionDate = DateOnly.FromDateTime(startedAt);

        var hasRunningSession = await _context.Sessions
            .AnyAsync(
                session =>
                    session.StageId == stageId &&
                    session.Status == SessionStatus.Running,
                cancellationToken);

        if (hasRunningSession)
        {
            _logger.LogWarning(
                "Session opening failed. Sector already has a running session. StageId: {StageId}",
                stageId);

            return Result<Guid>.Failure(
                ResultError.Conflict,
                "This sector already has a running session.");
        }

        var hasSessionOnSameDate = await _context.Sessions
            .AnyAsync(
                session =>
                    session.StageId == stageId &&
                    session.SessionDate == sessionDate,
                cancellationToken);

        if (hasSessionOnSameDate)
        {
            _logger.LogWarning(
                "Session opening failed. A session already exists for this sector and date. StageId: {StageId}, Date: {SessionDate}",
                stageId,
                sessionDate);

            return Result<Guid>.Failure(
                ResultError.Conflict,
                "A session already exists for this sector on this date.");
        }

        var newSession = new Session(stageId, startedAt);

        await _context.Sessions.AddAsync(
            newSession,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Session opened successfully. SessionId: {SessionId}, StageId: {StageId}",
            newSession.Id,
            stageId);

        return Result<Guid>.Success(newSession.Id);
    }

    public async Task<Result> CompleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Completing session. SessionId: {SessionId}",
            id);

        var session = await _context.Sessions
            .FirstOrDefaultAsync(
                session => session.Id == id,
                cancellationToken);

        if (session is null)
        {
            _logger.LogWarning(
                "Session completion failed. Session was not found. SessionId: {SessionId}",
                id);

            return Result.Failure(
                ResultError.NotFound,
                "Session was not found.");
        }

        if (session.Status == SessionStatus.Completed)
        {
            return Result.Failure(
                ResultError.Conflict,
                "This session has already been completed.");
        }

        try
        {
            session.Complete(DateTime.Now);
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(
                exception,
                "Session completion failed due to business rules. SessionId: {SessionId}",
                id);

            return Result.Failure(
                ResultError.Conflict,
                exception.Message);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Session completed successfully. SessionId: {SessionId}",
            id);

        return Result.Success();
    }
}
