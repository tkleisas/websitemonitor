using Microsoft.AspNetCore.Mvc.RazorPages;
using WebsiteMonitor.Filters;

namespace WebsiteMonitor.Pages.Admin
{
    [RequireAdmin]
    public class IndexModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}