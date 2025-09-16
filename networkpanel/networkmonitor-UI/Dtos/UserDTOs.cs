using networkmonitor_UI.Entities;
using System.ComponentModel.DataAnnotations;

namespace networkmonitor_UI.Dtos
{
    public class UserDTOs
    {
        public class UserDto
        {
            public int Id { get; set; }
            public string Username { get; set; }
            public string Email { get; set; }
            public UserRole Role { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime LastLoginAt { get; set; }

            public string RoleText => Role.ToString();
        }

        
        public class LoginDto
        {
            [Required(ErrorMessage = "Kullanıcı adı gerekli")]
            public string Username { get; set; }

            [Required(ErrorMessage = "Şifre gerekli")]
            public string Password { get; set; }
        }

       
        public class LoginResponseDto
        {
            public string Token { get; set; }
            public UserDto User { get; set; }
            public DateTime ExpiresAt { get; set; }
        }

        public class CreateUserDto
        {
            [Required(ErrorMessage = "Kullanıcı adı gerekli")]
            [MinLength(3, ErrorMessage = "Kullanıcı adı en az 3 karakter olmalı")]
            [MaxLength(50, ErrorMessage = "Kullanıcı adı en fazla 50 karakter olabilir")]
            public string Username { get; set; }

            [Required(ErrorMessage = "E-posta gerekli")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Şifre gerekli")]
            [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalı")]
            public string Password { get; set; }

            public UserRole Role { get; set; } = UserRole.User;
        }

     
        public class ChangePasswordDto
        {
            [Required(ErrorMessage = "Mevcut şifre gerekli")]
            public string CurrentPassword { get; set; }

            [Required(ErrorMessage = "Yeni şifre gerekli")]
            [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalı")]
            public string NewPassword { get; set; }

            [Required(ErrorMessage = "Yeni şifre tekrarı gerekli")]
            [Compare("NewPassword", ErrorMessage = "Şifreler eşleşmiyor")]
            public string ConfirmPassword { get; set; }
        }
        public class UpdateUserDto
        {
            [Required(ErrorMessage = "E-posta gerekli")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin")]
            public string Email { get; set; }

            public UserRole Role { get; set; } = UserRole.User;
        }
    }
}
