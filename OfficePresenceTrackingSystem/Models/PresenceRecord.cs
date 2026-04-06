using System;
using Microsoft.EntityFrameworkCore;

namespace OfficePresenceTrackingSystem.Models
{
    [Index(nameof(EmployeeName), nameof(Date), IsUnique = true)]
    public class PresenceRecord
    {
        public int Id { get; set; }

        public string EmployeeName { get; set; } = string.Empty;

        public string Department { get; set; } = string.Empty;

        public string Team { get; set; } = string.Empty;

        public string Designation { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public DateTime? FirstLogin { get; set; }

        public DateTime? LastLogout { get; set; }

        public string Status { get; set; } = string.Empty;

        public double DurationHours =>
            FirstLogin.HasValue && LastLogout.HasValue
                ? Math.Round((LastLogout.Value - FirstLogin.Value).TotalHours, 2)
                : 0;
    }
}