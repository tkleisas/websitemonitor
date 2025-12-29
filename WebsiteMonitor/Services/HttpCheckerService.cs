using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Service for performing HTTP checks on websites
    /// </summary>
    public class HttpCheckerService : IHttpCheckerService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<HttpCheckerService> _logger;
        private readonly AppSettings _appSettings;

        public HttpCheckerService(
            IHttpClientFactory httpClientFactory,
            ILogger<HttpCheckerService> logger,
            IOptions<AppSettings> appSettings)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _appSettings = appSettings.Value;
        }

        /// <inheritdoc />
        public async Task<WebsiteCheck> CheckWebsiteAsync(Website website, CancellationToken cancellationToken = default)
        {
            var check = new WebsiteCheck
            {
                WebsiteId = website.Id,
                CheckedAt = DateTime.UtcNow
            };

            try
            {
                // Use the named HttpClient configured in Program.cs
                using var httpClient = _httpClientFactory.CreateClient("WebsiteChecker");
                httpClient.Timeout = TimeSpan.FromSeconds(_appSettings.RequestTimeoutSeconds);

                // Add custom headers if configured
                var headers = website.GetHeaders();
                if (headers != null)
                {
                    foreach (var header in headers)
                    {
                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                HttpResponseMessage response;
                if (website.Method.ToUpper() == "HEAD")
                {
                    using var request = new HttpRequestMessage(HttpMethod.Head, website.Url);
                    response = await httpClient.SendAsync(request, cancellationToken);
                }
                else
                {
                    response = await httpClient.GetAsync(website.Url, cancellationToken);
                }
                
                stopwatch.Stop();

                check.ResponseTimeMs = stopwatch.ElapsedMilliseconds;
                check.StatusCode = ((int)response.StatusCode).ToString();
                check.Success = response.IsSuccessStatusCode;
                check.Status = response.IsSuccessStatusCode ? "Up" : "Down";
                
                if (!response.IsSuccessStatusCode)
                {
                    check.ErrorMessage = $"HTTP {response.StatusCode}";
                }

                _logger.LogDebug("Checked website {WebsiteName}: {Status} ({StatusCode}) in {ResponseTime}ms", 
                    website.Name, check.Status, check.StatusCode, check.ResponseTimeMs);
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                check.Success = false;
                check.Status = "Down";
                check.ErrorMessage = $"Request timeout ({_appSettings.RequestTimeoutSeconds} seconds)";
                check.ResponseTimeMs = 0;
                
                _logger.LogWarning("Timeout checking website {WebsiteName}: {ErrorMessage}", 
                    website.Name, check.ErrorMessage);
            }
            catch (HttpRequestException ex)
            {
                check.Success = false;
                check.Status = "Down";
                check.ErrorMessage = ex.Message;
                check.ResponseTimeMs = 0;
                
                _logger.LogWarning(ex, "HTTP request error checking website {WebsiteName}", website.Name);
            }
            catch (Exception ex)
            {
                check.Success = false;
                check.Status = "Down";
                check.ErrorMessage = ex.Message;
                check.ResponseTimeMs = 0;
                
                _logger.LogError(ex, "Unexpected error checking website {WebsiteName}", website.Name);
            }

            return check;
        }

        /// <inheritdoc />
        public async Task<bool> QuickHealthCheckAsync(string url, int timeoutSeconds = 10, CancellationToken cancellationToken = default)
        {
            try
            {
                using var httpClient = _httpClientFactory.CreateClient("WebsiteChecker");
                httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);

                using var request = new HttpRequestMessage(HttpMethod.Head, url);
                var response = await httpClient.SendAsync(request, cancellationToken);
                
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}