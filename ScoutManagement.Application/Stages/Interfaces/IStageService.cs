using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Stages.DTOs;


namespace ScoutManagement.Application.Stages.Interfaces
{
    public interface IStageService
    {
        Task<Result<IReadOnlyList<StageDto>>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<Result<StageDto>> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<Result<Guid>> CreateAsync(
            string name,
            CancellationToken cancellationToken = default);

        Task<Result> UpdateAsync(
            Guid id,
            string name,
            CancellationToken cancellationToken = default);

        Task<Result> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }


}
