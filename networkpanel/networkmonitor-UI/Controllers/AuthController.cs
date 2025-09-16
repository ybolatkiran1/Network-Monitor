using System.Text;
using Microsoft.AspNetCore.Mvc;
using networkmonitor_UI.Dtos;
using Newtonsoft.Json;

namespace networkmonitor_UI.Controllers
{
    public class AuthController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private const string API_BASE_URL = "https://localhost:7259/api/Auth";

        public AuthController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(UserDTOs.LoginDto loginDto)
        {
            var client = _httpClientFactory.CreateClient();
            var jsonData = JsonConvert.SerializeObject(loginDto);
            var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync($"{API_BASE_URL}/login", content);
            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Kullanıcı adı veya şifre hatalı";
                return View();
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<ApiResponse<UserDTOs.LoginResponseDto>>(responseJson);
            
            HttpContext.Session.SetString("token", result.Data.Token);
            
            if (result?.Data?.User != null)
            {
                SetUserSession(result.Data.User);
            }
            else
            {
                await SetUserSessionFromMe(result.Data.Token);
            }
            
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> Register(UserDTOs.CreateUserDto dto)
        {
            var client = _httpClientFactory.CreateClient();
            var jsonData = JsonConvert.SerializeObject(dto);
            var content = new StringContent(jsonData, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{API_BASE_URL}/register", content);
            
            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction("Login");
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var error = JsonConvert.DeserializeObject<ApiResponse<object>>(responseJson);
            ViewBag.Error = string.IsNullOrWhiteSpace(error?.Message) ? "Kayıt başarısız!" : error.Message;
            
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            var token = HttpContext.Session.GetString("token");
            if (!string.IsNullOrEmpty(token))
            {
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                await client.PostAsync($"{API_BASE_URL}/logout", null);
            }

            ClearUserSession();
            return RedirectToAction("Login");
        }

        public async Task<IActionResult> Me()
        {
            var token = HttpContext.Session.GetString("token");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync($"{API_BASE_URL}/me");
            if (!response.IsSuccessStatusCode)
            {
                return RedirectToAction("Login");
            }

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<ApiResponse<UserDTOs.UserDto>>(json);

            return View(result.Data);
        }

        private void SetUserSession(UserDTOs.UserDto user)
        {
            HttpContext.Session.SetString("username", user.Username ?? "");
            HttpContext.Session.SetString("role", user.Role.ToString());
            HttpContext.Session.SetString("email", user.Email ?? "");
        }

        private async Task SetUserSessionFromMe(string token)
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            
            var response = await client.GetAsync($"{API_BASE_URL}/me");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var user = JsonConvert.DeserializeObject<ApiResponse<UserDTOs.UserDto>>(json);
                if (user?.Data != null)
                {
                    SetUserSession(user.Data);
                }
            }
        }

        private void ClearUserSession()
        {
            HttpContext.Session.Remove("token");
            HttpContext.Session.Remove("username");
            HttpContext.Session.Remove("email");
            HttpContext.Session.Remove("role");
        }
    }
}
