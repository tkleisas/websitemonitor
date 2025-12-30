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
            "/Account/Logout",
            "/Error"
        };

        private static readonly string[] _staticFilePaths = new[]
        {
            "/css/",
            "/js/",
            "/lib/",
            "/images/",
            "/favicon.ico",
            "/_framework/",
            "/_content/"
        };

        /// <summary>
        /// Called early in the filter pipeline to confirm request is authorized
        /// </summary>
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var path = context.HttpContext.Request.Path.Value ?? "";

            // Skip authorization for whitelisted paths
            if (_whitelistedPaths.Any(p => path.EndsWith(p, StringComparison.OrdinalIgnoreCase) || 
                                           path.Contains(p, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            // Skip authorization for static files
            if (_staticFilePaths.Any(p => path.Contains(p, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            // Skip if path has a file extension (likely a static file)
            if (Path.HasExtension(path))
            {
                return;
            }

            // Check if user is authenticated
            if (context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                // Use LocalRedirectResult with ~/ to properly handle PathBase
                context.Result = new LocalRedirectResult("~/Account/Login");
                return;
            }
        }
    }
}