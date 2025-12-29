using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace WebsiteMonitor.Pages
{
    [Authorize]
    public class TestAuthModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}