using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Sessions.DTOs;
using ScoutManagement.Application.Sessions.Interfaces;
using ScoutManagement.Application.Settings;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Sessions.Services;

public sealed class SessionAttendanceService : ISessionAttendanceService
{
    private readonly IScoutManagementDbContext _context;
    private readonly AttendanceSettings _attendanceSettings;
    private readonly ILogger<SessionAttendanceService> _logger;

    public SessionAttendanceService(
        IScoutManagementDbContext context,
        IOptions<AttendanceSettings> attendanceSettings,
        ILogger<SessionAttendanceService> logger)
    {
        _context = context;
        _attendanceSettings = attendanceSettings.Value;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SessionAttendanceDto>>> GetSessionRosterAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Retrieving attendance roster. SessionId: {SessionId}",
            sessionId);

        if (sessionId == Guid.Empty)
        {
            return Result<IReadOnlyList<SessionAttendanceDto>>.Failure(
                ResultError.Validation,
                "A valid session ID is required.");
        }

        var session = await _context.Sessions
            .AsNoTracking()
            .Where(session => session.Id == sessionId)
            .Select(session => new
            {
                session.Id,
                session.StageId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result<IReadOnlyList<SessionAttendanceDto>>.Failure(
                ResultError.NotFound,
                "Session was not found.");
        }

        // Get all children belonging to the session's sector.
        var children = await _context.Children
            .AsNoTracking()
            .Where(child => child.StageId == session.StageId)
            .OrderBy(child => child.SchoolStage)
            .ThenBy(child => child.Name)
            .Select(child => new
            {
                child.Id,
                child.Name,
                child.SchoolStage,
                child.PersonalPhoneNumber,
                child.GuardianPhoneNumber
            })
            .ToListAsync(cancellationToken);

        var childIds = children
            .Select(child => child.Id)
            .ToArray();

        // Get attendance records for these children in this session.
        var attendances = childIds.Length == 0
            ? new List<Attendance>()
            : await _context.Attendances
                .AsNoTracking()
                .Where(attendance =>
                    attendance.SessionId == sessionId &&
                    childIds.Contains(attendance.ChildId))
                .ToListAsync(cancellationToken);

        var attendanceByChild = attendances.ToDictionary(
            attendance => attendance.ChildId);

        var roster = children
            .Select(child =>
            {
                attendanceByChild.TryGetValue(
                    child.Id,
                    out var attendance);

                return new SessionAttendanceDto(
                    child.Id,
                    child.Name,
                    child.SchoolStage.ToString(),
                    attendance is not null,
                    attendance?.PointsAwarded,
                    attendance?.AttendedAt,
                    child.PersonalPhoneNumber,
                    child.GuardianPhoneNumber);
            })
            .ToList();

        _logger.LogInformation(
            "Retrieved {Count} children for session {SessionId}.",
            roster.Count,
            sessionId);

        return Result<IReadOnlyList<SessionAttendanceDto>>.Success(roster);
    }

    public async Task<Result<SessionAttendanceDto>> SetAttendanceAsync(
        Guid sessionId,
        Guid childId,
        bool isPresent,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Setting attendance. SessionId: {SessionId}, ChildId: {ChildId}, IsPresent: {IsPresent}",
            sessionId,
            childId,
            isPresent);

        if (sessionId == Guid.Empty || childId == Guid.Empty)
        {
            return Result<SessionAttendanceDto>.Failure(
                ResultError.Validation,
                "A valid session and child ID are required.");
        }

        var session = await _context.Sessions
            .FirstOrDefaultAsync(
                session => session.Id == sessionId,
                cancellationToken);

        if (session is null)
        {
            return Result<SessionAttendanceDto>.Failure(
                ResultError.NotFound,
                "Session was not found.");
        }

        if (session.Status != SessionStatus.Running)
        {
            return Result<SessionAttendanceDto>.Failure(
                ResultError.Conflict,
                "Attendance cannot be modified for a completed session.");
        }

        var child = await _context.Children
            .AsNoTracking()
            .Where(child => child.Id == childId)
            .Select(child => new
            {
                child.Id,
                child.Name,
                child.StageId,
                child.SchoolStage,
                child.PersonalPhoneNumber,
                child.GuardianPhoneNumber
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (child is null)
        {
            return Result<SessionAttendanceDto>.Failure(
                ResultError.NotFound,
                "Child was not found.");
        }

        if (child.StageId != session.StageId)
        {
            return Result<SessionAttendanceDto>.Failure(
                ResultError.Validation,
                "The child does not belong to this session's sector.");
        }

        var attendance = await _context.Attendances
            .FirstOrDefaultAsync(
                attendance =>
                    attendance.SessionId == sessionId &&
                    attendance.ChildId == childId,
                cancellationToken);

        // Mark child as present.
        if (isPresent)
        {
            // Do not create duplicate attendance records or award points twice.
            if (attendance is not null)
            {
                return Result<SessionAttendanceDto>.Success(
                    new SessionAttendanceDto(
                        child.Id,
                        child.Name,
                        child.SchoolStage.ToString(),
                        true,
                        attendance.PointsAwarded,
                        attendance.AttendedAt,
                        child.PersonalPhoneNumber,
                        child.GuardianPhoneNumber));
            }

            if (_attendanceSettings.Points <= 0)
            {
                _logger.LogError(
                    "Attendance points configuration is invalid. Points: {Points}",
                    _attendanceSettings.Points);

                return Result<SessionAttendanceDto>.Failure(
                    ResultError.Validation,
                    "Attendance points must be greater than zero.");
            }

            var newAttendance = new Attendance(
                sessionId,
                childId,
                _attendanceSettings.Points,
                DateTime.Now);

            await _context.Attendances.AddAsync(
                newAttendance,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Attendance recorded. SessionId: {SessionId}, ChildId: {ChildId}",
                sessionId,
                childId);

            return Result<SessionAttendanceDto>.Success(
                new SessionAttendanceDto(
                    child.Id,
                    child.Name,
                    child.SchoolStage.ToString(),
                    true,
                    newAttendance.PointsAwarded,
                    newAttendance.AttendedAt,
                    child.PersonalPhoneNumber,
                    child.GuardianPhoneNumber));
        }

        // Do not leave activity points for a child whose attendance is removed.
        var hasRecordedActivities = await _context.ChildActivities
            .AnyAsync(
                activity => activity.SessionId == sessionId &&
                            activity.ChildId == childId,
                cancellationToken);

        if (hasRecordedActivities)
        {
            return Result<SessionAttendanceDto>.Failure(
                ResultError.Conflict,
                "Remove the child's recorded activities before cancelling attendance.");
        }

        // Remove attendance.
        if (attendance is not null)
        {
            _context.Attendances.Remove(attendance);

            await _context.SaveChangesAsync(cancellationToken);
        }

        return Result<SessionAttendanceDto>.Success(
            new SessionAttendanceDto(
                child.Id,
                child.Name,
                child.SchoolStage.ToString(),
                false,
                null,
                null,
                child.PersonalPhoneNumber,
                child.GuardianPhoneNumber));
    }
}
