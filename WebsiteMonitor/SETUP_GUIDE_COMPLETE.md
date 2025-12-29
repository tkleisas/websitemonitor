# WebsiteMonitor - Complete Setup Guide

## Table of Contents
1. [Prerequisites](#prerequisites)
2. [Quick Start](#quick-start)
3. [Detailed Setup](#detailed-setup)
4. [Configuration](#configuration)
5. [Database Setup](#database-setup)
6. [Email Configuration](#email-configuration)
7. [Production Deployment](#production-deployment)
8. [Troubleshooting](#troubleshooting)

## Prerequisites

### Required Software
- **.NET 10.0 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/10.0)
- **SQLite** (included with .NET)
- **Git** (for cloning the repository)
- **Modern Web Browser** (Chrome, Firefox, Edge, or Safari)

### Optional Software
- **Visual Studio 2022** or **VS Code** (for development)
- **Docker** (for containerized deployment)
- **SMTP Server** (for email notifications)

### System Requirements
- **CPU**: 1 GHz or faster
- **RAM**: 512 MB minimum, 1 GB recommended
- **Storage**: 100 MB free space
- **OS**: Windows 10+, macOS 10.15+, or Linux (Ubuntu 20.04+, CentOS 8+)

## Quick Start

### 1. Clone the Repository
```bash
git clone https://github.com/yourusername/WebsiteMonitor.git
cd WebsiteMonitor
```

### 2. Configure the Application
```bash
# Copy the example configuration
cp appsettings.Example.json appsettings.json

# Edit the configuration file
# Use your preferred text editor to update:
# - SMTP settings for email notifications
# - Admin credentials (change from defaults!)
# - Monitoring settings as needed
```

### 3. Build and Run
```bash
# Restore dependencies
dotnet restore

# Build the application
dotnet build

# Run database migrations
dotnet ef database update

# Start the application
dotnet run
```

### 4. Access the Application
- Open your browser and navigate to: `https://localhost:5001`
- Login with default credentials:
  - **Username**: `admin`
  - **Password**: `!$3cur3`

### 5. First Steps After Login
1. **Change the admin password** (Account → Change Password)
2. **Configure email settings** (Admin → Test Email)
3. **Add your first website** (Websites → Add New Website)
4. **Explore the dashboard** (Dashboard)

## Detailed Setup

### Development Environment Setup

#### Windows
1. Install Visual Studio 2022 with ASP.NET Core workload
2. Open the solution file (`WebsiteMonitor.sln`)
3. Set `WebsiteMonitor` as the startup project
4. Press F5 to run

#### macOS/Linux
1. Install .NET 10.0 SDK
2. Install VS Code with C# extension
3. Open the project folder in VS Code
4. Open terminal and run: `dotnet run`

### Database Configuration

#### SQLite (Default)
The application uses SQLite by default. The database file (`WebsiteMonitor.db`) will be created automatically in the application root directory.

#### Using SQL Server (Optional)
To use SQL Server instead:

1. Update `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WebsiteMonitor;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

2. Install SQL Server packages:
```bash
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
```

3. Update `Program.cs`:
```csharp
// Change from:
options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));

// To:
options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
```

## Configuration

### Configuration Files

#### `appsettings.json` - Main Configuration
This file contains all application settings. Use `appsettings.Example.json` as a template.

#### `appsettings.Development.json` - Development Settings
Override settings for development environment.

#### `appsettings.Production.json` - Production Settings
Override settings for production environment.

### Key Configuration Sections

#### 1. Connection Strings
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=WebsiteMonitor.db"
  }
}
```

#### 2. SMTP Settings (Email Notifications)
```json
{
  "SmtpSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromEmail": "noreply@websitemonitor.com",
    "FromName": "Website Monitor",
    "AdminEmail": "admin@yourdomain.com"
  }
}
```

#### 3. Application Settings
```json
{
  "AppSettings": {
    "AdminUsername": "admin",
    "AdminPassword": "!$3cur3",
    "DefaultCheckInterval": 5,
    "RequestTimeoutSeconds": 30,
    "MaxConcurrentChecks": 5
  }
}
```

### Environment Variables
All settings can be overridden using environment variables:

```bash
# Windows (PowerShell)
$env:ConnectionStrings__DefaultConnection="Data Source=C:\Data\WebsiteMonitor.db"
$env:SmtpSettings__Host="smtp.gmail.com"
$env:AppSettings__AdminPassword="NewSecurePassword123!"

# Linux/macOS
export ConnectionStrings__DefaultConnection="Data Source=/var/www/WebsiteMonitor.db"
export SmtpSettings__Host="smtp.gmail.com"
export AppSettings__AdminPassword="NewSecurePassword123!"
```

## Database Setup

### Initial Migration
The application includes an initial migration. To apply it:

```bash
dotnet ef database update
```

### Creating New Migrations
When you modify data models, create a new migration:

```bash
dotnet ef migrations add AddNewFeature
dotnet ef database update
```

### Database Backup
Regularly backup your SQLite database:

```bash
# Windows
copy WebsiteMonitor.db WebsiteMonitor_backup_$(Get-Date -Format "yyyyMMdd").db

# Linux/macOS
cp WebsiteMonitor.db WebsiteMonitor_backup_$(date +%Y%m%d).db
```

### Database Maintenance
To clean up old check data:

```sql
-- Delete checks older than 30 days
DELETE FROM WebsiteChecks WHERE CheckedAt < datetime('now', '-30 days');

-- Optimize database
VACUUM;
```

## Email Configuration

### Gmail Setup
1. Enable 2-factor authentication on your Google account
2. Generate an app password: https://myaccount.google.com/apppasswords
3. Use the app password in your SMTP configuration

### Office 365 Setup
```json
{
  "SmtpSettings": {
    "Host": "smtp.office365.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-email@yourdomain.com",
    "Password": "your-password"
  }
}
```

### SendGrid Setup
```json
{
  "SmtpSettings": {
    "Host": "smtp.sendgrid.net",
    "Port": 587,
    "EnableSsl": true,
    "Username": "apikey",
    "Password": "your-sendgrid-api-key"
  }
}
```

### Testing Email Configuration
1. Login as admin
2. Navigate to **Admin → Test Email**
3. Enter a test email address
4. Click **Send Test Email**
5. Check if the email is received

## Production Deployment

### Security Checklist
- [ ] Change default admin password
- [ ] Enable HTTPS
- [ ] Configure proper SMTP settings
- [ ] Set up database backups
- [ ] Configure logging
- [ ] Set up monitoring
- [ ] Regular security updates

### IIS Deployment

#### 1. Publish the Application
```bash
dotnet publish -c Release -o ./publish
```

#### 2. IIS Configuration
1. Install ASP.NET Core Hosting Bundle
2. Create a new IIS site
3. Set application pool to "No Managed Code"
4. Configure SSL certificate
5. Set up URL rewrite rules if needed

#### 3. Web.config Settings
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet" arguments=".\WebsiteMonitor.dll" stdoutLogEnabled="false" stdoutLogFile=".\logs\stdout" hostingModel="inprocess" />
    </system.webServer>
  </location>
</configuration>
```

### Docker Deployment

#### Dockerfile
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

#### Docker Compose
```yaml
version: '3.8'

services:
  websitemonitor:
    build: .
    ports:
      - "5000:80"
      - "5001:443"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Data Source=/app/data/WebsiteMonitor.db
    volumes:
      - ./data:/app/data
      - ./logs:/app/logs
    restart: unless-stopped
```

### Linux Service Deployment

#### 1. Publish the Application
```bash
dotnet publish -c Release -o /var/www/websitemonitor
```

#### 2. Create Systemd Service
Create `/etc/systemd/system/websitemonitor.service`:
```ini
[Unit]
Description=WebsiteMonitor Application
After=network.target

[Service]
Type=exec
User=www-data
WorkingDirectory=/var/www/websitemonitor
ExecStart=/usr/bin/dotnet /var/www/websitemonitor/WebsiteMonitor.dll
Restart=always
RestartSec=10
KillSignal=SIGINT
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false

[Install]
WantedBy=multi-user.target
```

#### 3. Enable and Start the Service
```bash
sudo systemctl enable websitemonitor
sudo systemctl start websitemonitor
sudo systemctl status websitemonitor
```

## Troubleshooting

### Common Issues and Solutions

#### 1. Application Won't Start
**Symptoms**: Error messages during startup, application crashes

**Solutions**:
- Check .NET SDK version: `dotnet --version`
- Verify dependencies: `dotnet restore`
- Check configuration files for syntax errors
- Review application logs

#### 2. Database Connection Errors
**Symptoms**: "Unable to connect to database" errors

**Solutions**:
- Verify SQLite is installed
- Check file permissions for database file
- Ensure connection string is correct
- Try deleting and recreating the database: `rm WebsiteMonitor.db && dotnet ef database update`

#### 3. Email Not Sending
**Symptoms**: No email notifications, SMTP errors in logs

**Solutions**:
- Verify SMTP settings in appsettings.json
- Check if port 587 is blocked by firewall
- Test with different SMTP server
- Use Gmail app password if using Gmail
- Check spam folder

#### 4. Website Checks Failing
**Symptoms**: All websites show as "Down" or "Unknown"

**Solutions**:
- Verify URLs are correct and accessible
- Check if target servers allow HEAD requests
- Increase timeout settings in appsettings.json
- Check network connectivity from server

#### 5. Authentication Issues
**Symptoms**: Can't login, session expires quickly

**Solutions**:
- Clear browser cookies
- Verify user account is active
- Check password is correct
- Increase session timeout in appsettings.json

### Logging

#### Viewing Logs
```bash
# Console logs during development
dotnet run

# Log files in production
tail -f /var/www/websitemonitor/logs/websitemonitor-*.log
```

#### Log Levels
- **Information**: Normal application events
- **Warning**: Potential issues
- **Error**: Errors that need attention
- **Debug**: Detailed debugging information

### Performance Tuning

#### Database Performance
- Keep check history reasonable (30-90 days)
- Regularly run `VACUUM` on SQLite database
- Consider moving to SQL Server for large deployments

#### Monitoring Performance
- Adjust `MaxConcurrentChecks` based on server resources
- Use HEAD method for status-only checks
- Increase check intervals for less critical websites

#### Memory Usage
- Monitor memory usage with `top` or Task Manager
- Consider increasing server RAM if needed
- Restart service periodically for memory cleanup

## Support

### Getting Help
1. Check the [FAQ](#faq) section
2. Review application logs
3. Search existing issues
4. Create a new issue with detailed information

### Community Resources
- GitHub Discussions
- Stack Overflow (tag: websitemonitor)
- Documentation Wiki

### Professional Support
For enterprise deployments, consider:
- Custom development
- Priority support
- Training and consulting

## FAQ

### Q: How do I reset the admin password if I forget it?
**A**: Stop the application, delete the database file (`WebsiteMonitor.db`), restart the application, and use the default credentials.

### Q: Can I monitor websites on my local network?
**A**: Yes, as long as the monitoring server can reach the websites. Use internal IP addresses or hostnames.

### Q: How do I backup my monitoring data?
**A**: Regularly copy the `WebsiteMonitor.db` file to a backup location. Consider automated backup solutions.

### Q: Can I use this with a different database?
**A**: Yes, the application supports SQL Server in addition to SQLite. Modify the connection string and update `Program.cs`.

### Q: Is there an API for external integrations?
**A**: Currently focused on web interface. API support is planned for future releases.

### Q: How many websites can I monitor?
**A**: Limited by server resources. Start with 10-20 websites and monitor performance. Scale up as needed.

### Q: Can I customize the dashboard?
**A**: Yes, modify the Razor Pages and JavaScript files. The code is well-structured for customization.

## Conclusion

WebsiteMonitor provides a comprehensive solution for monitoring websites with a modern, user-friendly interface. Follow this guide for successful setup and deployment. For additional help, refer to the documentation or community resources.

Happy monitoring!