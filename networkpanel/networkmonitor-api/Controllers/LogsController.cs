using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Context;
using networkmonitor_api.Dtos;
using networkmonitor_api.Entities;
using networkmonitor_api.Attributes;

namespace networkmonitor_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [JwtAuthorize] 
    public class LogsController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMapper _mapper;

        public LogsController(ApiContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        [HttpGet]
        
        public async Task<ActionResult<ApiResponse<PaginatedResponse<DeviceLogDto>>>> GetLogs(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] LogEventType? eventType,
            [FromQuery] int? deviceId,
            [FromQuery] int? userId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 50)
        {
            var query = _context.DeviceLogs
               .Include(l => l.Device)
               .Include(l => l.User)
               .AsQueryable();

            // Filtreleme
            if (fromDate.HasValue)
                query = query.Where(l => l.Timestamp >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(l => l.Timestamp <= toDate.Value);

            if (eventType.HasValue)
                query = query.Where(l => l.EventType == eventType.Value);

            if (deviceId.HasValue)
                query = query.Where(l => l.DeviceId == deviceId.Value);

            if (userId.HasValue)
                query = query.Where(l => l.UserId == userId.Value);

            // Toplam kayıt sayısı
            var totalCount = await query.CountAsync();

            // Sayfalama ve sıralama
            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // AutoMapper ile doğru mapping
            var logDtos = _mapper.Map<List<DeviceLogDto>>(logs);

            var paginatedResponse = new PaginatedResponse<DeviceLogDto>
            {
                Items = logDtos,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return Ok(ApiResponse<PaginatedResponse<DeviceLogDto>>.SuccessResult(paginatedResponse));
        }

        [HttpGet("recent")]
        public async Task<ActionResult<ApiResponse<List<DeviceLogDto>>>> GetRecentLogs()
        {
            var yesterday = DateTime.UtcNow.AddDays(-1);
            var currentUserId = (int)HttpContext.Items["UserId"];
            var userRole = HttpContext.Items["UserRole"]?.ToString();

            var query = _context.DeviceLogs
                .Include(l => l.Device)
                .Include(l => l.User)
                .Where(l => l.Timestamp >= yesterday);

            if (userRole != "admin")
            {
                query = query.Where(l => l.UserId == currentUserId);
            }

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Take(100)
                .ToListAsync();

            var logDtos = _mapper.Map<List<DeviceLogDto>>(logs);

            return Ok(ApiResponse<List<DeviceLogDto>>.SuccessResult(logDtos));
        }

        [HttpGet("device/{deviceId}")]
        public async Task<ActionResult<ApiResponse<List<DeviceLogDto>>>> GetDeviceLogs(int deviceId)
        {
            var device = await _context.Devices.FindAsync(deviceId);
            if (device == null)
            {
                return NotFound(ApiResponse<List<DeviceLogDto>>.ErrorResult("Cihaz bulunamadı"));
            }

            var currentUserId = (int)HttpContext.Items["UserId"];
            var userRole = HttpContext.Items["UserRole"]?.ToString();

            var query = _context.DeviceLogs
                .Include(l => l.Device)
                .Include(l => l.User)
                .Where(l => l.DeviceId == deviceId);

            if (userRole != "admin")
            {
                var hasAccess = await _context.Devices
                    .AnyAsync(d => d.Id == deviceId && d.CreatedByUserId == currentUserId);
                
                if (!hasAccess)
                {

                    return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Yetkisiz Giriş"));
                }
            }

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Take(50)
                .ToListAsync();

            var logDtos = _mapper.Map<List<DeviceLogDto>>(logs);

            return Ok(ApiResponse<List<DeviceLogDto>>.SuccessResult(logDtos));
        }

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<ApiResponse<List<DeviceLogDto>>>> GetUserLogs(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound(ApiResponse<List<DeviceLogDto>>.ErrorResult("Kullanıcı bulunamadı"));
            }

            var currentUserId = (int)HttpContext.Items["UserId"];
            var userRole = HttpContext.Items["UserRole"]?.ToString();

            if (userRole != "admin" && currentUserId != userId)
            {
                return BadRequest(ApiResponse<DeviceDtos>.ErrorResult("Yetkisiz Giriş"));
            }

            var logs = await _context.DeviceLogs
                .Include(l => l.Device)
                .Include(l => l.User)
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.Timestamp)
                .Take(50)
                .ToListAsync();

            var logDtos = _mapper.Map<List<DeviceLogDto>>(logs);

            return Ok(ApiResponse<List<DeviceLogDto>>.SuccessResult(logDtos));
        }

        [HttpGet("my-logs")]
        public async Task<ActionResult<ApiResponse<List<DeviceLogDto>>>> GetMyLogs(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] LogEventType? eventType)
        {
            var currentUserId = (int)HttpContext.Items["UserId"];
            
            var query = _context.DeviceLogs
                .Include(l => l.Device)
                .Include(l => l.User)
                .Where(l => l.UserId == currentUserId || l.Device.CreatedByUserId == currentUserId);

            // Filtreleme
            if (fromDate.HasValue)
                query = query.Where(l => l.Timestamp >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(l => l.Timestamp <= toDate.Value);

            if (eventType.HasValue)
                query = query.Where(l => l.EventType == eventType.Value);

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Take(100)
                .ToListAsync();

            var logDtos = _mapper.Map<List<DeviceLogDto>>(logs);

            return Ok(ApiResponse<List<DeviceLogDto>>.SuccessResult(logDtos));
        }

        // GET: api/logs/stats - Log istatistikleri
        [HttpGet("stats")]
        public async Task<ActionResult<ApiResponse<object>>> GetLogStats()
        {
            var today = DateTime.UtcNow.Date;
            var thisWeek = DateTime.UtcNow.AddDays(-7);

            var stats = new
            {
                TotalLogs = await _context.DeviceLogs.CountAsync(),
                TodayLogs = await _context.DeviceLogs.CountAsync(l => l.Timestamp >= today),
                WeekLogs = await _context.DeviceLogs.CountAsync(l => l.Timestamp >= thisWeek),

                DeviceOfflineToday = await _context.DeviceLogs
                    .CountAsync(l => l.Timestamp >= today && l.EventType == LogEventType.DeviceOffline),

                UserLogins = await _context.DeviceLogs
                    .CountAsync(l => l.Timestamp >= today && l.EventType == LogEventType.UserLogin),

                EventTypeCounts = await _context.DeviceLogs
                    .Where(l => l.Timestamp >= thisWeek)
                    .GroupBy(l => l.EventType)
                    .Select(g => new {
                        EventType = g.Key.ToString(),
                        Count = g.Count()
                    })
                    .ToListAsync()
            };

            return Ok(ApiResponse<object>.SuccessResult(stats));
        }

        // POST: api/logs - Manuel log ekleme (admin için)
        [HttpPost]
        [JwtAuthorize("admin")] // Sadece admin manuel log ekleyebilir
        public async Task<ActionResult<ApiResponse<DeviceLogDto>>> CreateLog(CreateLogDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<DeviceLogDto>.ErrorResult("Geçersiz veri"));
            }

            var log = new DeviceLog
            {
                DeviceId = createDto.DeviceId,
                EventType = createDto.EventType,
                Details = createDto.Details,
                UserId = createDto.UserId,
                Timestamp = DateTime.UtcNow
            };

            _context.DeviceLogs.Add(log);
            await _context.SaveChangesAsync();

            // Include relations için yeniden yükle
            var savedLog = await _context.DeviceLogs
                .Include(l => l.Device)
                .Include(l => l.User)
                .FirstAsync(l => l.Id == log.Id);

            var logDto = _mapper.Map<DeviceLogDto>(savedLog);

            return CreatedAtAction(nameof(GetLogs), new { id = log.Id },
                ApiResponse<DeviceLogDto>.SuccessResult(logDto, "Log kaydedildi"));
        }
    }
}