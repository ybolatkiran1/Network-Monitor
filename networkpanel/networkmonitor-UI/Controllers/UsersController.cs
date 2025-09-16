using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using networkmonitor_UI.Dtos;
using networkmonitor_UI.Entities;
using networkmonitor_UI.Extensions;
using System.Net.Http.Headers;
using System.Text;

namespace networkmonitor_UI.Controllers
{
    public class UsersController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private const string API_BASE_URL = "https://localhost:7259/api";

        public UsersController(IHttpClientFactory httpClientFactory)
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

        private async Task<UserDTOs.UserDto> GetCurrentUser()
        {
            var client = CreateAuthenticatedClient();
            var response = await client.GetAsync($"{API_BASE_URL}/Auth/me");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<UserDTOs.UserDto>>(json);
                return result?.Data;
            }
            return null;
        }

        private IActionResult RequireAuth() => 
            IsAuthenticated() ? null : RedirectToAction("Login", "Auth");

        private IActionResult RequireAdmin() => 
            IsAdmin() ? null : RedirectToAction("Index", "Home");

        private async Task<HttpResponseMessage> ApiCall(string endpoint, object data = null, HttpMethod method = null)
        {
            var client = CreateAuthenticatedClient();
            var request = new HttpRequestMessage(method ?? HttpMethod.Get, $"{API_BASE_URL}{endpoint}");
            
            if (data != null)
            {
                var jsonData = JsonConvert.SerializeObject(data);
                request.Content = new StringContent(jsonData, Encoding.UTF8, "application/json");
            }
            
            return await client.SendAsync(request);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall("/Users");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<List<UserDTOs.UserDto>>>(json);
                return View(result?.Data ?? new List<UserDTOs.UserDto>());
            }

            ViewBag.Error = "Kullanıcılar yüklenirken hata oluştu";
            return View(new List<UserDTOs.UserDto>());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall($"/Users/{id}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<UserDTOs.UserDto>>(json);
                return View(result?.Data);
            }

            ViewBag.Error = "Kullanıcı bulunamadı";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Create()
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            return authCheck ?? View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(UserDTOs.CreateUserDto createDto)
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall("/Users", createDto, HttpMethod.Post);
            
            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Kullanıcı başarıyla oluşturuldu";
                return RedirectToAction(nameof(Index));
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
            ViewBag.Error = string.IsNullOrWhiteSpace(error?.Message) ? "Kullanıcı oluşturulurken hata oluştu" : error.Message;
            return View(createDto);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall($"/Users/{id}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse<UserDTOs.UserDto>>(json);
                if (result?.Data != null)
                {
                    var updateDto = new UserDTOs.UpdateUserDto
                    {
                        Email = result.Data.Email,
                        Role = result.Data.Role
                    };
                    ViewBag.UserId = id;
                    return View(updateDto);
                }
            }

            ViewBag.Error = "Kullanıcı bulunamadı";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, UserDTOs.UpdateUserDto updateDto)
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall($"/Users/{id}", updateDto, HttpMethod.Put);
            
            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Kullanıcı başarıyla güncellendi";
                return RedirectToAction(nameof(Index));
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
            ViewBag.Error = string.IsNullOrWhiteSpace(error?.Message) ? "Kullanıcı güncellenirken hata oluştu" : error.Message;
            return View(updateDto);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var authCheck = RequireAdmin() ?? RequireAuth();
            if (authCheck != null) return authCheck;

            var response = await ApiCall($"/Users/{id}", method: HttpMethod.Delete);
            
            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Kullanıcı başarıyla silindi";
            }
            else
            {
                var responseJson = await response.Content.ReadAsStringAsync();
                var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
                TempData["Error"] = string.IsNullOrWhiteSpace(error?.Message) ? "Kullanıcı silinirken hata oluştu" : error.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var currentUser = await GetCurrentUser();
            if (currentUser == null) return RedirectToAction("Login", "Auth");

            var profileDto = new UserDTOs.UpdateUserDto
            {
                Email = currentUser.Email,
                Role = currentUser.Role
            };
            
            ViewBag.CurrentUser = currentUser;
            return View(profileDto);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(UserDTOs.UpdateUserDto updateDto)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var currentUser = await GetCurrentUser();
            if (currentUser == null) return RedirectToAction("Login", "Auth");

            HttpContext.Session.SetString("email", updateDto.Email);

            var updateData = new UserDTOs.UpdateUserDto
            {
                Email = updateDto.Email,
                Role = currentUser.Role 
            };

            var response = await ApiCall($"/Users/{currentUser.Id}", updateData, HttpMethod.Put);
            
            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Profil bilgileri başarıyla güncellendi";
            }
            else
            {
                var responseJson = await response.Content.ReadAsStringAsync();
                var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
                TempData["Error"] = string.IsNullOrWhiteSpace(error?.Message) ? "Profil güncellenirken hata oluştu" : error.Message;
            }

            return RedirectToAction(nameof(Profile));
        }

        [HttpGet]
        public IActionResult ChangeMyPassword()
        {
            var authCheck = RequireAuth();
            return authCheck ?? View(new UserDTOs.ChangePasswordDto());
        }

        [HttpPost]
        public async Task<IActionResult> ChangeMyPassword(UserDTOs.ChangePasswordDto changeDto)
        {
            var authCheck = RequireAuth();
            if (authCheck != null) return authCheck;

            var currentUser = await GetCurrentUser();
            if (currentUser == null) return RedirectToAction("Login", "Auth");

            var response = await ApiCall($"/Users/{currentUser.Id}/change-password", changeDto, HttpMethod.Post);
            
            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Şifre başarıyla değiştirildi";
                return RedirectToAction(nameof(Profile));
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
            ViewBag.Error = string.IsNullOrWhiteSpace(error?.Message) ? "Şifre değiştirilirken hata oluştu" : error.Message;
            
            return View(changeDto);
        }
    }
}



