# Background Monitoring Service Test

## Summary
The Background Monitoring Service has been successfully implemented and is running correctly.

## What Was Implemented

### 1. WebsiteMonitoringService (BackgroundService)
- **Periodic Execution**: Runs every minute to check websites
- **Interval-based Checking**: Only checks websites when their configured interval has passed
- **Concurrent Processing**: Limits concurrent checks using SemaphoreSlim
- **Retry Logic**: Implements retry mechanism for failed checks
- **Status Tracking**: Updates website status (Up/Down), last check time, and response time
- **Notification Integration**: Triggers email notifications when websites go down
- **Error Handling**: Comprehensive error handling with logging

### 2. HttpCheckerService
- **HTTP Methods**: Supports both GET and HEAD requests
- **Custom Headers**: Handles custom HTTP headers from website configuration
- **Timeout Handling**: Configurable request timeouts
- **Exception Handling**: Catches and logs various HTTP exceptions (timeouts, request errors, etc.)
- **Response Tracking**: Records status codes, response times, and success/failure status

### 3. Configuration
- **AppSettings**: Centralized configuration for monitoring parameters
- **Named HttpClient**: Properly configured HttpClient with "WebsiteChecker" name
- **Dependency Injection**: All services properly registered in DI container

## Key Features

### Interval-based Monitoring
- Websites are checked based on their individual `CheckIntervalMinutes` setting
- The service runs every minute but only processes websites due for checking
- Prevents unnecessary checks and reduces load

### Concurrent Processing with Limits
- Uses `SemaphoreSlim` to limit concurrent HTTP requests
- Configurable via `MaxConcurrentChecks` setting
- Prevents overwhelming the system with too many simultaneous requests

### Retry Mechanism
- Configurable number of retry attempts (`MaxRetryAttempts`)
- Configurable delay between retries (`RetryDelaySeconds`)
- Creates a failed check record if all retries fail

### Status Tracking
- Updates website's `LastCheckedAt`, `LastCheckStatus`, and `LastResponseTimeMs`
- Saves detailed check records to `WebsiteChecks` table
- Provides historical data for analysis and reporting

### Notification System
- Sends email notifications when websites go from Up to Down status
- Rate limiting to prevent notification spam
- Configurable SMTP settings

### Error Resilience
- Individual website check failures don't stop the entire service
- Comprehensive logging for debugging
- Graceful handling of database and network issues

## Configuration Settings

The following settings are available in `appsettings.json`:

```json
"AppSettings": {
  "AdminUsername": "admin",
  "AdminPassword": "!$3cur3",
  "SessionTimeoutMinutes": 30,
  "CookieName": "WebsiteMonitor.Auth",
  "DefaultCheckIntervalMinutes": 5,
  "RequestTimeoutSeconds": 30,
  "MaxConcurrentChecks": 5,
  "MaxRetryAttempts": 3,
  "RetryDelaySeconds": 5,
  "NotificationCooldownMinutes": 15
}
```

## Testing the Service

### Manual Testing via UI
1. Navigate to `/Admin/TestMonitoring` (admin login required)
2. Use the "Check All Websites" button to manually trigger checks
3. Use the "Check" button next to individual websites for targeted testing

### Automated Testing
The service includes integration tests that verify:
- Application starts correctly with the background service
- Notification service is properly mocked in tests
- Service doesn't crash the application

## Logging
The service provides detailed logging at various levels:
- **Information**: Service start/stop, check completions
- **Warning**: Timeouts, failed checks, notification rate limiting
- **Error**: Unexpected exceptions, persistent failures
- **Debug**: Detailed check information (enabled in development)

## Files Created/Modified

1. **WebsiteMonitor/Services/WebsiteMonitoringService.cs** - Main background service implementation
2. **WebsiteMonitor/Services/HttpCheckerService.cs** - HTTP checking service
3. **WebsiteMonitor/Models/AppSettings.cs** - Configuration model
4. **WebsiteMonitor/appsettings.json** - Configuration file
5. **WebsiteMonitor/Program.cs** - Service registration and DI configuration
6. **WebsiteMonitor/Pages/Admin/TestMonitoring.cshtml.cs** - Manual testing page

## Notes
- The service uses `PeriodicTimer` for .NET 6+ compatible periodic execution
- Database operations are scoped per check cycle to prevent memory leaks
- The service properly implements `IDisposable` to clean up resources
- All public APIs include XML documentation for IntelliSense support

The implementation follows best practices for background services in ASP.NET Core and provides a robust, configurable website monitoring solution.