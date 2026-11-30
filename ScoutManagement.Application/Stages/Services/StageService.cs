using Microsoft.EntityFrameworkCore;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Stages.DTOs;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Domain.Entities;


namespace ScoutManagement.Application.Stages.Services
{

    public sealed class StageService : IStageService
    {
        private readonly IScoutManagementDbContext _context;

        public StageService(IScoutManagementDbContext context)
        {
            _context = context;
        }

        public async Task<Result<IReadOnlyList<StageDto>>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            var stages = await _context.Stages
                .AsNoTracking()
                .OrderBy(stage => stage.Name)
                .Select(stage => new StageDto(stage.Id, stage.Name))
                .ToListAsync(cancellationToken);

            return Result<IReadOnlyList<StageDto>>.Success(stages);
        }

        public async Task<Result<StageDto>> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var stage = await _context.Stages
                .AsNoTracking()
                .Where(stage => stage.Id == id)
                .Select(stage => new StageDto(stage.Id, stage.Name))
                .FirstOrDefaultAsync(cancellationToken);

            if (stage is null)
            {
                return Result<StageDto>.Failure(
                    ResultError.NotFound,
                    "Stage was not found.");
            }

            return Result<StageDto>.Success(stage);
        }

        public async Task<Result<Guid>> CreateAsync(
            string name,
            CancellationToken cancellationToken = default)
        {
            var validationResult = ValidateName(name);

            if (validationResult is not null)
                return Result<Guid>.Failure(
                    ResultError.Validation,
                    validationResult);

            var normalizedName = name.Trim();

            var alreadyExists = await _context.Stages
                .AnyAsync(
                    stage => stage.Name == normalizedName,
                    cancellationToken);

            if (alreadyExists)
            {
                return Result<Guid>.Failure(
                    ResultError.Duplicate,
                    "A stage with the same name already exists.");
            }

            var stage = new Stage(normalizedName);

            await _context.Stages.AddAsync(stage, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return Result<Guid>.Success(stage.Id);
        }

        public async Task<Result> UpdateAsync(
            Guid id,
            string name,
            CancellationToken cancellationToken = default)
        {
            var validationResult = ValidateName(name);

            if (validationResult is not null)
                return Result.Failure(
                    ResultError.Validation,
                    validationResult);

            var normalizedName = name.Trim();

            var stage = await _context.Stages
                .FirstOrDefaultAsync(
                    stage => stage.Id == id,
                    cancellationToken);

            if (stage is null)
            {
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
                return Result.Failure(
                    ResultError.Duplicate,
                    "A stage with the same name already exists.");
            }

            stage.Rename(normalizedName);

            await _context.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        public Task<Result> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            // Deletion will be implemented after adding the Child entity
            // and its relationship with Stage.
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

}
