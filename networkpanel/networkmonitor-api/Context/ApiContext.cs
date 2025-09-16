using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Entities;

namespace networkmonitor_api.Context
{
    public class ApiContext:DbContext
    {
        public ApiContext(DbContextOptions<ApiContext> options) : base(options)
        {
        }
        public DbSet<User> Users { get; set; }
        public DbSet<Device> Devices { get; set; }
        public DbSet<DeviceLog> DeviceLogs { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<Device>()
                .HasIndex(d => d.IpAddress)
                .IsUnique();

            modelBuilder.Entity<DeviceLog>()
                .HasOne(dl => dl.Device)
                .WithMany(d => d.DeviceLogs)
                .HasForeignKey(dl => dl.DeviceId);

            modelBuilder.Entity<DeviceLog>()
                .HasOne(dl => dl.User)
                .WithMany()
                .HasForeignKey(dl => dl.UserId)
                .IsRequired(false);

            base.OnModelCreating(modelBuilder);
        }
    }
}
