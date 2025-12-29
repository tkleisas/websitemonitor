# WebsiteMonitor - API Documentation

## Overview
This document provides comprehensive API documentation for the WebsiteMonitor application. The application uses Razor Pages with HTMX for dynamic updates, but also exposes several API endpoints for programmatic access.

## Authentication

### Login
**Endpoint:** `POST /Account/Login`

**Request Body:**
```json
{
  "username": "admin",
  "password": "!$3cur3",
  "rememberMe": false
}
```

**Response:**
- Success: Redirects to `/Dashboard` with authentication cookie
- Failure: Returns to login page with error message

### Logout
**Endpoint:** `POST /Account/Logout`

**Response:** Redirects to home page and clears authentication cookie

## Website Management API

### List Websites
**Endpoint:** `GET /Websites`

**Query Parameters:**
- `page` (optional): Page number for pagination (default: 1)
- `pageSize` (optional): Items per page (default: 20)
- `search` (optional): Search term for website name or URL

**Response:** HTML page with websites list

### Get Website Details
**Endpoint:** `GET /Websites/Details/{id}`

**Path Parameters:**
- `id`: Website ID (integer)

**Response:** HTML page with website details and check history

### Create Website
**Endpoint:** `POST /Websites/Create`

**Request Body (Form Data):**
```
Name: Example Website
Url: https://example.com
Method: GET
CheckIntervalMinutes: 5
Headers: {"User-Agent": "WebsiteMonitor/1.0"}
IsActive: true
```

**Response:**
- Success: Redirects to websites list
- Failure: Returns to create form with validation errors

### Update Website
**Endpoint:** `POST /Websites/Edit/{id}`

**Path Parameters:**
- `id`: Website ID (integer)

**Request Body (Form Data):** Same as create endpoint

**Response:**
- Success: Redirects to websites list
- Failure: Returns to edit form with validation errors

### Delete Website
**Endpoint:** `POST /Websites/Delete/{id}`

**Path Parameters:**
- `id`: Website ID (integer)

**Response:** Redirects to websites list

## Dashboard API

### Main Dashboard
**Endpoint:** `GET /Dashboard`

**Response:** HTML page with dashboard overview

### Dashboard Stats (HTMX Partial)
**Endpoint:** `GET /Dashboard?handler=StatsPartial`

**Response:** HTML partial with statistics cards

**Example Response:**
```html
<div class="columns">
  <div class="column">
    <div class="card dashboard-stats-card">
      <div class="card-content">
        <p class="title is-3">12</p>
        <p class="subtitle is-6">Total Websites</p>
      </div>
    </div>
  </div>
  <!-- More stats cards -->
</div>
```

### Websites List (HTMX Partial)
**Endpoint:** `GET /Dashboard?handler=WebsitesPartial`

**Query Parameters:**
- `search` (optional): Filter websites by name or URL

**Response:** HTML partial with websites table

### Chart Data (JSON)
**Endpoint:** `GET /Dashboard?handler=ChartData`

**Response:** JSON data for charts

**Example Response:**
```json
{
  "statusData": {
    "labels": ["12:00", "13:00", "14:00", "15:00"],
    "datasets": [
      {
        "label": "Up",
        "data": [45, 48, 50, 52],
        "borderColor": "#23d160",
        "backgroundColor": "rgba(35, 209, 96, 0.1)"
      }
    ]
  },
  "responseTimeData": {
    "labels": ["12:00", "13:00", "14:00", "15:00"],
    "datasets": [
      {
        "label": "Average Response Time",
        "data": [120, 115, 130, 125],
        "borderColor": "#3273dc",
        "backgroundColor": "rgba(50, 115, 220, 0.1)"
      }
    ]
  },
  "statusDistribution": {
    "labels": ["Up", "Down", "Unknown"],
    "datasets": [
      {
        "data": [85, 5, 10],
        "backgroundColor": ["#23d160", "#ff3860", "#ffdd57"]
      }
    ]
  }
}
```

## User Management API (Admin Only)

### List Users
**Endpoint:** `GET /Admin/Users`

**Response:** HTML page with users list

### Create User
**Endpoint:** `POST /Admin/Create`

**Request Body (Form Data):**
```
Username: newuser
Email: user@example.com
Password: SecurePass123!
ConfirmPassword: SecurePass123!
Role: User
IsActive: true
```

**Response:**
- Success: Redirects to users list
- Failure: Returns to create form with validation errors

### Update User
**Endpoint:** `POST /Admin/Edit/{id}`

**Path Parameters:**
- `id`: User ID (integer)

**Request Body (Form Data):**
```
Username: updateduser
Email: updated@example.com
Role: Admin
IsActive: true
```

**Response:**
- Success: Redirects to users list
- Failure: Returns to edit form with validation errors

### Delete User
**Endpoint:** `POST /Admin/Delete/{id}`

**Path Parameters:**
- `id`: User ID (integer)

**Response:** Redirects to users list

## Account Management API

### User Profile
**Endpoint:** `GET /Account/Profile`

**Response:** HTML page with user profile

### Change Password
**Endpoint:** `POST /Account/ChangePassword`

**Request Body (Form Data):**
```
CurrentPassword: oldpassword123
NewPassword: NewSecurePass456!
ConfirmPassword: NewSecurePass456!
```

**Response:**
- Success: Redirects to profile with success message
- Failure: Returns to change password form with error

## Testing Endpoints

### Test Email
**Endpoint:** `POST /Admin/TestEmail`

**Request Body (Form Data):**
```
Email: test@example.com
```

**Response:** Sends test email and shows result

### Test Monitoring
**Endpoint:** `POST /Admin/TestMonitoring`

**Request Body (Form Data):**
```
Url: https://example.com
Method: GET
```

**Response:** Performs immediate website check and shows results

## Data Models

### User Model
```csharp
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = RoleConstants.User;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
```

### Website Model
```csharp
public class Website
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Method { get; set; } = "GET";
    public int CheckIntervalMinutes { get; set; } = 5;
    public string? Headers { get; set; }
    public bool IsActive { get; set; } = true;
    public string? LastCheckStatus { get; set; }
    public long? LastResponseTimeMs { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public ICollection<WebsiteCheck> Checks { get; set; } = new List<WebsiteCheck>();
}
```

### WebsiteCheck Model
```csharp
public class WebsiteCheck
{
    public int Id { get; set; }
    public int WebsiteId { get; set; }
    public Website? Website { get; set; }
    public DateTime CheckedAt { get; set; }
    public bool Success { get; set; }
    public string Status { get; set; } = "Unknown";
    public string? StatusCode { get; set; }
    public long? ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
}
```

## Error Responses

### HTTP Status Codes
- `200 OK`: Request successful
- `302 Found`: Redirect (after form submission)
- `400 Bad Request`: Invalid request data
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Resource not found
- `500 Internal Server Error`: Server error

### Error Response Format
For JSON endpoints:
```json
{
  "error": "Error message describing what went wrong",
  "details": "Additional error details (optional)",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

For HTML endpoints: Error page with descriptive message

## Rate Limiting

### Default Limits
- **Authentication endpoints**: 5 requests per minute per IP
- **API endpoints**: 60 requests per minute per user
- **Email notifications**: 20 emails per hour

### Headers
Rate limit information is included in response headers:
```
X-RateLimit-Limit: 60
X-RateLimit-Remaining: 59
X-RateLimit-Reset: 1705311000
```

## Security Headers

The application includes the following security headers:

```
Content-Security-Policy: default-src 'self'; script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; img-src 'self' data: https:; font-src 'self' https://cdnjs.cloudflare.com;
X-Frame-Options: DENY
X-Content-Type-Options: nosniff
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: geolocation=(), microphone=(), camera=()
```

## CORS Configuration

By default, CORS is disabled for security. To enable CORS for specific origins:

Update `appsettings.json`:
```json
{
  "Cors": {
    "AllowedOrigins": [
      "https://yourdomain.com",
      "http://localhost:3000"
    ]
  }
}
```

## Webhook Support (Future Enhancement)

### Planned Webhook Endpoints
- `POST /api/webhooks/website-status-change`
- `POST /api/webhooks/daily-report`
- `POST /api/webhooks/custom-alert`

### Webhook Payload Example
```json
{
  "event": "website_status_change",
  "timestamp": "2024-01-15T10:30:00Z",
  "data": {
    "websiteId": 123,
    "websiteName": "Example Site",
    "websiteUrl": "https://example.com",
    "oldStatus": "Up",
    "newStatus": "Down",
    "responseTime": 150,
    "errorMessage": "Connection timeout"
  }
}
```

## Integration Examples

### Using cURL
```bash
# Login and get session cookie
curl -c cookies.txt -X POST https://localhost:5001/Account/Login \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "username=admin&password=!$3cur3"

# Get dashboard stats (using session cookie)
curl -b cookies.txt https://localhost:5001/Dashboard?handler=StatsPartial
```

### Using JavaScript (Fetch API)
```javascript
// Login
const loginResponse = await fetch('/Account/Login', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/x-www-form-urlencoded',
  },
  body: new URLSearchParams({
    username: 'admin',
    password: '!$3cur3'
  })
});

// Get chart data
const chartData = await fetch('/Dashboard?handler=ChartData');
const data = await chartData.json();
console.log(data);
```

### Using Python (Requests)
```python
import requests

# Login
session = requests.Session()
login_data = {
    'username': 'admin',
    'password': '!$3cur3'
}
response = session.post('https://localhost:5001/Account/Login', data=login_data)

# Get websites list
websites_response = session.get('https://localhost:5001/Websites')
print(websites_response.text)
```

## Monitoring and Health Checks

### Health Check Endpoint
**Endpoint:** `GET /health`

**Response:**
```json
{
  "status": "healthy",
  "timestamp": "2024-01-15T10:30:00Z",
  "services": {
    "database": "connected",
    "smtp": "configured",
    "background_service": "running"
  },
  "metrics": {
    "websites_monitored": 12,
    "total_checks_today": 3456,
    "uptime_percentage": 99.8
  }
}
```

### Metrics Endpoint (Prometheus format)
**Endpoint:** `GET /metrics`

**Response:**
```
# HELP websitemonitor_websites_total Total number of monitored websites
# TYPE websitemonitor_websites_total gauge
websitemonitor_websites_total 12

# HELP websitemonitor_checks_total Total number of website checks
# TYPE websitemonitor_checks_total counter
websitemonitor_checks_total 3456

# HELP websitemonitor_response_time_ms Website response time in milliseconds
# TYPE websitemonitor_response_time_ms histogram
websitemonitor_response_time_ms_bucket{le="100"} 1234
websitemonitor_response_time_ms_bucket{le="500"} 2345
websitemonitor_response_time_ms_bucket{le="1000"} 3456
websitemonitor_response_time_ms_bucket{le="+Inf"} 3456
websitemonitor_response_time_ms_sum 1234567
websitemonitor_response_time_ms_count 3456
```

## Versioning

### API Version Header
Include API version in requests:
```
X-API-Version: 1.0
```

### Current Version: 1.0
- Initial release with basic functionality
- Stable for production use
- Backward compatibility will be maintained in minor updates

## Support

For API-related issues:
1. Check the error response for details
2. Verify authentication and permissions
3. Ensure request format matches documentation
4. Check application logs for server-side errors

Contact support for:
- Rate limit increases
- Custom integration requirements
- Bug reports
- Feature requests