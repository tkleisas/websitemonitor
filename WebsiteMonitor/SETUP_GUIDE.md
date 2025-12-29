# WebsiteMonitor - Complete Setup Guide

## Table of Contents
1. [Prerequisites](#prerequisites)
2. [Quick Start](#quick-start)
3. [Detailed Installation](#detailed-installation)
4. [Configuration](#configuration)
5. [Database Setup](#database-setup)
6. [Email Configuration](#email-configuration)
7. [Running the Application](#running-the-application)
8. [First Login](#first-login)
9. [Adding Your First Website](#adding-your-first-website)
10. [Troubleshooting](#troubleshooting)

## Prerequisites

### Required Software
- **.NET 10.0 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Git** (optional, for cloning) - [Download here](https://git-scm.com/downloads)
- **Code Editor** (optional) - Visual Studio 2022, VS Code, or Rider

### Optional Dependencies
- **SQLite** (included with .NET)
- **SMTP Server** for email notifications (Gmail, SendGrid, etc.)

### System Requirements
- **Operating System**: Windows 10+, macOS 10.15+, or Linux
- **Memory**: 2GB RAM minimum, 4GB recommended
- **Storage**: 500MB free space
- **Network**: Internet access for monitoring external websites

## Quick Start

### For Developers (Fastest Method)
```bash
# Clone the repository
git clone <repository-url>
cd WebsiteMonitor

# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Configure settings
cp appsettings.Example.json appsettings.json
# Edit appsettings.json with your settings

# Setup database
dotnet ef database update

# Run the application
dotnet run
```

### For Non-Developers
1. Download the project ZIP file
2. Extract to a folder
3. Double-click `WebsiteMonitor.sln` (opens in Visual Studio)
4. Press F5 to run

## Detailed Installation

### Step 1: Get the Code

**Option A: Using Git (Recommended)**
```bash
git clone https://github.com/yourusername/WebsiteMonitor.git
cd WebsiteMonitor
```

**Option B: Download ZIP**
1. Go to the repository page
2. Click "Code" → "Download ZIP"
3. Extract the ZIP file
4. Open the extracted folder

### Step 2: Verify .NET Installation
```bash
dotnet --version
# Should show: 10.0.x or higher
```

### Step 3: Restore Dependencies
```bash
dotnet restore
```

### Step 4: Build the Project
```bash
dotnet build
# Should show: Build succeeded.
```

## Configuration

### Basic Configuration File
Create `appsettings.json` from the example:
```bash
cp appsettings.Example.json appsettings.json
```

### Minimal Configuration Example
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
    "MaxConcurrentChecks": 5
  }
}
```

### Advanced Configuration Options

#### Database Configuration
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=WebsiteMonitor.db",
    // Alternative: Use SQL Server
    // "DefaultConnection": "Server=localhost;Database=WebsiteMonitor;Trusted_Connection=True;"
  }
}
```

#### Email Configuration for Different Providers

**Gmail (with App Password)**
```json
{
  "SmtpSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-email@gmail.com",
    "Password": "your-16-character-app-password"
  }
}
```

**SendGrid**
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

**Office 365**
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

#### Monitoring Settings
```json
{
  "AppSettings": {
    // How often to check websites (in minutes)
    "DefaultCheckInterval": 5,
    
    // Timeout for HTTP requests (in seconds)
    "RequestTimeoutSeconds": 30,
    
    // How many times to retry failed checks
    "MaxRetryAttempts": 3,
    
    // Delay between retries (in seconds)
    "RetryDelaySeconds": 5,
    
    // Prevent spam: minimum minutes between notifications for same website
    "NotificationCooldownMinutes": 5,
    
    // Maximum number of websites to check simultaneously
    "MaxConcurrentChecks": 5,
    
    // Password requirements
    "PasswordMinLength": 8,
    "PasswordRequireUppercase": true,
    "PasswordRequireLowercase": true,
    "PasswordRequireDigit": true,
    "PasswordRequireSpecialChar": true
  }
}
```

## Database Setup

### Automatic Setup (Recommended)
```bash
dotnet ef database update
```

### Manual Setup (if automatic fails)
1. Install Entity Framework Core tools:
   ```bash
   dotnet tool install --global dotnet-ef
   ```

2. Create migrations:
   ```bash
   dotnet ef migrations add InitialCreate
   ```

3. Apply migrations:
   ```bash
   dotnet ef database update
   ```

### Verify Database Creation
After running migrations, you should see:
- `WebsiteMonitor.db` file in the project root
- No error messages in the console

## Email Configuration

### Step-by-Step Email Setup

#### For Gmail Users:
1. Enable 2-Factor Authentication on your Google account
2. Generate an App Password:
   - Go to [Google App Passwords](https://myaccount.google.com/apppasswords)
   - Select "Mail" and "Other (Custom name)"
   - Enter "WebsiteMonitor" as the name
   - Copy the 16-character password

3. Update `appsettings.json`:
   ```json
   {
     "SmtpSettings": {
       "Host": "smtp.gmail.com",
       "Port": 587,
       "EnableSsl": true,
       "Username": "your-email@gmail.com",
       "Password": "the-16-character-app-password"
     }
   }
   ```

#### For Other Email Providers:
1. Check your provider's SMTP settings
2. Update the configuration accordingly
3. Test using the "Test Email" feature in the admin panel

### Testing Email Configuration
1. Run the application
2. Login as admin
3. Go to Admin → Test Email
4. Enter a test email address
5. Click "Send Test Email"
6. Check the recipient's inbox

## Running the Application

### Development Mode
```bash
dotnet run
```
- Access at: `https://localhost:5001` or `http://localhost:5000`
- Hot reload enabled
- Detailed error pages

### Production Mode
```bash
dotnet run --environment Production
```
- Access at: `https://localhost:5001`
- Minimal error details
- Optimized performance

### Using Visual Studio
1. Open `WebsiteMonitor.sln`
2. Set startup project to `WebsiteMonitor`
3. Press F5 or click "Run"

### Using Visual Studio Code
1. Open the project folder
2. Install C# extension
3. Press F5 or run from terminal

## First Login

### Default Credentials
- **Username**: `admin`
- **Password**: `!$3cur3`

### Steps:
1. Open your browser to `https://localhost:5001`
2. Click "Login" in the top-right corner
3. Enter the default credentials
4. You should be redirected to the Dashboard

### Important Security Step
**Change the default admin password immediately:**
1. Click your username in the top-right
2. Select "Change Password"
3. Enter current password: `!$3cur3`
4. Enter a strong new password
5. Click "Change Password"

## Adding Your First Website

### Step 1: Navigate to Websites
1. Click "Websites" in the main menu
2. Click "Add New Website"

### Step 2: Fill in Website Details

**Basic Information:**
- **Name**: `Example Website` (display name)
- **URL**: `https://example.com` (must include http:// or https://)
- **Method**: `HEAD` (faster) or `GET` (more thorough)
- **Check Interval**: `5` (minutes between checks)

**Advanced Options (Optional):**
- **Headers**: Custom HTTP headers in JSON format
  ```json
  {
    "User-Agent": "WebsiteMonitor/1.0",
    "Accept": "text/html"
  }
  ```

### Step 3: Save and Monitor
1. Click "Save"
2. The website will appear in your dashboard
3. First check happens within 1 minute
4. Status updates automatically

### Example Configurations

**Basic Website Check:**
```yaml
Name: Google
URL: https://google.com
Method: HEAD
Interval: 5 minutes
```

**API Endpoint Check:**
```yaml
Name: Weather API
URL: https://api.weather.com/v1/status
Method: GET
Headers: {"Authorization": "Bearer your-token"}
Interval: 10 minutes
```

**Internal Service Check:**
```yaml
Name: Internal Dashboard
URL: http://192.168.1.100:8080
Method: GET
Interval: 2 minutes
```

## Troubleshooting

### Common Issues and Solutions

#### Issue: "Database connection failed"
**Solution:**
```bash
# Delete existing database file
rm WebsiteMonitor.db

# Recreate database
dotnet ef database update
```

#### Issue: "Email not sending"
**Solution:**
1. Verify SMTP settings in `appsettings.json`
2. Check if port 587 is blocked by firewall
3. For Gmail: Ensure 2FA is enabled and app password is correct
4. Check application logs for detailed error messages

#### Issue: "Website checks failing"
**Solution:**
1. Verify URL is correct and accessible
2. Check if website blocks HEAD requests (try GET instead)
3. Verify custom headers are valid JSON
4. Increase `RequestTimeoutSeconds` in configuration

#### Issue: "Application won't start"
**Solution:**
```bash
# Clear NuGet cache
dotnet nuget locals all --clear

# Restore packages
dotnet restore

# Rebuild
dotnet clean
dotnet build
```

#### Issue: "Port already in use"
**Solution:**
```bash
# Change port in launchSettings.json
# Or specify port when running:
dotnet run --urls "http://localhost:5002;https://localhost:5003"
```

### Checking Logs

#### Console Logs
When running with `dotnet run`, errors appear in the console.

#### File Logs
Check `logs/` directory for detailed log files.

#### Application Logs in UI
Some errors are displayed in the application interface.

### Getting Help

1. **Check the FAQ** in the README.md
2. **Review application logs** for error details
3. **Test components individually**:
   - Database: `dotnet ef database update`
   - Build: `dotnet build`
   - Run: `dotnet run`
4. **Search for similar issues** in the GitHub repository
5. **Create a new issue** with:
   - Error message
   - Steps to reproduce
   - Configuration details (without passwords)
   - Log output

## Next Steps

### After Successful Setup

1. **Add more websites** to monitor
2. **Create additional users** with appropriate roles
3. **Configure email notifications** for critical websites
4. **Explore the dashboard** features and charts
5. **Set up automated backups** for the database

### Production Deployment

1. **Change all default passwords**
2. **Set up SSL certificate** for HTTPS
3. **Configure proper backups**
4. **Set up monitoring** for the monitor itself
5. **Implement logging** to external service

### Advanced Configuration

1. **Customize UI** with your branding
2. **Add custom checks** (modify HttpCheckerService)
3. **Integrate with external systems** (webhooks, APIs)
4. **Set up clustering** for high availability
5. **Implement API access** for automation

---

**Need more help?** Check the main README.md file or create an issue in the GitHub repository.