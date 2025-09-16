using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Attributes;
using networkmonitor_api.Context;
using networkmonitor_api.Dtos;
using networkmonitor_api.Entities;
using networkmonitor_api.Services;
using static networkmonitor_api.Dtos.UserDTOs;

namespace networkmonitor_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMapper _mapper;

        public UsersController(ApiContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }
        [HttpGet]
        [JwtAuthorize("Admin")]
        public async Task<ActionResult<ApiResponse<List<UserDto>>>>GetUsers()
        {
            var users = await _context.Users.ToListAsync();
            var userDtos = _mapper.Map<List<UserDto>>(users);
            return Ok (ApiResponse<List<UserDto>>.SuccessResult(userDtos));
        }
        [HttpGet("{id}")]
        [JwtAuthorize("Admin")]
        public async Task<ActionResult<ApiResponse<UserDto>>> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(ApiResponse<UserDto>.ErrorResult("Kullanıcı Bulunamadı"));
            }
            var userDto = _mapper.Map<UserDto>(user);
            return Ok(ApiResponse<UserDto>.SuccessResult(userDto));
        }
        [HttpPost()]
        [JwtAuthorize("Admin")]
        public async Task<ActionResult<ApiResponse<UserDto>>> PostUser(CreateUserDto createDto)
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
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var userDto = _mapper.Map<UserDto>(user);

            return CreatedAtAction(nameof(GetUser),new {id=user.Id},
                ApiResponse<UserDto>.SuccessResult(userDto, "Kullanıcı başarıyla oluşturuldu"));
        }
    
        [HttpPut("{id}")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<UserDto>>> PutUser(int id, UpdateUserDto updateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<UserDto>.ErrorResult("Geçersiz veri"));
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(ApiResponse<    UserDto>.ErrorResult("Kullanıcı bulunamadı"));
            }

            // Email kontrolü (başka kullanıcıda var mı?)
            if (await _context.Users.AnyAsync(u => u.Email == updateDto.Email && u.Id != id))
            {
                return BadRequest(ApiResponse<UserDto>.ErrorResult("Bu e-posta adresi başka kullanıcıda mevcut!"));
            }

            user.Email = updateDto.Email;
            user.Role = updateDto.Role;

            await _context.SaveChangesAsync();

            var userDto = _mapper.Map<UserDto>(user);
            return Ok(ApiResponse<UserDto>.SuccessResult(userDto, "Kullanıcı başarıyla güncellendi"));
        }
        [HttpPost("{id}/change-password")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<object>>> ChangePassword(int id, ChangePasswordDto changeDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Geçersiz veri"));
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(ApiResponse<object>.ErrorResult("Kullanıcı bulunamadı"));
            }

            if (!BCrypt.Net.BCrypt.Verify(changeDto.CurrentPassword, user.PasswordHash))
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Mevcut şifre yanlış!"));
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changeDto.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse<object>.SuccessResult(null, "Şifre başarıyla değiştirildi"));
        }

        [HttpDelete("{id}")]
        [JwtAuthorize("Admin")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteUser(int id)
        {
            try
            {
                Console.WriteLine($"DeleteUser called with ID: {id}");
                
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    Console.WriteLine("User not found");
                    return NotFound(ApiResponse<object>.ErrorResult("Kullanıcı bulunamadı"));
                }

                Console.WriteLine($"Found user: {user.Username}");

                // Kendini silmeye çalışıyorsa engelle - güvenli şekilde
                try
                {
                    var authHeader = Request.Headers["Authorization"].FirstOrDefault();
                    Console.WriteLine($"Auth header: {authHeader}");
                    
                    if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                    {
                        var token = authHeader.Substring("Bearer ".Length);
                        Console.WriteLine($"Token: {token}");
                        
                        var jwtService = HttpContext.RequestServices.GetService<IJWTService>();
                        if (jwtService != null)
                        {
                            var currentUserId = jwtService.GetUserIdFromToken(token);
                            Console.WriteLine($"Current user ID from token: {currentUserId}");
                            
                            if (currentUserId == id)
                            {
                                Console.WriteLine("User trying to delete themselves");
                                return BadRequest(ApiResponse<object>.ErrorResult("Kendinizi silemezsiniz!"));
                            }
                        }
                        else
                        {
                            Console.WriteLine("JWTService is null");
                        }
                    }
                    else
                    {
                        Console.WriteLine("No valid auth header found");
                    }
                }
                catch (Exception jwtEx)
                {
                    // JWT hatası olsa bile devam et, sadece log'la
                    Console.WriteLine($"JWT Error in DeleteUser: {jwtEx.Message}");
                    Console.WriteLine($"JWT StackTrace: {jwtEx.StackTrace}");
                }

                // Önce ilişkili DeviceLog'ları sil (UserId foreign key)
                Console.WriteLine("Deleting related device logs...");
                var relatedLogs = await _context.DeviceLogs.Where(dl => dl.UserId == id).ToListAsync();
                if (relatedLogs.Any())
                {
                    Console.WriteLine($"Found {relatedLogs.Count} related device logs");
                    _context.DeviceLogs.RemoveRange(relatedLogs);
                }

                // Sonra ilişkili Device'ları sil (CreatedByUserId foreign key)
                Console.WriteLine("Deleting related devices...");
                var relatedDevices = await _context.Devices.Where(d => d.CreatedByUserId == id).ToListAsync();
                if (relatedDevices.Any())
                {
                    Console.WriteLine($"Found {relatedDevices.Count} related devices");
                    
                    // Bu device'lara ait log'ları da sil
                    var deviceIds = relatedDevices.Select(d => d.Id).ToList();
                    var deviceLogs = await _context.DeviceLogs.Where(dl => deviceIds.Contains(dl.DeviceId.Value)).ToListAsync();
                    if (deviceLogs.Any())
                    {
                        Console.WriteLine($"Found {deviceLogs.Count} device logs for related devices");
                        _context.DeviceLogs.RemoveRange(deviceLogs);
                    }
                    
                    _context.Devices.RemoveRange(relatedDevices);
                }

                Console.WriteLine("Removing user from context");
                _context.Users.Remove(user);
                
                Console.WriteLine("Saving changes");
                await _context.SaveChangesAsync();

                Console.WriteLine("User deleted successfully");
                return Ok(ApiResponse<object>.SuccessResult(null, "Kullanıcı başarıyla silindi"));
            }
            catch (Exception ex)
            {
                // Hata loglama
                Console.WriteLine($"DeleteUser Error: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                return StatusCode(500, ApiResponse<object>.ErrorResult($"Sunucu hatası: {ex.Message}"));
            }
        }
    }



}
