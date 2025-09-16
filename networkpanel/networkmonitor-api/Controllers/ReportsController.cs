using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using networkmonitor_api.Context;
using networkmonitor_api.Entities;
using networkmonitor_api.Attributes;
using OfficeOpenXml;

namespace networkmonitor_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(ApiContext context, ILogger<ReportsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("export/excel")]
        [JwtAuthorize]
        public async Task<IActionResult> ExportLogsToExcel(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            try
            {
                var from = fromDate ?? DateTime.UtcNow.AddDays(-30);
                var to = toDate ?? DateTime.UtcNow;

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Log Raporu");

                worksheet.Cells[1, 1].Value = "Tarih";
                worksheet.Cells[1, 2].Value = "Olay Tipi";
                worksheet.Cells[1, 3].Value = "Cihaz";
                worksheet.Cells[1, 4].Value = "Kullanıcı";
                worksheet.Cells[1, 5].Value = "Detaylar";

                using (var range = worksheet.Cells[1, 1, 1, 5])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                }

                var logs = await _context.DeviceLogs
                    .Where(l => l.Timestamp >= from && l.Timestamp <= to)
                    .Include(l => l.Device)
                    .Include(l => l.User)
                    .OrderByDescending(l => l.Timestamp)
                    .ToListAsync();

                for (int i = 0; i < logs.Count; i++)
                {
                    var row = i + 2;
                    var log = logs[i];

                    worksheet.Cells[row, 1].Value = log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 2].Value = GetEventTypeText(log.EventType);
                    worksheet.Cells[row, 3].Value = log.Device?.Hostname ?? "N/A";
                    worksheet.Cells[row, 4].Value = log.User?.Username ?? "Sistem";
                    worksheet.Cells[row, 5].Value = log.Details;
                }

                worksheet.Cells.AutoFitColumns();

                var fileName = $"LogRaporu_{from:yyyyMMdd}_{to:yyyyMMdd}.xlsx";
                var content = package.GetAsByteArray();

                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Excel export sırasında hata oluştu");
                return StatusCode(500, "Excel export sırasında hata oluştu");
            }
        }

        private string GetEventTypeText(LogEventType eventType)
        {
            return eventType switch
            {
                LogEventType.DeviceOnline => "Cihaz Çevrimiçi",
                LogEventType.DeviceOffline => "Cihaz Çevrimdışı",
                LogEventType.DeviceAdded => "Cihaz Eklendi",
                LogEventType.DeviceUpdated => "Cihaz Güncellendi",
                LogEventType.DeviceDeleted => "Cihaz Silindi",
                LogEventType.UserLogin => "Kullanıcı Girişi",
                LogEventType.UserLogout => "Kullanıcı Çıkışı",
                _ => "Bilinmeyen Olay"
            };
        }
    }
    }
