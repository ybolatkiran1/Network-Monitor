using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using networkmonitor_UI.Dtos;
using System.Net.Http.Headers;
using System.Text;

namespace networkmonitor_UI.Controllers
{
    public class DevicesController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private const string API_BASE_URL = "https://localhost:7259/api/Devices";

        public DevicesController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> MyDevice()
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync($"{API_BASE_URL}/user");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceDtos>>>(json);
                return View(result?.Data ?? new List<DeviceDtos>());
            }

            ViewBag.Error = "Cihazlar yüklenirken hata oluştu";
            return View(new List<DeviceDtos>());
        }

        [HttpGet]
        public async Task<IActionResult> Devices()
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(API_BASE_URL);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<DeviceDtos>>>(json);
                return View(result?.Data ?? new List<DeviceDtos>());
            }

            ViewBag.Error = "Cihazlar yüklenirken hata oluştu";
            return View(new List<DeviceDtos>());
        }

        [HttpGet]
        public IActionResult Create()
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateDeviceDto createDto)
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var jsonData = JsonConvert.SerializeObject(createDto);
            var content = new StringContent(jsonData, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(API_BASE_URL, content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Cihaz başarıyla eklendi";
                return RedirectToAction("MyDevice", "Devices");
            }

            var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
            ViewBag.Error = string.IsNullOrWhiteSpace(error?.Message) ? "Cihaz eklenirken hata oluştu" : error.Message;
            return View(createDto);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync($"{API_BASE_URL}/{id}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<DeviceDtos>>(json);
                if (result?.Data != null)
                {
                    var updateDto = new UpdateDeviceDto
                    {
                        IpAddress = result.Data.IpAddress,
                        Hostname = result.Data.Hostname,
                        Description = result.Data.Description,
                        IsActive = result.Data.IsActive
                    };
                    return View(updateDto);
                }
            }

            ViewBag.Error = "Cihaz bulunamadı";
            return RedirectToAction("MyDevice", "Devices");
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, UpdateDeviceDto updateDto)
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var jsonData = JsonConvert.SerializeObject(updateDto);
            var content = new StringContent(jsonData, Encoding.UTF8, "application/json");

            var response = await client.PutAsync($"{API_BASE_URL}/{id}", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Cihaz başarıyla güncellendi";
                return RedirectToAction("MyDevice", "Devices");
            }

            var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
            ViewBag.Error = string.IsNullOrWhiteSpace(error?.Message) ? "Cihaz güncellenirken hata oluştu" : error.Message;
            return View(updateDto);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.DeleteAsync($"{API_BASE_URL}/{id}");
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Cihaz başarıyla silindi";
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
                TempData["Error"] = string.IsNullOrWhiteSpace(error?.Message) ? "Cihaz silinirken hata oluştu" : error.Message;
            }

            var referer = Request.Headers["Referer"].ToString();
            return referer.Contains("/Devices/Devices") 
                ? RedirectToAction("Devices", "Devices") 
                : RedirectToAction("MyDevice", "Devices");
        }

        [HttpPost]
        public async Task<IActionResult> Ping(int id)
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Auth");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.PostAsync($"{API_BASE_URL}/{id}/ping", null);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
                TempData["Success"] = result?.Message ?? "Ping testi başarılı";
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
                TempData["Error"] = string.IsNullOrWhiteSpace(error?.Message) ? "Ping testi başarısız" : error.Message;
            }

            return RedirectToAction("MyDevice", "Devices");
        }
    }
}
