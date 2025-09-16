using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using networkmonitor_UI.Dtos;
using System.Net.Http.Headers;

namespace networkmonitor_UI.Controllers
{
    public class LogsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private const string API_BASE_URL = "https://localhost:7259/api";

        public LogsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private bool IsAdmin() => 
            HttpContext.Session.GetString("role")?.Equals("Admin", StringComparison.OrdinalIgnoreCase) == true;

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

        private IActionResult RequireAdmin() => 
            IsAdmin() ? null : RedirectToAction("Recent");

        private async Task<HttpResponseMessage> ApiCall(string endpoint)
        {
            var client = CreateAuthenticatedClient();
            return await client.GetAsync($"{API_BASE_URL}{endpoint}");
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate,
            string eventType,
            int? deviceId,
            int? userId,
            int pageNumber = 1,
            int pageSize = 50)
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            if (authCheck != null) return authCheck;

            var queryParams = new List<string>();
            if (fromDate.HasValue)
                queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");
            if (!string.IsNullOrEmpty(eventType))
                queryParams.Add($"eventType={eventType}");
            if (deviceId.HasValue)
                queryParams.Add($"deviceId={deviceId}");
            if (userId.HasValue)
                queryParams.Add($"userId={userId}");
            queryParams.Add($"pageNumber={pageNumber}");
            queryParams.Add($"pageSize={pageSize}");

            var queryString = string.Join("&", queryParams);
            var response = await ApiCall($"/Logs?{queryString}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<PaginatedResponse<DeviceLogDto>>>(json);
                return View(result?.Data ?? new PaginatedResponse<DeviceLogDto>());
            }

            ViewBag.Error = "Loglar yüklenirken hata oluştu";
            return View(new PaginatedResponse<DeviceLogDto>());
        }

        [HttpGet]
        public async Task<IActionResult> Recent()
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall("/Logs/recent");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceLogDto>>>(json);
                return View(result?.Data ?? new List<DeviceLogDto>());
            }

            ViewBag.Error = "Son loglar yüklenirken hata oluştu";
            return View(new List<DeviceLogDto>());
        }

        [HttpGet]
        public async Task<IActionResult> Device(int deviceId)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall($"/Logs/device/{deviceId}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceLogDto>>>(json);
                return View(result?.Data ?? new List<DeviceLogDto>());
            }

            ViewBag.Error = "Cihaz logları yüklenirken hata oluştu";
            return View(new List<DeviceLogDto>());
        }

        [HttpGet]
        public async Task<IActionResult> User(int userId)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall($"/Logs/user/{userId}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceLogDto>>>(json);
                return View(result?.Data ?? new List<DeviceLogDto>());
            }

            ViewBag.Error = "Kullanıcı logları yüklenirken hata oluştu";
            return View(new List<DeviceLogDto>());
        }

        [HttpGet]
        public async Task<IActionResult> Stats()
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall("/Logs/stats");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<object>>(json);
                return View(result?.Data);
            }

            ViewBag.Error = "Log istatistikleri yüklenirken hata oluştu";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> MyLogs(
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
                return View(result?.Data ?? new List<DeviceLogDto>());
            }

            ViewBag.Error = "Loglar yüklenirken hata oluştu";
            return View(new List<DeviceLogDto>());
        }
    }
}
