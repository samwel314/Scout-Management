using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Settings
{
    public sealed class AttendanceSettings
    {
        public const string SectionName = "AttendanceSettings";

        public int Points { get; set; } = 5;
    }
}
