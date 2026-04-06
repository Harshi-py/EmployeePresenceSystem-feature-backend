using OfficePresenceTrackingSystem.Constants;
using OfficePresenceTrackingSystem.DTOs;
using OfficePresenceTrackingSystem.Helpers;
using OfficePresenceTrackingSystem.Models;
using OfficePresenceTrackingSystem.Repositories.Interfaces;
using OfficePresenceTrackingSystem.Services.Interfaces;

namespace OfficePresenceTrackingSystem.Services
{
    public class PresenceService : IPresenceService // This service implements the IPresenceService interface and contains the business logic for handling presence-related operations, such as uploading WiFi logs and employee mappings, and generating presence records based on the uploaded data. It interacts with the repository layer to persist and retrieve data from the database, and uses logging to track actions and handle errors effectively.
    {
        private readonly IPresenceRepository _repository;
        private readonly ILogger<PresenceService> _logger;

        public PresenceService(
            IPresenceRepository repository,
            ILogger<PresenceService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task UploadWifiLogsAsync(IFormFile file)   // This method handles the uploading of WiFi log files. It validates the file, parses the logs using a helper class, and saves the logs to the database through the repository. It also includes error handling to log any issues that occur during the process and throws an exception if the upload fails.
        {
            try
            {
                ValidateFile(file);

                using var stream = file.OpenReadStream();
                var logs = CsvParser.ParseWifiLogs(stream);

                await _repository.SaveWifiLogsAsync(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading WiFi logs");
                throw new ApplicationException("Failed to upload WiFi logs.");
            }
        }

        public async Task UploadMappingsAsync(IFormFile file)   // This method handles the uploading of employee mapping files. It validates the file, parses the employee data using a helper class, and saves the employee data to the database through the repository. It also includes error handling to log any issues that occur during the process and throws an exception if the upload fails.
        {
            try
            {
                ValidateFile(file);

                using var stream = file.OpenReadStream();
                var employees = CsvParser.ParseMappings(stream);

                await _repository.SaveEmployeesAsync(employees);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading employee mappings");
                throw new ApplicationException("Failed to upload employee mappings.");
            }
        }

        public async Task<List<PresenceRecord>> GetPresenceAsync(DateTime? date = null)
        {
            try
            {
                var targetDate = date?.Date ?? DateTime.Today;
                await GenerateOfficePresenceForDateAsync(targetDate);

                return await _repository.GetPresenceAsync(date);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating presence records");
                throw new ApplicationException("Failed to calculate presence.");
            }
        }

        private async Task GenerateOfficePresenceForDateAsync(DateTime date)
        {
            var logs = await _repository.GetWifiLogsAsync();
            var employees = await _repository.GetEmployeesAsync();

            if (!employees.Any() || !logs.Any())
                return;

            var uniqueEmployees = employees
                .Where(e => !string.IsNullOrWhiteSpace(e.EmployeeName)
                         && !string.IsNullOrWhiteSpace(e.SerialNumber))
                .GroupBy(e => e.SerialNumber.Trim().ToUpper())
                .Select(g => g.First())
                .ToList();

            var logsOnDate = logs
                .Where(l => l.StartTime.Date == date.Date && !string.IsNullOrWhiteSpace(l.HostName))
                .ToList();

            var matchedLogs = logsOnDate
                .Select(log => new
                {
                    Log = log,
                    Employee = uniqueEmployees.FirstOrDefault(emp =>
                        HostNameMatchesSerial(log.HostName, emp.SerialNumber))
                })
                .Where(x => x.Employee != null)
                .Select(x => new { x.Log, Employee = x.Employee! })
                .ToList();

            if (!matchedLogs.Any())
                return;

            var grouped = matchedLogs
                .GroupBy(x => new
                {
                    x.Employee.EmployeeName,
                    x.Employee.Department,
                    x.Employee.Team,
                    x.Employee.Designation,
                    Date = x.Log.StartTime.Date
                })
                .Select(g => new PresenceRecord
                {
                    EmployeeName = g.Key.EmployeeName,
                    Department = g.Key.Department,
                    Team = g.Key.Team,
                    Designation = g.Key.Designation,
                    Date = g.Key.Date,
                    FirstLogin = g.Min(x => x.Log.StartTime),
                    LastLogout = g.Max(x => x.Log.EndTime),
                    Status = StatusConstants.Office
                })
                .ToList();

            if (grouped.Any())
            {
                await _repository.SavePresenceRecordsAsync(grouped);
            }
        }

        private bool HostNameMatchesSerial(string hostName, string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(hostName) || string.IsNullOrWhiteSpace(serialNumber))
                return false;

            var normalizedHost = hostName.Trim().ToUpperInvariant();
            var normalizedSerial = serialNumber.Trim().ToUpperInvariant();

            if (normalizedHost.Contains(normalizedSerial))
                return true;

            var compactHost = new string(normalizedHost.Where(char.IsLetterOrDigit).ToArray());
            return compactHost.Contains(normalizedSerial);
        }

        private static string NormalizeEmployeeName(string employeeName)
        {
            if (string.IsNullOrWhiteSpace(employeeName))
                return string.Empty;

            return new string(employeeName
                .Trim()
                .ToUpperInvariant()
                .Where(char.IsLetterOrDigit)
                .ToArray());
        }

        public async Task CreateRemotePresenceAsync(RemotePresenceRequest request)
        {
            try
            {
                if (request == null)
                    throw new ArgumentNullException(nameof(request));

                if (string.IsNullOrWhiteSpace(request.EmployeeName))
                    throw new ArgumentException("Employee name is required.");

                var targetDate = request.Date.Date;
                var existingRecord = await _repository.GetPresenceRecordAsync(request.EmployeeName, targetDate);
                if (existingRecord != null)
                    return;

                var normalizedRequestName = NormalizeEmployeeName(request.EmployeeName);
                var employee = (await _repository.GetEmployeesAsync())
                    .FirstOrDefault(e => NormalizeEmployeeName(e.EmployeeName) == normalizedRequestName);

                if (employee == null)
                    throw new ApplicationException("Employee not found in master list.");

                var remoteRecord = new PresenceRecord
                {
                    EmployeeName = employee.EmployeeName,
                    Department = employee.Department,
                    Team = employee.Team,
                    Designation = employee.Designation,
                    Date = targetDate,
                    FirstLogin = null,
                    LastLogout = null,
                    Status = StatusConstants.Remote
                };

                await _repository.SavePresenceRecordsAsync(new List<PresenceRecord> { remoteRecord });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating remote presence record");
                throw;
            }
        }

        public async Task<List<PresenceRecord>> GetAllPresenceAsync()   // This method retrieves all presence records from the database through the repository. It includes error handling to log any issues that occur during the retrieval process and throws an exception if fetching the presence records fails.
        {
            try
            {
                return await _repository.GetPresenceRecordsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching all presence");
                throw;
            }
        }

        public async Task<List<PresenceRecord>> GetPresenceByEmployeeNameAsync(string employeeName) // This method retrieves presence records for a specific employee based on their name. It first checks if the provided employee name is null or whitespace and returns an empty list if it is. Then, it fetches all presence records from the repository and filters them to include only those that match the provided employee name (ignoring case). The filtered list of presence records is returned. The method also includes error handling to log any issues that occur during the retrieval process and throws an exception if fetching the presence records fails.
        {
            try
            {
                if (string.IsNullOrWhiteSpace(employeeName))
                    return new List<PresenceRecord>();

                var all = await _repository.GetPresenceRecordsAsync();

                var normalizedTargetName = NormalizeEmployeeName(employeeName);
                return all
                    .Where(p => NormalizeEmployeeName(p.EmployeeName) == normalizedTargetName)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error filtering presence by employee name");
                throw;
            }
        }
        public async Task<List<PresenceSummary>> GetPresenceReportAsync() // This method generates a summary report of presence data for all employees. It retrieves all presence records from the repository, groups them by employee, and calculates total days present, total hours, and average hours per day for each employee. The report is returned as a list of PresenceSummary objects.
        {
            try
            {
                var allRecords = await _repository.GetPresenceRecordsAsync();

                var summaries = allRecords
                    .GroupBy(p => p.EmployeeName)
                    .Select(g => new PresenceSummary
                    {
                        EmployeeName = g.Key,
                        Department = g.First().Department,
                        Team = g.First().Team,
                        Designation = g.First().Designation,
                        TotalDaysPresent = g.Count(),
                        TotalHours = g.Sum(p => p.DurationHours),
                        AverageHoursPerDay = g.Average(p => p.DurationHours)
                    })
                    .ToList();

                return summaries;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating presence report");
                throw;
            }
        }

        public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(DateTime? date = null)
        {
            try
            {
                var targetDate = date?.Date ?? DateTime.Today;
                var (totalEmployees, inOffice, remote, averageDuration) = await _repository.GetDashboardSummaryAsync(targetDate);

                var presenceRecords = await _repository.GetPresenceAsync(targetDate);
                var presenceData = presenceRecords
                    .Select(p => new PresenceDashboardDto
                    {
                        EmployeeName = p.EmployeeName,
                        Department = p.Department,
                        Team = p.Team,
                        Status = p.Status,
                        FirstLogin = p.FirstLogin,
                        LastLogout = p.LastLogout,
                        DurationHours = p.DurationHours
                    })
                    .ToList();

                return new DashboardSummaryDto
                {
                    TotalEmployees = totalEmployees,
                    InOffice = inOffice,
                    Remote = remote,
                    AverageDuration = averageDuration,
                    PresenceData = presenceData
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching dashboard summary");
                throw;
            }
        }
        private void ValidateFile(IFormFile file)   // This private method validates the uploaded file to ensure that it is not null, not empty, and has a .csv extension. If any of these conditions are not met, it throws an ArgumentException with an appropriate message. This validation helps to ensure that only valid CSV files are processed by the service, preventing potential errors during file parsing and data processing.
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Uploaded file is empty.");

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Only CSV files are allowed.");
        }
    }
}