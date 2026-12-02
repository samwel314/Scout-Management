using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Stages.DTOs;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Stages.Services;

public sealed class StageService : IStageService
{
    private readonly IScoutManagementDbContext _context;
    private readonly ILogger<StageService> _logger;

    public StageService(
        IScoutManagementDbContext context,
        ILogger<StageService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<StageDto>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving all stages.");

        var stages = await _context.Stages
            .AsNoTracking()
            .OrderBy(stage => stage.Name)
            .Select(stage => new StageDto(stage.Id, stage.Name))
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Retrieved {Count} stages successfully.",
            stages.Count);

        return Result<IReadOnlyList<StageDto>>.Success(stages);
    }

    public async Task<Result<StageDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Retrieving stage. StageId: {StageId}",
            id);

        var stage = await _context.Stages
            .AsNoTracking()
            .Where(stage => stage.Id == id)
            .Select(stage => new StageDto(stage.Id, stage.Name))
            .FirstOrDefaultAsync(cancellationToken);

        if (stage is null)
        {
            _logger.LogWarning(
                "Stage was not found. StageId: {StageId}",
                id);

            return Result<StageDto>.Failure(
                ResultError.NotFound,
                "Stage was not found.");
        }

        _logger.LogInformation(
            "Stage retrieved successfully. StageId: {StageId}",
            id);

        return Result<StageDto>.Success(stage);
    }

    public async Task<Result<Guid>> CreateAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating stage.");

        var validationResult = ValidateName(name);

        if (validationResult is not null)
        {
            _logger.LogWarning(
                "Stage creation failed due to validation.");

            return Result<Guid>.Failure(
                ResultError.Validation,
                validationResult);
        }

        var normalizedName = name.Trim();

        var alreadyExists = await _context.Stages
            .AnyAsync(
                stage => stage.Name == normalizedName,
                cancellationToken);

        if (alreadyExists)
        {
            _logger.LogWarning(
                "Stage creation failed. Duplicate stage name.");

            return Result<Guid>.Failure(
                ResultError.Duplicate,
                "A stage with the same name already exists.");
        }

        var stage = new Stage(normalizedName);

        await _context.Stages.AddAsync(stage, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Stage created successfully. StageId: {StageId}",
            stage.Id);

        return Result<Guid>.Success(stage.Id);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        string name,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Updating stage. StageId: {StageId}",
            id);

        var validationResult = ValidateName(name);

        if (validationResult is not null)
        {
            _logger.LogWarning(
                "Stage update failed due to validation. StageId: {StageId}",
                id);

            return Result.Failure(
                ResultError.Validation,
                validationResult);
        }

        var normalizedName = name.Trim();

        var stage = await _context.Stages
            .FirstOrDefaultAsync(
                stage => stage.Id == id,
                cancellationToken);

        if (stage is null)
        {
            _logger.LogWarning(
                "Stage update failed. Stage was not found. StageId: {StageId}",
                id);

            return Result.Failure(
                ResultError.NotFound,
                "Stage was not found.");
        }

        var alreadyExists = await _context.Stages
            .AnyAsync(
                other => other.Id != id &&
                         other.Name == normalizedName,
                cancellationToken);

        if (alreadyExists)
        {
            _logger.LogWarning(
                "Stage update failed. Duplicate stage name. StageId: {StageId}",
                id);

            return Result.Failure(
                ResultError.Duplicate,
                "A stage with the same name already exists.");
        }

        stage.Rename(normalizedName);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Stage updated successfully. StageId: {StageId}",
            id);

        return Result.Success();
    }

    public Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning(
            "Stage deletion is not implemented. StageId: {StageId}",
            id);

        throw new NotImplementedException();
    }

    private static string? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Stage name is required.";

        if (name.Trim().Length > 100)
            return "Stage name cannot exceed 100 characters.";

        return null;
    }
}