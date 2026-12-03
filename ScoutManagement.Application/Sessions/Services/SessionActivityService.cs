using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Sessions.DTOs;
using ScoutManagement.Application.Sessions.Interfaces;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Sessions.Services;

public sealed class SessionActivityService : ISessionActivityService
{
    private readonly IScoutManagementDbContext _context;
    private readonly ILogger<SessionActivityService> _logger;

    public SessionActivityService(
        IScoutManagementDbContext context,
        ILogger<SessionActivityService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SessionActivityDto>>> GetBySessionAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        if (sessionId == Guid.Empty)
        {
            return Result<IReadOnlyList<SessionActivityDto>>.Failure(
                ResultError.Validation,
                "A valid session ID is required.");
        }

        var sessionExists = await _context.Sessions
            .AnyAsync(session => session.Id == sessionId, cancellationToken);

        if (!sessionExists)
        {
            return Result<IReadOnlyList<SessionActivityDto>>.Failure(
                ResultError.NotFound,
                "Session was not found.");
        }

        var records = await _context.ChildActivities
            .AsNoTracking()
            .Where(record => record.SessionId == sessionId)
            .OrderByDescending(record => record.RecordedAt)
            .Select(record => new SessionActivityDto(
                record.Id,
                record.ChildId,
                record.Child.Name,
                record.ActivityId,
                record.Activity.Name,
                record.PointsAwarded,
                record.RecordedAt))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<SessionActivityDto>>.Success(records);
    }

    public async Task<Result<SessionActivityDto>> RecordAsync(
        Guid sessionId,
        Guid childId,
        Guid activityId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Recording activity for child. SessionId: {SessionId}, ChildId: {ChildId}, ActivityId: {ActivityId}",
            sessionId,
            childId,
            activityId);

        if (sessionId == Guid.Empty || childId == Guid.Empty || activityId == Guid.Empty)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.Validation,
                "A valid session, child, and activity are required.");
        }

        var session = await _context.Sessions
            .AsNoTracking()
            .Where(item => item.Id == sessionId)
            .Select(item => new { item.Id, item.StageId, item.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.NotFound,
                "Session was not found.");
        }

        if (session.Status != SessionStatus.Running)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.Conflict,
                "Activities cannot be recorded for a completed session.");
        }

        var child = await _context.Children
            .AsNoTracking()
            .Where(item => item.Id == childId)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.StageId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (child is null)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.NotFound,
                "Child was not found.");
        }

        if (child.StageId != session.StageId)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.Validation,
                "The child does not belong to this session's sector.");
        }

        var isPresent = await _context.Attendances
            .AnyAsync(
                attendance => attendance.SessionId == sessionId &&
                              attendance.ChildId == childId,
                cancellationToken);

        if (!isPresent)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.Conflict,
                "The child must be marked present before recording an activity.");
        }

        var activity = await _context.Activities
            .AsNoTracking()
            .Where(item => item.Id == activityId)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Points,
                item.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (activity is null)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.NotFound,
                "Activity was not found.");
        }

        if (!activity.IsActive)
        {
            return Result<SessionActivityDto>.Failure(
                ResultError.Conflict,
                "This activity is inactive and cannot be recorded.");
        }

        var recordedAt = DateTime.Now;
        var record = new ChildActivity(
            sessionId,
            childId,
            activityId,
            activity.Points,
            recordedAt);

        await _context.ChildActivities.AddAsync(record, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Activity recorded successfully. ChildActivityId: {ChildActivityId}",
            record.Id);

        return Result<SessionActivityDto>.Success(
            new SessionActivityDto(
                record.Id,
                child.Id,
                child.Name,
                activity.Id,
                activity.Name,
                record.PointsAwarded,
                record.RecordedAt));
    }
    public async Task<Result> RemoveAsync(
        Guid sessionId,
        Guid recordId,
        CancellationToken cancellationToken = default)
    {
        if (sessionId == Guid.Empty || recordId == Guid.Empty)
        {
            return Result.Failure(
                ResultError.Validation,
                "A valid session and activity record are required.");
        }

        var session = await _context.Sessions
            .AsNoTracking()
            .Where(item => item.Id == sessionId)
            .Select(item => new { item.Id, item.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result.Failure(ResultError.NotFound, "Session was not found.");
        }

        if (session.Status != SessionStatus.Running)
        {
            return Result.Failure(
                ResultError.Conflict,
                "Activities cannot be changed for a completed session.");
        }

        var record = await _context.ChildActivities
            .FirstOrDefaultAsync(
                item => item.Id == recordId && item.SessionId == sessionId,
                cancellationToken);

        if (record is null)
        {
            return Result.Failure(
                ResultError.NotFound,
                "The recorded activity was not found.");
        }

        _context.ChildActivities.Remove(record);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Session activity removed. SessionId: {SessionId}, RecordId: {RecordId}",
            sessionId,
            recordId);

        return Result.Success();
    }

}
