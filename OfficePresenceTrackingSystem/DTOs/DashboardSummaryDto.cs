namespace OfficePresenceTrackingSystem.DTOs
{
    public class DashboardSummaryDto
    {
        public int TotalEmployees { get; set; }
        public int InOffice { get; set; }
        public int Remote { get; set; }
        public double AverageDuration { get; set; }
        public List<PresenceDashboardDto> PresenceData { get; set; } = new();
    }

    public class PresenceDashboardDto
    {
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Team { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? FirstLogin { get; set; }
        public DateTime? LastLogout { get; set; }
        public double DurationHours { get; set; }
    }
}
