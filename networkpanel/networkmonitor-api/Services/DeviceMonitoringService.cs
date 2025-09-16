using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Context;
using networkmonitor_api.Entities;
using networkmonitor_api.Hubs;

namespace networkmonitor_api.Services
{
    public class DeviceMonitoringService : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<DeviceMonitoringService> _logger;
        private readonly IHubContext<DeviceStatusHub> _hubContext;

        private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(30);

        public DeviceMonitoringService(
            IServiceScopeFactory serviceScopeFactory,
            ILogger<DeviceMonitoringService> logger,
            IHubContext<DeviceStatusHub> hubContext)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Device Monitoring Service başladı");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAllDevicesAsync();
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Device monitoring sırasında hata oluştu");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }
        }

        private async Task CheckAllDevicesAsync()
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApiContext>();
            var pingService = scope.ServiceProvider.GetRequiredService<IPingService>();

            var devices = await context.Devices
                .Where(d => d.IsActive)
                .ToListAsync();

            var tasks = devices.Select(device => CheckSingleDeviceAsync(device, context, pingService));
            await Task.WhenAll(tasks);
        }

        private async Task CheckSingleDeviceAsync(Device device, ApiContext context, IPingService pingService)
        {
            try
            {
                var pingResult = await pingService.PingDeviceWithDetailsAsync(device.IpAddress);
                var previousStatus = device.Status;
                var now = DateTime.UtcNow;

                device.Status = pingResult.IsOnline ? DeviceStatus.Online : DeviceStatus.Offline;

                if (pingResult.IsOnline)
                {
                    device.LastSeenAt = now;
                }

                device.ResponseTime = (int)pingResult.ResponseTime;
                device.LastChecked = now;

                if (previousStatus != device.Status)
                {
                    var logEntry = new DeviceLog
                    {
                        DeviceId = device.Id,
                        EventType = device.Status == DeviceStatus.Online ? LogEventType.DeviceOnline : LogEventType.DeviceOffline,
                        Details = $"Device {device.Hostname} ({device.IpAddress}) is now {device.Status}. Response Time: {pingResult.ResponseTime}ms, Error: {pingResult.ErrorMessage}",
                        Timestamp = now,
                        UserId = null 
                    };

                    context.DeviceLogs.Add(logEntry);

                    _logger.LogInformation($"Device {device.Hostname} durum değişti: {previousStatus} -> {device.Status}. Response Time: {pingResult.ResponseTime}ms");

                    await SendRealTimeNotification(device, previousStatus, pingResult);
                }

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Cihaz {device.Hostname} kontrol edilirken hata oluştu");
                
                device.Status = DeviceStatus.Unknown;
                device.LastChecked = DateTime.UtcNow;
                
                try

                {
                    await context.SaveChangesAsync();
                }
                catch (Exception saveEx)
                {
                    _logger.LogError(saveEx, $"Cihaz {device.Hostname} durumu kaydedilirken hata oluştu");
                }
            }
        }

        private async Task SendRealTimeNotification(Device device, DeviceStatus previousStatus, PingResult pingResult)
        {
            var notification = new
            {
                DeviceId = device.Id,
                Hostname = device.Hostname,
                IpAddress = device.IpAddress,
                Status = device.Status.ToString(),
                PreviousStatus = previousStatus.ToString(),
                ResponseTime = device.ResponseTime,
                LastSeenAt = device.LastSeenAt, 
                LastChecked = device.LastChecked, 
                Timestamp = DateTime.UtcNow,
                Message = $"{device.Hostname} is now {device.Status}. Response Time: {pingResult.ResponseTime}ms, Error: {pingResult.ErrorMessage}"
            };

            await _hubContext.Clients.Group("DeviceMonitoring")
                .SendAsync("DeviceStatusChanged", notification);

            if (device.Status == DeviceStatus.Offline)
            {
                await _hubContext.Clients.Group("DeviceMonitoring")
                    .SendAsync("DeviceAlarm", new
                    {
                        Type = "DEVICE_OFFLINE",
                        Device = device.Hostname,
                        Message = $"⚠️ ALARM: {device.Hostname} ({device.IpAddress}) is OFFLINE!",
                        LastSeen = device.LastSeenAt,
                        Timestamp = DateTime.UtcNow
                    });
            }
        }
    }
}
