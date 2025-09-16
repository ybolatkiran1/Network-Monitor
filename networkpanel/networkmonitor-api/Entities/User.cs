namespace networkmonitor_api.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Email { get; set; }
        public UserRole Role { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastLoginAt { get; set; }

        public ICollection<Device> Devices { get; set; } // Kullanıcının eklediği cihazlar
    }
    public enum UserRole
    {
        User = 0,
        Admin = 1
    }
}
