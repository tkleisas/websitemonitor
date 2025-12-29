using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Admin
{
    [RequireAdmin]
    public class TestEmailModel : PageModel
    {
        private readonly INotificationService _notificationService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TestEmailModel> _logger;

        [BindProperty]
        public string EmailAddress { get; set; } = string.Empty;

        public IConfiguration Configuration => _configuration;
        
        [TempData]
        public string? StatusMessage { get; set; }

        public TestEmailModel(
            INotificationService notificationService, 
            IConfiguration configuration,
            ILogger<TestEmailModel> logger)
        {
            _notificationService = notificationService;
            _configuration = configuration;
            _logger = logger;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(EmailAddress))
            {
                StatusMessage = "Error: Please enter an email address.";
                return Page();
            }

            try
            {
                await _notificationService.SendTestEmailAsync(EmailAddress);
                StatusMessage = $"Success: Test email sent to {EmailAddress}.";
                _logger.LogInformation("Test email sent successfully to {Email}", EmailAddress);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: Failed to send test email. {ex.Message}";
                _logger.LogError(ex, "Failed to send test email to {Email}", EmailAddress);
            }

            return Page();
        }
    }
}