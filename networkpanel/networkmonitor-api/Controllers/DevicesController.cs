using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Context;
using networkmonitor_api.Dtos;
using networkmonitor_api.Entities;
using networkmonitor_api.Attributes;
using networkmonitor_api.Services;

namespace networkmonitor_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DevicesController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMapper _mapper;
        private readonly IJWTService _jwtService;
        private readonly IPingService _pingService;
        public DevicesController(ApiContext context, IMapper mapper,IJWTService jWTService,IPingService pingService)
        {
            _context = context;
            _mapper = mapper;
            _jwtService = jWTService;
            _pingService = pingService;
        }

        [HttpGet]
        [JwtAuthorize("Admin")]
        public async Task<ActionResult<ApiResponse<List<DeviceDtos>>>> GetDevices()
        {
            var devices = await _context.Devices
                .Include(d => d.CreatedByUser)
                .ToListAsync();
            var deviceDtos = _mapper.Map<List<DeviceDtos>>(devices);
            return Ok(ApiResponse<List<DeviceDtos>>.SuccessResult(deviceDtos));
        }

        [HttpGet("user")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<List<DeviceDtos>>>> GetDevicesUser()
        {
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            var userId = _jwtService.GetUserIdFromToken(token);
            var userRole = _jwtService.GetUserRoleFromToken(token);

            List<Device> devices;
            devices = await _context.Devices
                .Where(d => d.CreatedByUserId == userId)
                .ToListAsync();

            var deviceDtos = _mapper.Map<List<DeviceDtos>>(devices);
            return Ok(ApiResponse<List<DeviceDtos>>.SuccessResult(deviceDtos));
        }

        [HttpGet("{id}")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<DeviceDtos>>> GetDevice(int id)
        {
            var device = await _context.Devices.FindAsync(id);
            if (device == null)
            {
                return NotFound(ApiResponse<DeviceDtos>.ErrorResult("Cihaz Bulunamadı"));
            }

            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            var userId = _jwtService.GetUserIdFromToken(token);
            var userRole = _jwtService.GetUserRoleFromToken(token);

            if (userRole != "Admin" && device.CreatedByUserId != userId)
            {
                return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Yetkisiz Giriş"));
            }

            var deviceDto = _mapper.Map<DeviceDtos>(device);
            return Ok(ApiResponse<DeviceDtos>.SuccessResult(deviceDto));
        }

        [HttpPost]
        [JwtAuthorize("User", "Admin")]
        public async Task<ActionResult<ApiResponse<DeviceDtos>>> PostDevice(CreateDeviceDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Geçersiz veri"));
            }
            if (await _context.Devices.AnyAsync(d => d.IpAddress == createDto.IpAddress))
            {
                return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Bu IP adresi zaten mevcut!"));
            }

            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            var userId = _jwtService.GetUserIdFromToken(token);

            var device = _mapper.Map<Device>(createDto);
            device.CreatedByUserId = userId;

            _context.Devices.Add(device);
            await _context.SaveChangesAsync();
            var deviceDto = _mapper.Map<DeviceDtos>(device);
            return CreatedAtAction(nameof(GetDevice), new { id = device.Id },
                ApiResponse<DeviceDtos>.SuccessResult(deviceDto, "Cihaz başarıyla eklendi"));
        }

        [HttpPut("{id}")]
        [JwtAuthorize]
        public async Task<ActionResult<ApiResponse<DeviceDtos>>> PutDevice(int id, UpdateDeviceDto updateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Geçersiz veri"));
            }

            var device = await _context.Devices.FindAsync(id);
            if (device == null)
            {
                return NotFound(ApiResponse<DeviceDtos>.ErrorResult("Cihaz bulunamadı"));
            }

            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            var userId = _jwtService.GetUserIdFromToken(token);
            var userRole = _jwtService.GetUserRoleFromToken(token);

            if (userRole != "Admin" && device.CreatedByUserId != userId)
            {
                return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Yetkisiz Giriş"));
            }

            _mapper.Map(updateDto, device);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DeviceExists(id))
                {
                    return NotFound(ApiResponse<DeviceDtos>.ErrorResult("Cihaz bulunamadı"));
                }
                else
                {
                    throw;
                }
            }

            var deviceDto = _mapper.Map<DeviceDtos>(device);
            return Ok(ApiResponse<DeviceDtos>.SuccessResult(deviceDto, "Cihaz başarıyla güncellendi"));
        }

        private bool DeviceExists(int id)
        {
            return _context.Devices.Any(e => e.Id == id);
        }
        [HttpDelete("{id}")]
        [JwtAuthorize("User", "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDevice(int id)
        {
            try
            {
                var device = await _context.Devices.FindAsync(id);
                if (device == null)
                {
                    return NotFound(ApiResponse<object>.ErrorResult("Cihaz bulunamadı"));
                }

                // Yetki kontrolü
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                var userId = _jwtService.GetUserIdFromToken(token);
                var userRole = _jwtService.GetUserRoleFromToken(token);

                if (userRole != "Admin" && device.CreatedByUserId != userId)
                {
                    return BadRequest(ApiResponse<object>.ErrorResult("Bu cihazı silme yetkiniz yok!"));
                }

                // Önce cihaza ait log'ları sil
                Console.WriteLine($"Deleting device logs for device ID: {id}");
                var deviceLogs = await _context.DeviceLogs.Where(dl => dl.DeviceId == id).ToListAsync();
                if (deviceLogs.Any())
                {
                    Console.WriteLine($"Found {deviceLogs.Count} device logs to delete");
                    _context.DeviceLogs.RemoveRange(deviceLogs);
                }

                // Sonra cihazı sil
                Console.WriteLine("Removing device from context");
                _context.Devices.Remove(device);
                
                Console.WriteLine("Saving changes");
                await _context.SaveChangesAsync();

                Console.WriteLine("Device deleted successfully");
                return Ok(ApiResponse<object>.SuccessResult(null, "Cihaz başarıyla silindi"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DeleteDevice Error: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                return StatusCode(500, ApiResponse<object>.ErrorResult($"Sunucu hatası: {ex.Message}"));
            }
        }

        [HttpPost("{id}/ping")]
        [JwtAuthorize("User", "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> PingDevice(int id)
        {
            var device = await _context.Devices.FindAsync(id);
            if (device == null)
            {
                return NotFound(ApiResponse<object>.ErrorResult("Cihaz bulunamadı"));
            }

            try
            {
                
                var pingService = HttpContext.RequestServices.GetService<IPingService>();
                if (pingService == null)
                {
                    return StatusCode(500, ApiResponse<object>.ErrorResult("Ping servisi mevcut değil"));
                }

                var pingResult = await pingService.PingDeviceWithDetailsAsync(device.IpAddress);
                
                var result = new
                {
                    DeviceId = device.Id,
                    Hostname = device.Hostname,
                    IpAddress = device.IpAddress,
                    IsOnline = pingResult.IsOnline,
                    ResponseTime = pingResult.ResponseTime,
                    Status = pingResult.Status,
                    ErrorMessage = pingResult.ErrorMessage,
                    CheckedAt = pingResult.CheckedAt
                };

                return Ok(ApiResponse<object>.SuccessResult(result, $"Ping testi tamamlandı: {pingResult.Status}"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<object>.ErrorResult($"Ping testi sırasında hata: {ex.Message}"));
            }
        }
    }
}

