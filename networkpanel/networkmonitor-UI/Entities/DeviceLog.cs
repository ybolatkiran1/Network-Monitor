namespace networkmonitor_UI.Entities
{
    public class DeviceLog
    {
        public int Id { get; set; }
        public int? DeviceId { get; set; }
        public Device? Device { get; set; }
        public LogEventType EventType { get; set; }
        public DateTime Timestamp { get; set; }
        public string Details { get; set; }
        public int? UserId { get; set; }
        public User User { get; set; }

       
    }

    public enum LogEventType
    {
        DeviceOnline = 0,
        DeviceOffline = 1,
        UserLogin = 2,
        UserLogout = 3,
        DeviceAdded = 4,
        DeviceUpdated = 5,
        DeviceDeleted = 6,
        DevicePing = 7
    }
}
