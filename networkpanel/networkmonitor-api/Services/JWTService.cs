using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using networkmonitor_api.Entities;

namespace networkmonitor_api.Services
{
    public interface IJWTService
    {
        string GenerateToken(User user);
        ClaimsPrincipal ValidateToken(string token);
        int GetUserIdFromToken(string token);
        string GetUsernameFromToken(string token);
        string GetUserRoleFromToken(string token);
    }

    public class JWTService : IJWTService
    {
        private readonly IConfiguration _configuration;
        private readonly string _secretKey;
        private readonly string _issuer;
        private readonly string _audience;
        private readonly int _expirationInMinutes;

        public JWTService(IConfiguration configuration)
        {
            _configuration = configuration;
            var jwtSection = _configuration.GetSection("JwtSettings");

            _secretKey = jwtSection["SecretKey"]
                ?? throw new ArgumentException("JwtSettings:SecretKey configuration is missing");

            _issuer = jwtSection["Issuer"] ?? "networkmonitor.api";
            _audience = jwtSection["Audience"] ?? "networkmonitor.client";

            if (!int.TryParse(jwtSection["ExpirationInMinutes"], out _expirationInMinutes))
            {
                _expirationInMinutes = 60; // default 60 minutes if not configured
            }
        }

        public string GenerateToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_secretKey);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("UserId", user.Id.ToString()),
                new Claim("Username", user.Username),
                new Claim("Email", user.Email),
                new Claim("Role", user.Role.ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(_expirationInMinutes),
                Issuer = _issuer,
                Audience = _audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature
                )
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public ClaimsPrincipal ValidateToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_secretKey);

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _issuer,
                ValidateAudience = true,
                ValidAudience = _audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            try
            {
                var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var validatedToken);
                return principal;
            }
            catch
            {
                return null;
            }
        }

        public int GetUserIdFromToken(string token)
        {
            var principal = ValidateToken(token);
            if (principal == null) return 0;

            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return 0;
        }

        public string GetUsernameFromToken(string token)
        {
            var principal = ValidateToken(token);
            return principal?.FindFirst(ClaimTypes.Name)?.Value;
        }

        public string GetUserRoleFromToken(string token)
        {
            var principal = ValidateToken(token);
            return principal?.FindFirst(ClaimTypes.Role)?.Value;
        }

        public bool IsTokenExpired(string token)
        {
            var principal = ValidateToken(token);
            if (principal == null) return true;

            var expirationClaim = principal.FindFirst("exp")?.Value;
            if (long.TryParse(expirationClaim, out long expiration))
            {
                var expirationDate = DateTimeOffset.FromUnixTimeSeconds(expiration).UtcDateTime;
                return expirationDate <= DateTime.UtcNow;
            }
            return true;
        }
    }
}
