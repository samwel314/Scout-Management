using ScoutManagement.Application.Activities.DTOs;
using ScoutManagement.Application.Common.Results;
using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Activities.Interfaces
{
    public interface IActivityService
    {
        Task<Result<IReadOnlyList<ActivityDto>>> GetAllAsync(
            bool? isActive = null,
            CancellationToken cancellationToken = default);

        Task<Result<ActivityDto>> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<Result<Guid>> CreateAsync(
            string name,
            int points,
            CancellationToken cancellationToken = default);

        Task<Result> UpdateAsync(
            Guid id,
            string name,
            int points,
            CancellationToken cancellationToken = default);

        Task<Result> SetActiveAsync(
            Guid id,
            bool isActive,
            CancellationToken cancellationToken = default);
    }
}
