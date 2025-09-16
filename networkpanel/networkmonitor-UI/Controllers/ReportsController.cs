using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using networkmonitor_UI.Dtos;
using System.Net.Http.Headers;

namespace networkmonitor_UI.Controllers
{
    public class ReportsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private const string API_BASE_URL = "https://localhost:7259/api";

        public ReportsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private bool IsAuthenticated() => 
            !string.IsNullOrEmpty(HttpContext.Session.GetString("token"));

        private HttpClient CreateAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", HttpContext.Session.GetString("token"));
            return client;
        }

        private IActionResult RequireAuth() => 
            IsAuthenticated() ? null : RedirectToAction("Login", "Auth");

        private async Task<HttpResponseMessage> ApiCall(string endpoint)
        {
            var client = CreateAuthenticatedClient();
            return await client.GetAsync($"{API_BASE_URL}{endpoint}");
        }

        [HttpGet]
        public IActionResult Index()
        {
            var authCheck = RequireAuth();
            return authCheck ?? View();
        }

        [HttpGet]
        public async Task<IActionResult> ExportLogsToExcel(
            DateTime? fromDate,
            DateTime? toDate)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var queryParams = new List<string>();
            if (fromDate.HasValue)
                queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            var queryString = string.Join("&", queryParams);
            var response = await ApiCall($"/Reports/export/excel?{queryString}");

            if (response.IsSuccessStatusCode)
            {
                var fileName = $"LogRaporu_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.xlsx";
                var content = await response.Content.ReadAsByteArrayAsync();
                
                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }

            TempData["Error"] = "Excel raporu oluşturulurken hata oluştu";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> DeviceStatusReport()
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall("/Devices/user");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceDtos>>>(json);
                var devices = result?.Data ?? new List<DeviceDtos>();

                var reportData = new
                {
                    TotalDevices = devices.Count,
                    OnlineDevices = devices.Count(d => d.Status == Entities.DeviceStatus.Online),
                    OfflineDevices = devices.Count(d => d.Status == Entities.DeviceStatus.Offline),
                    UnknownDevices = devices.Count(d => d.Status == Entities.DeviceStatus.Unknown),
                    Devices = devices
                };

                return View(reportData);
            }

            ViewBag.Error = "Cihaz durumu raporu yüklenirken hata oluştu";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> UserActivityReport()
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall("/Logs/recent");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceLogDto>>>(json);
                var logs = result?.Data ?? new List<DeviceLogDto>();

                var reportData = new
                {
                    TotalLogs = logs.Count,
                    UserLogins = logs.Count(l => l.EventType == Entities.LogEventType.UserLogin),
                    UserLogouts = logs.Count(l => l.EventType == Entities.LogEventType.UserLogout),
                    DeviceEvents = logs.Count(l => l.EventType == Entities.LogEventType.DeviceOnline || 
                                                l.EventType == Entities.LogEventType.DeviceOffline),
                    RecentActivity = logs.Take(20).ToList()
                };

                return View(reportData);
            }

            ViewBag.Error = "Kullanıcı aktivite raporu yüklenirken hata oluştu";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ExportMyLogsToExcel(
            DateTime? fromDate,
            DateTime? toDate,
            string eventType)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var queryParams = new List<string>();
            if (fromDate.HasValue)
                queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");
            if (!string.IsNullOrEmpty(eventType))
                queryParams.Add($"eventType={eventType}");

            var queryString = queryParams.Any() ? $"?{string.Join("&", queryParams)}" : "";
            var response = await ApiCall($"/Logs/my-logs{queryString}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceLogDto>>>(json);
                var logs = result?.Data ?? new List<DeviceLogDto>();

                var csvContent = "Tarih,Olay Tipi,Detay,Cihaz,Kullanıcı,IP Adresi\n";
                
                foreach (var log in logs)
                {
                    var eventTypeText = log.EventType switch
                    {
                        Entities.LogEventType.DeviceOnline => "Çevrimiçi",
                        Entities.LogEventType.DeviceOffline => "Çevrimdışı",
                        Entities.LogEventType.UserLogin => "Giriş",
                        Entities.LogEventType.UserLogout => "Çıkış",
                        Entities.LogEventType.DeviceAdded => "Eklendi",
                        Entities.LogEventType.DeviceUpdated => "Güncellendi",
                        Entities.LogEventType.DeviceDeleted => "Silindi",
                        Entities.LogEventType.DevicePing => "Ping",
                        _ => "Bilinmeyen"
                    };

                    csvContent += $"\"{log.Timestamp:dd.MM.yyyy HH:mm:ss}\",\"{eventTypeText}\",\"{log.Details}\",\"{log.DeviceHostname}\",\"{log.Username}\",\"{log.DeviceIpAddress}\"\n";
                }

                var fileName = $"BenimLoglarim_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.csv";
                var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                
                return File(bytes, "text/csv", fileName);
            }

            TempData["Error"] = "Excel raporu oluşturulurken hata oluştu";
            return RedirectToAction(nameof(Index));
        }
    }
}
