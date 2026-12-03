using ScoutManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Sessions.DTOs
{   
    public sealed record SessionDto(
        Guid Id,
        Guid StageId,
        string StageName,
        DateOnly SessionDate,
        DateTime StartedAt,
        DateTime? CompletedAt,
        SessionStatus Status);
}
