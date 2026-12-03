using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Activities.DTOs;
using ScoutManagement.Application.Activities.Interfaces;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Activities.Services
{
    public sealed class ActivityService : IActivityService
    {
        private readonly IScoutManagementDbContext _context;
        private readonly ILogger<ActivityService> _logger;

        public ActivityService(
            IScoutManagementDbContext context,
            ILogger<ActivityService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<Result<IReadOnlyList<ActivityDto>>> GetAllAsync(
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Retrieving activities. IsActive: {IsActive}",
                isActive);

            var query = _context.Activities.AsNoTracking();

            if (isActive.HasValue)
            {
                query = query.Where(
                    activity => activity.IsActive == isActive.Value);
            }

            var activities = await query
                .OrderBy(activity => activity.Name)
                .Select(activity => new ActivityDto(
                    activity.Id,
                    activity.Name,
                    activity.Points,
                    activity.IsActive))
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Retrieved {Count} activities.",
                activities.Count);

            return Result<IReadOnlyList<ActivityDto>>.Success(activities);
        }

        public async Task<Result<ActivityDto>> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Retrieving activity. ActivityId: {ActivityId}",
                id);

            var activity = await _context.Activities
                .AsNoTracking()
                .Where(activity => activity.Id == id)
                .Select(activity => new ActivityDto(
                    activity.Id,
                    activity.Name,
                    activity.Points,
                    activity.IsActive))
                .FirstOrDefaultAsync(cancellationToken);

            if (activity is null)
            {
                _logger.LogWarning(
                    "Activity was not found. ActivityId: {ActivityId}",
                    id);

                return Result<ActivityDto>.Failure(
                    ResultError.NotFound,
                    "Activity was not found.");
            }

            return Result<ActivityDto>.Success(activity);
        }

        public async Task<Result<Guid>> CreateAsync(
            string name,
            int points,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Creating activity.");

            var validationResult = ValidateActivity(name, points);

            if (validationResult is not null)
            {
                return Result<Guid>.Failure(
                    ResultError.Validation,
                    validationResult);
            }

            var normalizedName = name.Trim();

            var alreadyExists = await _context.Activities
                .AnyAsync(
                    activity => activity.Name == normalizedName,
                    cancellationToken);

            if (alreadyExists)
            {
                _logger.LogWarning(
                    "Activity creation failed. Duplicate activity name.");

                return Result<Guid>.Failure(
                    ResultError.Duplicate,
                    "An activity with the same name already exists.");
            }

            var activity = new Activity(normalizedName, points);

            await _context.Activities.AddAsync(
                activity,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Activity created successfully. ActivityId: {ActivityId}",
                activity.Id);

            return Result<Guid>.Success(activity.Id);
        }

        public async Task<Result> UpdateAsync(
            Guid id,
            string name,
            int points,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Updating activity. ActivityId: {ActivityId}",
                id);

            var validationResult = ValidateActivity(name, points);

            if (validationResult is not null)
            {
                return Result.Failure(
                    ResultError.Validation,
                    validationResult);
            }

            var normalizedName = name.Trim();

            var activity = await _context.Activities
                .FirstOrDefaultAsync(
                    activity => activity.Id == id,
                    cancellationToken);

            if (activity is null)
            {
                return Result.Failure(
                    ResultError.NotFound,
                    "Activity was not found.");
            }

            var alreadyExists = await _context.Activities
                .AnyAsync(
                    other => other.Id != id &&
                             other.Name == normalizedName,
                    cancellationToken);

            if (alreadyExists)
            {
                return Result.Failure(
                    ResultError.Duplicate,
                    "An activity with the same name already exists.");
            }

            activity.Update(normalizedName, points);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Activity updated successfully. ActivityId: {ActivityId}",
                id);

            return Result.Success();
        }

        public async Task<Result> SetActiveAsync(
            Guid id,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Changing activity status. ActivityId: {ActivityId}, IsActive: {IsActive}",
                id,
                isActive);

            var activity = await _context.Activities
                .FirstOrDefaultAsync(
                    activity => activity.Id == id,
                    cancellationToken);

            if (activity is null)
            {
                return Result.Failure(
                    ResultError.NotFound,
                    "Activity was not found.");
            }

            if (isActive)
                activity.Activate();
            else
                activity.Deactivate();

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Activity status updated successfully. ActivityId: {ActivityId}",
                id);

            return Result.Success();
        }

        private static string? ValidateActivity(
            string? name,
            int points)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "Activity name is required.";

            if (name.Trim().Length > 100)
                return "Activity name cannot exceed 100 characters.";

            if (points <= 0)
                return "Activity points must be greater than zero.";

            return null;
        }
}



    }
