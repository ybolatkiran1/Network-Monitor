using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Context;
using networkmonitor_api.Dtos;
using networkmonitor_api.Entities;
using networkmonitor_api.Services;
using networkmonitor_api.Attributes;
using static networkmonitor_api.Dtos.UserDTOs;

namespace networkmonitor_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMapper _mapper;
        private readonly IJWTService _jwtService;

        public AuthController(ApiContext context, IMapper mapper, IJWTService jwtService)
        {
            _context = context;
            _mapper = mapper;
            _jwtService = jwtService;
        }
        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login(LoginDto loginDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<LoginResponseDto>.ErrorResult("Geçersiz Veri"));
            }
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loginDto.Username);
            if (user == null)
            {
                return BadRequest(ApiResponse<LoginResponseDto>.ErrorResult("Kullanıcı adı veya şifre hatalı"));
            }
            if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
            {
                return BadRequest(ApiResponse<LoginResponseDto>.ErrorResult("Kullanıcı adı veya şifre hatalı"));
            }
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            var userDto=_mapper.Map<UserDto>(user);
            var token = _jwtService.GenerateToken(user);
            var loginResponse = new LoginResponseDto
            {
                Token = token,
                User=userDto,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
            await LogUserAction(user.Id, LogEventType.UserLogin, "Kullanıcı Giriş Yaptı");
            return Ok(ApiResponse<LoginResponseDto>.SuccessResult(loginResponse,"Başarılı Giriş"));

        }
        private async Task LogUserAction(int userId,LogEventType logEventType, string details)
        {
            var log = new DeviceLog
            {
                UserId = userId,
                EventType = logEventType,
                Timestamp = DateTime.UtcNow,
                Details = details,
                DeviceId = null, // 
                Device = null
            };

            _context.DeviceLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        [HttpPost("logout")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<object>>> Logout()
        {
            var userId = (int)HttpContext.Items["UserId"];
            await LogUserAction(userId, LogEventType.UserLogout, "Kullanıcı çıkış yaptı");
            return Ok(ApiResponse<object>.SuccessResult(null, "Çıkış başarılı"));
        }
        [HttpGet("me")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<UserDto>>> GetCurrentUser()
        {
            var userId = (int)HttpContext.Items["UserId"];
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound(ApiResponse<UserDto>.ErrorResult("Kullanıcı bulunamadı"));
            }

            var userDto = _mapper.Map<UserDto>(user);
            return Ok(ApiResponse<UserDto>.SuccessResult(userDto));
        }

        
        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse<UserDto>>> Register(CreateUserDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<UserDto>.ErrorResult("Geçersiz veri"));
            }

            if (await _context.Users.AnyAsync(u => u.Username == createDto.Username))
            {
                return BadRequest(ApiResponse<UserDto>.ErrorResult("Bu kullanıcı adı zaten mevcut!"));
            }

            if (await _context.Users.AnyAsync(u => u.Email == createDto.Email))
            {
                return BadRequest(ApiResponse<UserDto>.ErrorResult("Bu e-posta adresi zaten mevcut!"));
            }

            var user = _mapper.Map<User>(createDto);
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(createDto.Password);
            user.Role = UserRole.User;
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var userDto = _mapper.Map<UserDto>(user);

            return CreatedAtAction("GetCurrentUser",
                ApiResponse<UserDto>.SuccessResult(userDto, "Hesap başarıyla oluşturuldu"));
        }
    }
}
