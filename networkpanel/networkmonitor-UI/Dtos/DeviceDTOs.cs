using System.ComponentModel.DataAnnotations;
using networkmonitor_UI.Entities;


namespace networkmonitor_UI.Dtos
{
    // Cihaz listesi için (GET)
    public class DeviceDtos
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(15)]
        public string IpAddress { get; set; }

        [Required]
        [MaxLength(100)]
        public string Hostname { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        public DeviceStatus Status { get; set; }
        public DateTime LastSeenAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
        public int CreatedByUserId { get; set; } // Cihazı ekleyen kullanıcının ID'si
        public string CreatedByUsername { get; set; } // Cihazı ekleyen kullanıcının ID'si
        public int? ResponseTime { get; set; } // Ping response time (ms)
        public DateTime? LastChecked { get; set; } // Son kontrol zamanı

        // Status text için
        public string StatusText => Status.ToString();
        public string StatusColor => Status switch
        {
            DeviceStatus.Online => "green",
            DeviceStatus.Offline => "red",
            DeviceStatus.Unknown => "gray",
            _ => "gray"
        };
    }

    // Yeni cihaz ekleme için (POST)
    public class CreateDeviceDto
    {
        [Required(ErrorMessage = "IP adresi gerekli")]
        [RegularExpression(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$", ErrorMessage = "Geçerli bir IP adresi girin")]
        public string IpAddress { get; set; }

        [Required(ErrorMessage = "Hostname gerekli")]
        [MaxLength(100, ErrorMessage = "Hostname en fazla 100 karakter olabilir")]
        public string Hostname { get; set; }

        [MaxLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir")]
        public string Description { get; set; }
    }

    // Cihaz güncelleme için (PUT)
    public class UpdateDeviceDto
    {
        public string IpAddress { get; set; } // Sadece görüntüleme amaçlı, güncellenmez

        [Required(ErrorMessage = "Hostname gerekli")]
        [MaxLength(100, ErrorMessage = "Hostname en fazla 100 karakter olabilir")]
        public string Hostname { get; set; }

        [MaxLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir")]
        public string Description { get; set; }

        public bool IsActive { get; set; } = true;
    }

    // API Response wrapper
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public static ApiResponse<T> SuccessResult(T data, string message = "İşlem başarılı")
        {
            return new ApiResponse<T>
            {
                Success = true,
                Message = message,
                Data = data
            };
        }

        public static ApiResponse<T> ErrorResult(string message)
        {
            return new ApiResponse<T>
            {
                Success = false,
                Message = message,
                Data = default(T)
            };
        }
    }
}