using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Activities.DTOs
{
    public sealed record ActivityDto(
        Guid Id,
        string Name,
        int Points,
        bool IsActive);
}
