using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Children.DTOs;
using ScoutManagement.Application.Children.Interfaces;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Children.Services;

public sealed class ChildService : IChildService
{
    private readonly IScoutManagementDbContext _context;
    private readonly ILogger<ChildService> _logger;

    public ChildService(
        IScoutManagementDbContext context,
        ILogger<ChildService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<ChildDetailsDto>> GetDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving child details. ChildId: {ChildId}", id);

        var child = await _context.Children
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.StageId,
                StageName = item.Stage.Name,
                item.Address,
                item.SchoolStage,
                item.DateOfBirth,
                item.PersonalPhoneNumber,
                item.GuardianPhoneNumber,
                item.Notes,
                AttendancePoints = _context.Attendances
                    .Where(attendance => attendance.ChildId == item.Id)
                    .Select(attendance => (int?)attendance.PointsAwarded)
                    .Sum() ?? 0,
                ActivityPoints = _context.ChildActivities
                    .Where(activity => activity.ChildId == item.Id)
                    .Select(activity => (int?)activity.PointsAwarded)
                    .Sum() ?? 0
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (child is null)
        {
            _logger.LogWarning("Child was not found. ChildId: {ChildId}", id);
            return Result<ChildDetailsDto>.Failure(
                ResultError.NotFound,
                "The requested child was not found.");
        }

        var dto = new ChildDetailsDto(
            child.Id,
            child.Name,
            child.StageId,
            child.StageName,
            child.Address,
            child.SchoolStage.ToString(),
            child.DateOfBirth?.ToDateTime(TimeOnly.MinValue),
            child.PersonalPhoneNumber,
            child.GuardianPhoneNumber,
            child.Notes,
            child.AttendancePoints + child.ActivityPoints);

        return Result<ChildDetailsDto>.Success(dto);
    }

    public async Task<Result<ChildDetailsDto>> CreateAsync(
        CreateChildRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating child. StageId: {StageId}", request.StageId);

        var stageName = await _context.Stages
            .Where(stage => stage.Id == request.StageId)
            .Select(stage => stage.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (stageName is null)
        {
            return Result<ChildDetailsDto>.Failure(
                ResultError.NotFound,
                "The selected sector was not found.");
        }

        try
        {
            var child = new Child(
                name: request.Name,
                address: request.Address,
                schoolStage: request.SchoolStage,
                stageId: request.StageId,
                dateOfBirth: request.DateOfBirth.HasValue
                    ? DateOnly.FromDateTime(request.DateOfBirth.Value)
                    : null,
                personalPhoneNumber: request.PersonalPhoneNumber,
                guardianPhoneNumber: request.GuardianPhoneNumber,
                notes: request.Notes);

            await _context.Children.AddAsync(child, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Child created successfully. ChildId: {ChildId}, StageId: {StageId}",
                child.Id,
                child.StageId);

            return await GetDetailsAsync(child.Id, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            _logger.LogWarning(exception, "Child creation failed validation. StageId: {StageId}", request.StageId);
            return Result<ChildDetailsDto>.Failure(ResultError.Validation, exception.Message);
        }
    }

    public async Task<Result<ChildDetailsDto>> UpdateAsync(
        Guid id,
        UpdateChildRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating child. ChildId: {ChildId}", id);

        var child = await _context.Children
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (child is null)
        {
            return Result<ChildDetailsDto>.Failure(
                ResultError.NotFound,
                "The child was not found.");
        }

        var stageExists = await _context.Stages
            .AnyAsync(stage => stage.Id == request.StageId, cancellationToken);

        if (!stageExists)
        {
            return Result<ChildDetailsDto>.Failure(
                ResultError.NotFound,
                "The selected sector was not found.");
        }

        try
        {
            child.Update(
                name: request.Name,
                address: request.Address,
                schoolStage: request.SchoolStage,
                stageId: request.StageId,
                dateOfBirth: request.DateOfBirth.HasValue
                    ? DateOnly.FromDateTime(request.DateOfBirth.Value)
                    : null,
                personalPhoneNumber: request.PersonalPhoneNumber,
                guardianPhoneNumber: request.GuardianPhoneNumber,
                notes: request.Notes);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Child updated successfully. ChildId: {ChildId}", id);
            return await GetDetailsAsync(id, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            _logger.LogWarning(exception, "Child update failed validation. ChildId: {ChildId}", id);
            return Result<ChildDetailsDto>.Failure(ResultError.Validation, exception.Message);
        }
    }

    public async Task<Result<IReadOnlyList<ChildListItemDto>>> GetByStageAsync(
        Guid stageId,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Getting children for stage {StageId}. Search: {Search}",
            stageId,
            search);

        var query = _context.Children
            .AsNoTracking()
            .Where(child => child.StageId == stageId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(child => child.Name.Contains(normalizedSearch));
        }

        var children = await query
            .OrderBy(child => child.SchoolStage)
            .ThenBy(child => child.Name)
            .Select(child => new ChildListItemDto(
                child.Id,
                child.Name,
                child.SchoolStage.ToString(),
                (_context.Attendances
                    .Where(attendance => attendance.ChildId == child.Id)
                    .Select(attendance => (int?)attendance.PointsAwarded)
                    .Sum() ?? 0) +
                (_context.ChildActivities
                    .Where(activity => activity.ChildId == child.Id)
                    .Select(activity => (int?)activity.PointsAwarded)
                    .Sum() ?? 0)))
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Retrieved {Count} children for stage {StageId}",
            children.Count,
            stageId);

        return Result<IReadOnlyList<ChildListItemDto>>.Success(children);
    }

    public async Task<ChildPerformanceDto?> GetPerformanceAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var child = await _context.Children
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new { item.Id, item.StageId })
            .FirstOrDefaultAsync(cancellationToken);

        if (child is null)
            return null;

        var totalSessions = await _context.Sessions
            .CountAsync(session => session.StageId == child.StageId, cancellationToken);

        var attendanceRecords = await _context.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.ChildId == id)
            .Select(attendance => attendance.PointsAwarded)
            .ToListAsync(cancellationToken);

        var activityRecords = await _context.ChildActivities
            .AsNoTracking()
            .Where(activity => activity.ChildId == id)
            .Select(activity => activity.PointsAwarded)
            .ToListAsync(cancellationToken);

        var attendedSessions = attendanceRecords.Count;
        var totalPoints = attendanceRecords.Sum() + activityRecords.Sum();
        var attendancePercentage = totalSessions == 0
            ? 0m
            : Math.Round(attendedSessions * 100m / totalSessions, 2);

        return new ChildPerformanceDto(
            totalPoints,
            totalSessions,
            attendedSessions,
            attendancePercentage,
            activityRecords.Count);
    }

    public async Task<IReadOnlyList<ChildSessionHistoryDto>> GetSessionHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var child = await _context.Children
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new { item.Id, item.StageId })
            .FirstOrDefaultAsync(cancellationToken);

        if (child is null)
            return Array.Empty<ChildSessionHistoryDto>();

        var sessions = await _context.Sessions
            .AsNoTracking()
            .Where(session => session.StageId == child.StageId)
            .OrderByDescending(session => session.SessionDate)
            .ThenByDescending(session => session.StartedAt)
            .Select(session => new
            {
                session.Id,
                session.SessionDate
            })
            .ToListAsync(cancellationToken);

        if (sessions.Count == 0)
            return Array.Empty<ChildSessionHistoryDto>();

        var sessionIds = sessions.Select(session => session.Id).ToArray();

        var attendances = await _context.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.ChildId == id &&
                                 sessionIds.Contains(attendance.SessionId))
            .Select(attendance => new
            {
                attendance.SessionId,
                attendance.PointsAwarded
            })
            .ToListAsync(cancellationToken);

        var activityPoints = await _context.ChildActivities
            .AsNoTracking()
            .Where(activity => activity.ChildId == id &&
                               sessionIds.Contains(activity.SessionId))
            .GroupBy(activity => activity.SessionId)
            .Select(group => new
            {
                SessionId = group.Key,
                Points = group.Sum(activity => activity.PointsAwarded)
            })
            .ToListAsync(cancellationToken);

        var attendanceBySession = attendances.ToDictionary(
            item => item.SessionId,
            item => item.PointsAwarded);

        var activityPointsBySession = activityPoints.ToDictionary(
            item => item.SessionId,
            item => item.Points);

        return sessions.Select(session =>
        {
            var isPresent = attendanceBySession.TryGetValue(
                session.Id,
                out var attendancePoints);

            activityPointsBySession.TryGetValue(
                session.Id,
                out var recordedActivityPoints);

            var date = session.SessionDate.ToDateTime(TimeOnly.MinValue);

            return new ChildSessionHistoryDto(
                session.Id,
                date.ToString("dd/MM/yyyy"),
                date,
                isPresent,
                isPresent ? attendancePoints : 0,
                (isPresent ? attendancePoints : 0) + recordedActivityPoints);
        }).ToList();
    }

    public async Task<IReadOnlyList<ChildPointHistoryDto>> GetPointHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var childExists = await _context.Children
            .AnyAsync(child => child.Id == id, cancellationToken);

        if (!childExists)
            return Array.Empty<ChildPointHistoryDto>();

        var attendancePoints = await _context.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.ChildId == id)
            .Select(attendance => new
            {
                attendance.Id,
                attendance.AttendedAt,
                attendance.PointsAwarded,
                attendance.Session.SessionDate
            })
            .ToListAsync(cancellationToken);

        var activityPoints = await _context.ChildActivities
            .AsNoTracking()
            .Where(activity => activity.ChildId == id)
            .Select(activity => new
            {
                activity.Id,
                activity.RecordedAt,
                activity.PointsAwarded,
                activity.Activity.Name,
                activity.Session.SessionDate
            })
            .ToListAsync(cancellationToken);

        var history = attendancePoints
            .Select(item => new ChildPointHistoryDto(
                item.Id,
                item.AttendedAt,
                item.SessionDate.ToString("dd/MM/yyyy"),
                true,
                null,
                item.PointsAwarded,
                null))
            .Concat(activityPoints.Select(item => new ChildPointHistoryDto(
                item.Id,
                item.RecordedAt,
                item.SessionDate.ToString("dd/MM/yyyy"),
                false,
                item.Name,
                item.PointsAwarded,
                null)))
            .OrderByDescending(item => item.CreatedAt)
            .ToList();

        return history;
    }
}
