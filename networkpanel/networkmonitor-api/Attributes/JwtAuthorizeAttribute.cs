using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using networkmonitor_api.Services;

namespace networkmonitor_api.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class JwtAuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _roles;

        public JwtAuthorizeAttribute(params string[] roles)
        {
            _roles = roles;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var jwtService = context.HttpContext.RequestServices.GetService<IJWTService>();
            if (jwtService == null)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var authHeader = context.HttpContext.Request.Headers["Authorization"].FirstOrDefault();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var token = authHeader.Substring("Bearer ".Length);
            var principal = jwtService.ValidateToken(token);
            
            if (principal == null)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            // Role check if roles are specified
            if (_roles != null && _roles.Length > 0)
            {
                var userRole = jwtService.GetUserRoleFromToken(token);
                if (!_roles.Any(role => string.Equals(role, userRole, StringComparison.OrdinalIgnoreCase)))
                {
                    context.Result = new ForbidResult();
                    return;
                }
            }

            // Add user info to HttpContext for use in controllers
            var userId = jwtService.GetUserIdFromToken(token);
            context.HttpContext.Items["UserId"] = userId;
            context.HttpContext.Items["Username"] = jwtService.GetUsernameFromToken(token);
            context.HttpContext.Items["UserRole"] = jwtService.GetUserRoleFromToken(token);
        }
    }
}
