# WebsiteMonitor

A modern, full-featured website monitoring solution built with ASP.NET Core 10.0, featuring custom authentication, real-time monitoring, email notifications, and a responsive dashboard using modern web technologies (Bulma, HTMX, Alpine.js, Chart.js).

## Features

### 🔐 Authentication & Authorization
- Custom cookie-based authentication (no ASP.NET Identity)
- BCrypt password hashing for secure password storage
- Two roles: Admin and User
- Default admin user created automatically on first startup
- Session management with security headers

### 🌐 Website Monitoring
- CRUD operations for monitored websites
- Configurable check intervals (1-1440 minutes)
- Support for GET and HEAD methods
- Custom HTTP headers (JSON format)
- Real-time status tracking (Up/Down/Unknown)
- Response time monitoring
- Detailed check history with timestamps

### 🔄 Background Monitoring Service
- Periodic website checks based on configured intervals
- Concurrent checking with configurable limits
- Graceful error handling and retry logic
- Performance data collection and storage
- Email notifications for status changes
- Configurable check intervals (1-1440 minutes)

### 📊 Dashboard & Analytics
- Real-time dashboard with auto-refresh (HTMX polling)
- Status distribution charts (Chart.js)
- Response time trend analysis
- Recent activity log
- Role-based data filtering (Admin sees all, Users see only their own)
- Keyboard shortcuts for power users

### 📧 Email Notifications
- Configurable SMTP settings
- Email notifications to admin when sites go down
- Rate limiting to prevent spam
- Test email functionality

### 👥 User Management (Admin Only)
- List all users
- Create new users with role assignment
- Edit user details and roles
- Delete users (except self)
- Password reset functionality

### 🎨 Modern UI Stack
- Bulma CSS framework for responsive design
- Font Awesome icons
- HTMX for dynamic content updates without full page reloads
- Alpine.js for client-side interactivity
- Chart.js for data visualization
- Dark theme support

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQLite (included with .NET)
- SMTP server for email notifications (optional)
- Modern web browser (Chrome, Firefox, Edge, or Safari)

## Installation Options

### Option 1: Using Git (Recommended)
```bash
git clone <repository-url>
cd WebsiteMonitor
```

### Option 2: Download ZIP
1. Download the project as ZIP
2. Extract to your preferred location
3. Open in your favorite IDE

### Option 3: Docker (Coming Soon)
```bash
docker pull websitemonitor/app:latest
docker run -p 5000:80 -p 5001:443 websitemonitor/app
```
*Note: Docker image will be available in future releases*

## Quick Start

### 1. Clone and Build
```bash
git clone <repository-url>
cd WebsiteMonitor
dotnet restore
dotnet build
```

### 2. Configure Settings
Copy `appsettings.Example.json` to `appsettings.json` and update the configuration:

```bash
cp appsettings.Example.json appsettings.json
```

Edit `appsettings.json` with your settings:
- Update SMTP settings for email notifications
- Modify default admin credentials if needed
- Adjust monitoring settings as required
- Set up HTTPS certificate for production use

### 3. Run Database Migrations
```bash
dotnet ef database update
```

### 4. Run the Application
```bash
dotnet run
```

Or for development with hot reload:
```bash
dotnet watch run
```

The application will be available at `https://localhost:5001` (or `http://localhost:5000`).

### 5. Login
Use the default admin credentials:

- **Username**: `admin`
- **Password**: `!$3cur3`

**Important Security Note**: Change the default admin password immediately after first login!
Navigate to **Account → Change Password** to set a new secure password.

## Configuration

### appsettings.json Structure

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=WebsiteMonitor.db"
  },
  "SmtpSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromEmail": "noreply@websitemonitor.com",
    "FromName": "Website Monitor",
    "AdminEmail": "admin@yourdomain.com"
  },
  "AppSettings": {
    "AdminUsername": "admin",
    "AdminPassword": "!$3cur3",
    "DefaultCheckInterval": 5,
    "RequestTimeoutSeconds": 30,
    "MaxRetryAttempts": 3,
    "RetryDelaySeconds": 5,
    "NotificationCooldownMinutes": 5,
    "MaxConcurrentChecks": 5
  }
}
```
*See `appsettings.Example.json` for complete configuration options with detailed comments.*

### Environment Variables
You can override appsettings.json values using environment variables:
- `ConnectionStrings__DefaultConnection`
- `SmtpSettings__Host`, `SmtpSettings__Port`, etc.
- `AppSettings__AdminUsername`, `AppSettings__AdminPassword`, etc.

For Docker/container deployments, all settings can be configured via environment variables.

## Project Structure

```
WebsiteMonitor/
├── Data/                    # Database context and migrations
│   ├── ApplicationDbContext.cs
│   ├── DbInitializer.cs
│   └── Migrations/
├── Filters/                 # Custom authorization filters
│   ├── GlobalAuthorizationFilter.cs
│   └── RequireRoleAttribute.cs
├── Middleware/             # Custom middleware
│   └── AuthorizationMiddleware.cs
├── Models/                 # Data models
│   ├── AppSettings.cs
│   ├── RoleConstants.cs
│   ├── User.cs
│   ├── Website.cs
│   └── WebsiteCheck.cs
├── Pages/                  # Razor Pages
│   ├── Account/           # Authentication pages
│   ├── Admin/             # Admin-only pages
│   ├── Websites/          # Website management
│   ├── Dashboard.cshtml   # Main dashboard
│   └── Shared/            # Layout and partials
├── Services/              # Business logic services
│   ├── AuthService.cs
│   ├── AuthorizationService.cs
│   ├── HttpCheckerService.cs
│   ├── NotificationService.cs
│   ├── PasswordHasher.cs
│   ├── PasswordValidator.cs
│   ├── WebsiteMonitoringService.cs
│   └── WebsiteService.cs
├── wwwroot/               # Static files
│   ├── css/
│   ├── js/
│   └── lib/
├── Program.cs             # Application entry point
├── appsettings.json       # Configuration
└── WebsiteMonitor.csproj  # Project file
```

## Usage Guide

### Adding a Website to Monitor

**Prerequisites**: You must be logged in with either Admin or User role.

**Steps:**
1. Login to the application
2. Navigate to **Websites** in the main menu
3. Click **Add New Website**
4. Fill in the details:
   - **Name**: Display name for the website
   - **URL**: Full URL to monitor (e.g., https://example.com)
   - **Method**: GET or HEAD (HEAD is faster for status-only checks)
   - **Check Interval**: How often to check (in minutes)
   - **Headers**: Optional custom HTTP headers (JSON format)
5. Click **Save**

**Pro Tip**: Use HEAD method for faster status checks (doesn't download full page content).

### Viewing Monitoring Results

**Dashboard Features:**
1. Go to the **Dashboard** to see an overview
2. View real-time status of all monitored websites
3. Check response time trends and status distribution
4. See recent activity in the activity log
5. Use keyboard shortcuts for quick navigation
6. Export chart data as PNG or CSV for reporting

### Managing Users (Admin Only)

**User Management:**
1. Navigate to **Admin → Users**
2. View all registered users
3. Add new users with appropriate roles
4. Edit or delete existing users (cannot delete yourself)
5. Reset user passwords if needed

**Security Note**: Always assign the minimum required role to users (principle of least privilege).

### Testing Email Notifications

1. Navigate to **Admin → Test Email**
2. Enter a test email address
3. Click **Send Test Email**
4. Check if the email is received successfully

**Note**: Email notifications require proper SMTP configuration in `appsettings.json`.

## Development Guide

### Running Tests
```bash
cd WebsiteMonitor.Tests
dotnet test
```

### Database Migrations
Create a new migration:
```bash
dotnet ef migrations add MigrationName
```

Apply migrations:
```bash
dotnet ef database update
```

### Code Style
- Use C# 10 features where appropriate
- Follow ASP.NET Core conventions
- Add XML documentation for public APIs
- Follow existing code style and patterns
- Use meaningful variable and method names

## Security Overview

### Security Features
1. **Password Security**: BCrypt hashing with work factor of 12
2. **Session Security**: HttpOnly cookies, secure session management
3. **CSRF Protection**: Built-in ASP.NET Core protection
4. **Security Headers**: CSP, X-Frame-Options, XSS protection
5. **Input Validation**: Model validation on all forms
6. **SQL Injection Protection**: Entity Framework Core parameterized queries
7. **Rate Limiting**: For email notifications to prevent spam
8. **Security Headers**: CSP, X-Frame-Options, X-Content-Type-Options headers

## Performance Optimization

### Performance Considerations
1. **Concurrent Checks**: Configurable maximum concurrent website checks
2. **Database Indexing**: Optimized indexes for performance
3. **Caching**: Session caching for authentication
4. **Connection Pooling**: HTTP client factory for efficient connections
5. **Background Processing**: Non-blocking background service for monitoring
6. **Database Optimization**: Indexed columns and efficient queries

## Troubleshooting Guide

### Common Issues

1. **Database Connection Errors**
   - Ensure SQLite is installed
   - Check if .NET 10.0 SDK is properly installed
   - Check file permissions for WebsiteMonitor.db
   - Verify connection string in appsettings.json

2. **Email Not Sending**
   - Verify SMTP settings in appsettings.json
   - Check if your email provider requires app passwords
   - Ensure port 587 is not blocked by firewall
   - Test with Gmail's SMTP server first (requires app password)

3. **Website Checks Failing**
   - Verify URLs are correct and accessible
   - Check if custom headers are valid JSON
   - Ensure the target server allows HEAD requests if using HEAD method

4. **Authentication Issues**
   - Clear browser cookies
   - Check if user account is active
   - Verify password is correct

5. **HTMX Not Working**
   - Ensure JavaScript is enabled in browser
   - Check browser console for errors
   - Verify network connectivity

### Logs
Check application logs for detailed error information. Logs are configured in `appsettings.json` and can be viewed in the console output or log files (`logs/` directory).

## Deployment Guide

### Option 1: IIS Deployment
1. Publish the application:
   ```bash
   dotnet publish -c Release
   ```
   The published files will be in `bin/Release/net10.0/publish/`
2. Deploy to IIS with ASP.NET Core Hosting Bundle installed
3. Configure application pool to run as "No Managed Code"
4. Set up SSL certificate for production

### Option 2: Docker Deployment
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["WebsiteMonitor/WebsiteMonitor.csproj", "WebsiteMonitor/"]
RUN dotnet restore "WebsiteMonitor/WebsiteMonitor.csproj"
COPY . .
WORKDIR "/src/WebsiteMonitor"
RUN dotnet build "WebsiteMonitor.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "WebsiteMonitor.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "WebsiteMonitor.dll"]
```

### Option 3: Linux Service Deployment
1. Publish the application:
   ```bash
   dotnet publish -c Release -o /var/www/websitemonitor
   ```
   Make sure to set proper permissions: `chmod +x /var/www/websitemonitor/WebsiteMonitor`
2. Create a systemd service file
3. Enable and start the service

### Environment-Specific Configuration
Use `appsettings.Production.json` for production-specific settings:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings__DefaultConnection": "Data Source=/var/www/websitemonitor/WebsiteMonitor.db",
  "AllowedHosts": "yourdomain.com"
}
```

## API Documentation

### Authentication Endpoints
- `GET /Account/Login` - Login page
- `POST /Account/Login` - Authenticate user
- `POST /Account/Logout` - Logout user
- `GET /Account/AccessDenied` - Access denied page

### Website Management Endpoints
- `GET /Websites` - List websites
- `GET /Websites/Create` - Create website form
- `POST /Websites/Create` - Create website
- `GET /Websites/Edit/{id}` - Edit website form
- `POST /Websites/Edit/{id}` - Update website
- `GET /Websites/Details/{id}` - Website details
- `POST /Websites/Delete/{id}` - Delete website

### Dashboard Endpoints
- `GET /Dashboard` - Main dashboard
- `GET /Dashboard?handler=StatsPartial` - Stats partial view (HTMX)
- `GET /Dashboard?handler=WebsitesPartial` - Websites partial view (HTMX)

**HTMX Endpoints**: These endpoints return HTML fragments for dynamic updates without full page reloads.

### Admin Endpoints
- `GET /Admin/Users` - User management
- `GET /Admin/TestEmail` - Email testing
- `GET /Admin/TestMonitoring` - Monitoring testing

## Contributing Guidelines
We welcome contributions! Please follow these guidelines:

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add or update tests
5. Submit a pull request

**Code Standards**: Ensure your code follows existing patterns and includes appropriate XML documentation.

## License Information

This project is licensed under the MIT License - see the LICENSE file for details.

## Acknowledgments

- [ASP.NET Core](https://dotnet.microsoft.com/apps/aspnet) - Web framework
- [Bulma](https://bulma.io/) - CSS framework
- [HTMX](https://htmx.org/) - Dynamic HTML
- [Alpine.js](https://alpinejs.dev/) - Client-side interactivity
- [Chart.js](https://www.chartjs.org/) - Data visualization
- [BCrypt.Net](https://github.com/BcryptNet/bcrypt.net) - Password hashing

**Special Thanks**: To all contributors and the open source community.

## Support & Help

For issues, questions, or feature requests:
1. Check the [Troubleshooting](#troubleshooting) section
2. Search existing issues
3. Create a new issue with detailed information

**Community Support**: Join our community forum for discussions and help.

## Important Notes

---

**Note**: Always change the default admin password before deploying to production!

**Security Best Practices:**
1. Use strong passwords for all user accounts
2. Enable HTTPS in production
3. Regularly update dependencies
4. Monitor application logs
5. Implement proper backup strategies for the database

**Database Backups**: Regularly backup your SQLite database file (`WebsiteMonitor.db`).

**Performance Tips:**
1. Adjust `MaxConcurrentChecks` based on your server resources
2. Use HEAD method for status-only checks to reduce bandwidth
3. Set appropriate check intervals based on website importance
4. Monitor database size and implement cleanup strategies for old check data

## Changelog
*For detailed version history, see CHANGELOG.md*

### v1.0.0 (Initial Release)
- Initial release with core monitoring features
- Custom authentication system
- Email notifications
- User management
- Modern dashboard with charts
- Comprehensive documentation

## Roadmap

### Upcoming Features
- Webhook notifications
- Advanced alerting rules
- Multi-user dashboards
- API for external integrations
- Mobile app companion

## FAQ

**Q: Is this application secure for production use?**
**A**: Yes, WebsiteMonitor uses BCrypt password hashing with a work factor of 12, HttpOnly cookies, CSRF protection, and security headers.

**Q: Can I monitor websites behind authentication?**
**A**: Yes, you can add custom HTTP headers including authentication headers in JSON format when configuring a website. Use the "Headers" field in the website configuration form.

**Q: How often are websites checked?**
**A**: You can configure the check interval per website from 1 to 1440 minutes (24 hours). The default is 5 minutes.

**Q: Can I export monitoring data?**
**A**: Yes, you can export chart data as PNG images or CSV files from the dashboard.

**Q: Is there an API for external integrations?**
**A**: Currently, the application focuses on the web interface. API support is planned for future releases.

**Q: How do I scale this application for monitoring many websites?**
**A**: Adjust the `MaxConcurrentChecks` setting in appsettings.json based on your server resources. Consider using a more powerful database for large-scale deployments.