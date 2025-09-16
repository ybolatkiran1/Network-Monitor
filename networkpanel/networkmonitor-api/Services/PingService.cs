using System.Net.NetworkInformation;
using System.Net;
using System.Text.RegularExpressions;

namespace networkmonitor_api.Services
{
    public interface IPingService
    {
        Task<bool> PingDeviceAsync(string ipAddress, int timeout = 2000);
        Task<PingResult> PingDeviceWithDetailsAsync(string ipAddress, int timeout = 2000);
        bool IsValidIpAddress(string ipAddress);
    }

    public class PingResult
    {
        public bool IsOnline { get; set; }
        public long ResponseTime { get; set; }
        public string Status { get; set; } = "";
        public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
        public string ErrorMessage { get; set; } = "";
    }

    public class PingService : IPingService
    {
        private static readonly Regex IpAddressRegex = new Regex(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$", RegexOptions.Compiled);

        public bool IsValidIpAddress(string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(ipAddress))
                return false;

            if (!IpAddressRegex.IsMatch(ipAddress))
                return false;

            var parts = ipAddress.Split('.');
            return parts.All(part => int.TryParse(part, out int num) && num >= 0 && num <= 255);
        }

        public async Task<bool> PingDeviceAsync(string ipAddress, int timeout = 2000)
        {
            if (!IsValidIpAddress(ipAddress))
                return false;

            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ipAddress, timeout);
                return reply.Status == IPStatus.Success;
            }
            catch (PingException ex)
            {
                return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<PingResult> PingDeviceWithDetailsAsync(string ipAddress, int timeout = 2000)
        {
            if (!IsValidIpAddress(ipAddress))
            {
                return new PingResult
                {
                    IsOnline = false,
                    ResponseTime = 0,
                    Status = "Invalid IP Address",
                    ErrorMessage = "Geçersiz IP adresi formatı"
                };
            }

            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ipAddress, timeout);

                return new PingResult
                {
                    IsOnline = reply.Status == IPStatus.Success,
                    ResponseTime = reply.Status == IPStatus.Success ? reply.RoundtripTime : 0,
                    Status = reply.Status.ToString(),
                    ErrorMessage = reply.Status == IPStatus.Success ? "" : GetStatusDescription(reply.Status)
                };
            }
            catch (PingException ex)
            {
                return new PingResult
                {
                    IsOnline = false,
                    ResponseTime = 0,
                    Status = "PingException",
                    ErrorMessage = $"Ping hatası: {ex.Message}"
                };
            }
            catch (Exception ex)
            {
                return new PingResult
                {
                    IsOnline = false,
                    ResponseTime = 0,
                    Status = "Exception",
                    ErrorMessage = $"Genel hata: {ex.Message}"
                };
            }
        }

        private string GetStatusDescription(IPStatus status)
        {
            return status switch
            {
                IPStatus.Success => "Başarılı",
                IPStatus.DestinationHostUnreachable => "Hedef host erişilemez",
                IPStatus.DestinationNetworkUnreachable => "Hedef ağ erişilemez",
                IPStatus.DestinationPortUnreachable => "Hedef port erişilemez",
                IPStatus.DestinationProhibited => "Hedef yasaklı",
                IPStatus.NoResources => "Kaynak yok",
                IPStatus.BadOption => "Hatalı seçenek",
                IPStatus.HardwareError => "Donanım hatası",
                IPStatus.PacketTooBig => "Paket çok büyük",
                IPStatus.TimedOut => "Zaman aşımı",
                IPStatus.BadRoute => "Hatalı rota",
                IPStatus.TtlExpired => "TTL süresi doldu",
                IPStatus.TtlReassemblyTimeExceeded => "TTL yeniden birleştirme süresi aştı",
                IPStatus.ParameterProblem => "Parametre sorunu",
                IPStatus.SourceQuench => "Kaynak söndürme",
                IPStatus.BadDestination => "Hatalı hedef",
                IPStatus.DestinationUnreachable => "Hedef erişilemez",
                IPStatus.TimeExceeded => "Süre aşıldı",
                IPStatus.BadHeader => "Hatalı başlık",
                IPStatus.UnrecognizedNextHeader => "Tanınmayan sonraki başlık",
                IPStatus.IcmpError => "ICMP hatası",
                IPStatus.Unknown => "Bilinmeyen durum",
                _ => status.ToString()
            };
        }
    }
}