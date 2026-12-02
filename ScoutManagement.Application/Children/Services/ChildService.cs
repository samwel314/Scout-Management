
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
        _logger.LogInformation(
            "Retrieving child details. ChildId: {ChildId}", id);

        var child = await _context.Children
            .AsNoTracking()
            .Where(child => child.Id == id)
            .Select(child => new
            {
                child.Id,
                child.Name,
                child.StageId,
                StageName = child.Stage.Name,
                child.Address,
                child.SchoolStage,
                child.DateOfBirth,
                child.PersonalPhoneNumber,
                child.GuardianPhoneNumber,
                child.Notes
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (child is null)
        {
            _logger.LogWarning(
                "Child was not found. ChildId: {ChildId}", id);

            return Result<ChildDetailsDto>.Failure(
                ResultError.NotFound,
                "The requested child was not found.");
        }

        _logger.LogInformation(
            "Child details retrieved successfully. ChildId: {ChildId}", id);

        return Result<ChildDetailsDto>.Success(
            new ChildDetailsDto(
                child.Id,
                child.Name,
                child.StageId,
                child.StageName,
                child.Address,
                child.SchoolStage.ToString(),
                child.DateOfBirth.HasValue
                    ? child.DateOfBirth.Value.ToDateTime(TimeOnly.MinValue)
                    : null,
                child.PersonalPhoneNumber,
                child.GuardianPhoneNumber,
                child.Notes,
                0
            ));
    }

    public async Task<Result<ChildDetailsDto>> CreateAsync(
        CreateChildRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Creating child. StageId: {StageId}", request.StageId);

        var stageName = await _context.Stages
            .Where(stage => stage.Id == request.StageId)
            .Select(stage => stage.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (stageName is null)
        {
            _logger.LogWarning(
                "Child creation failed. Stage not found. StageId: {StageId}",
                request.StageId);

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
                notes: request.Notes
            );

            await _context.Children.AddAsync(
                child,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Child created successfully. ChildId: {ChildId}, StageId: {StageId}",
                child.Id,
                child.StageId);

            return Result<ChildDetailsDto>.Success(
                MapToDetailsDto(child, stageName));
        }
        catch (ArgumentException exception)
        {
            _logger.LogWarning(
                exception,
                "Child creation failed due to validation. StageId: {StageId}",
                request.StageId);

            return Result<ChildDetailsDto>.Failure(
                ResultError.Validation,
                exception.Message);
        }
    }

    public async Task<Result<ChildDetailsDto>> UpdateAsync(
        Guid id,
        UpdateChildRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Updating child. ChildId: {ChildId}", id);

        var child = await _context.Children
            .FirstOrDefaultAsync(
                child => child.Id == id,
                cancellationToken);

        if (child is null)
        {
            _logger.LogWarning(
                "Child update failed. Child not found. ChildId: {ChildId}", id);

            return Result<ChildDetailsDto>.Failure(
                ResultError.NotFound,
                "The child was not found.");
        }

        var stageName = await _context.Stages
            .Where(stage => stage.Id == request.StageId)
            .Select(stage => stage.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (stageName is null)
        {
            _logger.LogWarning(
                "Child update failed. Stage not found. ChildId: {ChildId}, StageId: {StageId}",
                id,
                request.StageId);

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
                notes: request.Notes
            );

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Child updated successfully. ChildId: {ChildId}, StageId: {StageId}",
                child.Id,
                child.StageId);

            return Result<ChildDetailsDto>.Success(
                MapToDetailsDto(child, stageName));
        }
        catch (ArgumentException exception)
        {
            _logger.LogWarning(
                exception,
                "Child update failed due to validation. ChildId: {ChildId}",
                id);

            return Result<ChildDetailsDto>.Failure(
                ResultError.Validation,
                exception.Message);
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

            query = query.Where(child =>
                child.Name.Contains(normalizedSearch));
        }

        var children = await query
            .OrderBy(child => child.SchoolStage).ThenBy(child => child.Name)
            .Select(child => new ChildListItemDto(
                child.Id,
                child.Name,
                child.SchoolStage.ToString(),
                0))
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Retrieved {Count} children for stage {StageId}",
            children.Count,
            stageId);

        return Result<IReadOnlyList<ChildListItemDto>>.Success(children);
    }

    public Task<ChildPerformanceDto?> GetPerformanceAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<ChildSessionHistoryDto>> GetSessionHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<ChildPointHistoryDto>> GetPointHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    private static ChildDetailsDto MapToDetailsDto(
        Child child,
        string stageName)
    {
        return new ChildDetailsDto(
            child.Id,
            child.Name,
            child.StageId,
            stageName,
            child.Address,
            child.SchoolStage.ToString(),
            child.DateOfBirth.HasValue
                ? child.DateOfBirth.Value.ToDateTime(TimeOnly.MinValue)
                : null,
            child.PersonalPhoneNumber,
            child.GuardianPhoneNumber,
            child.Notes,
            0
        );
    }
}
