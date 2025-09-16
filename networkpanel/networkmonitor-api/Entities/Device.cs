namespace networkmonitor_api.Entities
{
    public class Device
    {
        public int Id { get; set; }
        public string IpAddress { get; set; }
        public string Hostname { get; set; }
        public string Description { get; set; }
        public DeviceStatus Status { get; set; }
        public DateTime LastSeenAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
        public int CreatedByUserId { get; set; }
        public int? ResponseTime { get; set; } 
        public DateTime? LastChecked { get; set; } 
        public User CreatedByUser { get; set; } 
        public ICollection<DeviceLog> DeviceLogs { get; set; }
    }

    public enum DeviceStatus
    {
        Online = 0,
        Offline = 1,
        Unknown = 2
    }
}
