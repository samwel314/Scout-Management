using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Sessions.DTOs
{
    public sealed record SessionAttendanceDto(
        Guid ChildId,
        string ChildName,
        string SchoolStage,
        bool IsPresent,
        int? PointsAwarded,
        DateTime? AttendedAt
    );
}
