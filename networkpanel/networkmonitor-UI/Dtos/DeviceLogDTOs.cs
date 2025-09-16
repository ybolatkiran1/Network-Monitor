using networkmonitor_UI.Entities;

namespace networkmonitor_UI.Dtos
{
    public class DeviceLogDto
    {
        public int Id { get; set; }
        public int? DeviceId { get; set; }
        public LogEventType EventType { get; set; }
        public DateTime Timestamp { get; set; }
        public string Details { get; set; }
        public int? UserId { get; set; }

        // Derived properties
        public string EventTypeText { get; set; }
        public string DeviceHostname { get; set; }
        public string DeviceIpAddress { get; set; }
        public string Username { get; set; }

        // Formatted timestamp
        public string FormattedTimestamp => Timestamp.ToString("dd.MM.yyyy HH:mm:ss");

        // Event color for UI
        public string EventColor => EventType switch
        {
            LogEventType.DeviceOnline => "green",
            LogEventType.DeviceOffline => "red",
            LogEventType.UserLogin => "blue",
            LogEventType.UserLogout => "blue",
            LogEventType.DeviceAdded => "green",
            LogEventType.DeviceUpdated => "orange",
            LogEventType.DeviceDeleted => "red",
            LogEventType.DevicePing => "purple",
            _ => "gray"
        };
    }

    public class LogFilterDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public LogEventType? EventType { get; set; }
        public int? DeviceId { get; set; }
        public int? UserId { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class PaginatedResponse<T>
    {
        public List<T> Items { get; set; }
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasNextPage => PageNumber < TotalPages;
        public bool HasPreviousPage => PageNumber > 1;
        }

    public class CreateLogDto
    {
        public int? DeviceId { get; set; }
        public LogEventType EventType { get; set; }
        public string Details { get; set; }
        public int? UserId { get; set; }
    }
}
