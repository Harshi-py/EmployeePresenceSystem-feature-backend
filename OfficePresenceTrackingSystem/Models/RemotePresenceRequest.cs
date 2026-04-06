using System;

namespace OfficePresenceTrackingSystem.Models
{
    public class RemotePresenceRequest
    {
        public string EmployeeName { get; set; } = string.Empty;

        public DateTime Date { get; set; }
    }
}