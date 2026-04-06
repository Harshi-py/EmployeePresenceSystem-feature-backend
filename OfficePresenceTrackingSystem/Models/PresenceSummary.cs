namespace OfficePresenceTrackingSystem.Models
{
    public class PresenceSummary
    {
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Team { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public int TotalDaysPresent { get; set; }
        public double TotalHours { get; set; }
        public double AverageHoursPerDay { get; set; }
    }
}