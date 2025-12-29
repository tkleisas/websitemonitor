using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace WebsiteMonitor.Filters
{
    /// <summary>
    /// Custom authorization attribute that requires a specific role
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class RequireRoleAttribute : AuthorizeAttribute, IAuthorizationFilter
    {
        private readonly string[] _allowedRoles;

        /// <summary>
        /// Initializes a new instance of the <see cref="RequireRoleAttribute"/> class
        /// </summary>
        /// <param name="roles">One or more roles that are allowed to access the resource</param>
        public RequireRoleAttribute(params string[] roles)
        {
            _allowedRoles = roles;
        }

        /// <summary>
        /// Called early in the filter pipeline to confirm request is authorized
        /// </summary>
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            // Check if user is authenticated
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? false)
            {
                context.Result = new RedirectToPageResult("/Account/Login", new { returnUrl = context.HttpContext.Request.Path });
                return;
            }

            // Check if user has any of the required roles
            var userRoles = context.HttpContext.User.Claims
                .Where(c => c.Type == ClaimTypes.Role)
                .Select(c => c.Value)
                .ToList();

            if (!_allowedRoles.Any(role => userRoles.Contains(role)))
            {
                context.Result = new RedirectToPageResult("/Account/AccessDenied");
                return;
            }
        }
    }

    /// <summary>
    /// Attribute that requires Admin role
    /// </summary>
    public class RequireAdminAttribute : RequireRoleAttribute
    {
        public RequireAdminAttribute() : base("Admin")
        {
        }
    }

    /// <summary>
    /// Attribute that requires User role
    /// </summary>
    public class RequireUserAttribute : RequireRoleAttribute
    {
        public RequireUserAttribute() : base("User")
        {
        }
    }

    /// <summary>
    /// Attribute that requires either Admin or User role
    /// </summary>
    public class RequireAuthenticatedAttribute : RequireRoleAttribute
    {
        public RequireAuthenticatedAttribute() : base("Admin", "User")
        {
        }
    }
}