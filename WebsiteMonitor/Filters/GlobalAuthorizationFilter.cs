using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebsiteMonitor.Filters
{
    /// <summary>
    /// Global authorization filter that requires authentication for all pages except whitelisted ones
    /// </summary>
    public class GlobalAuthorizationFilter : IAuthorizationFilter
    {
        private static readonly string[] _whitelistedPaths = new[]
        {
            "/Account/Login",
            "/Account/AccessDenied",
            "/Error"
        };

        /// <summary>
        /// Called early in the filter pipeline to confirm request is authorized
        /// </summary>
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var path = context.HttpContext.Request.Path.Value ?? "";

            // Skip authorization for whitelisted paths
            if (_whitelistedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            // Check if user is authenticated
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? false)
            {
                context.Result = new RedirectToPageResult("/Account/Login", new { returnUrl = path });
                return;
            }
        }
    }
}