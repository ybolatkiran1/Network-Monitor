using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using networkmonitor_UI.Dtos;
using System.Net.Http.Headers;

namespace networkmonitor_UI.Controllers
{
    public class MonitoringController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public MonitoringController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Auth");
            }

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var response = await client.GetAsync("https://localhost:7259/api/Devices/user");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceDtos>>>(json);
                    var devices = result?.Data ?? new List<DeviceDtos>();

                    return View(devices);
                }
                else
                {
                    ViewBag.Error = "Cihazlar yüklenirken hata oluştu";
                    return View(new List<DeviceDtos>());
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Hata: {ex.Message}";
                return View(new List<DeviceDtos>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> DeviceStatus()
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Auth");
            }

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var response = await client.GetAsync("https://localhost:7259/api/Devices/user");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceDtos>>>(json);
                    var devices = result?.Data ?? new List<DeviceDtos>();

                    var statusData = devices.Select(d => new
                    {
                        Id = d.Id,
                        Hostname = d.Hostname,
                        IpAddress = d.IpAddress,
                        Status = d.Status.ToString(),
                        StatusText = d.StatusText,
                        ResponseTime = d.ResponseTime,
                        LastSeenAt = d.LastSeenAt
                    }).ToList();

                    return Json(statusData);
                }
                else
                {
                    return Json(new { error = "Cihaz durumu alınamadı" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }
    }
}
