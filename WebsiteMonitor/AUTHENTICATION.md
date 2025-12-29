# Authentication System Documentation

## Overview

The WebsiteMonitor application uses a custom cookie-based authentication system without ASP.NET Identity. The system includes:

1. **Custom User Model** with role-based authorization
2. **BCrypt Password Hashing** for secure password storage
3. **Cookie Authentication** with configurable expiration
4. **Role-based Authorization** (Admin and User roles)
5. **Session Management** with security headers
6. **Database-backed User Storage** with SQLite

## Key Components

### 1. User Model (`Models/User.cs`)
- `Id`: Primary key
- `Username`: Unique username (required)
- `Email`: Optional email address
- `PasswordHash`: BCrypt hashed password (JSON ignored)
- `Role`: Either "Admin" or "User" (default: "User")
- `IsActive`: Account status flag
- `CreatedAt`: Account creation timestamp
- `LastLoginAt`: Last login timestamp
- `Websites`: Navigation property for user's websites

### 2. Authentication Service (`Services/AuthService.cs`)
Implements `IAuthService` interface with methods for:
- User authentication (`AuthenticateAsync`)
- User management (CRUD operations)
- Password operations (hash, verify, change, reset)
- Default admin initialization
- Current user retrieval from claims

### 3. Password Hasher (`Services/PasswordHasher.cs`)
Uses BCrypt.Net-Next package with:
- Work factor of 12 for password hashing
- Secure password verification
- Rehash detection for password updates

### 4. Authorization Service (`Services/AuthorizationService.cs`)
Handles permission checks:
- Website access permissions (Admin sees all, Users see only their own)
- User management permissions
- Role validation and checking
- Resource ownership verification

### 5. Authentication Middleware (`Middleware/AuthorizationMiddleware.cs`)
- Adds security headers (CSP, X-Frame-Options, etc.)
- Validates user sessions against database
- Handles inactive users and stale sessions
- Logs admin access for auditing

## Authentication Flow

### Login Process
1. User submits credentials on `/Account/Login`
2. `AuthService.AuthenticateAsync` validates credentials
3. If valid, creates claims (UserId, Username, Role, Email)
4. Signs in user with cookie authentication
5. Updates `LastLoginAt` timestamp

### Authorization Process
1. All pages require authentication by default (global filter)
2. Whitelisted pages: `/Account/Login`, `/Account/AccessDenied`, `/Error`
3. Role-based access control using `[Authorize(Roles = "Admin")]` or custom attributes
4. Resource-level authorization via `AuthorizationService`

### Security Features
1. **Password Security**: BCrypt hashing with salt
2. **Session Security**: HttpOnly cookies, secure session management
3. **CSRF Protection**: Built-in ASP.NET Core protection
4. **Security Headers**: CSP, X-Frame-Options, XSS protection
5. **Input Validation**: Model validation on all forms

## Default Admin User

On first run, the system creates a default admin user:
- **Username**: `admin` (configurable in appsettings.json)
- **Password**: `!$3cur3` (configurable in appsettings.json)
- **Role**: `Admin`
- **Email**: `admin@websitemonitor.com`

## Configuration

### appsettings.json
```json
{
  "AppSettings": {
    "AdminUsername": "admin",
    "AdminPassword": "!$3cur3"
  }
}
```

### Program.cs Configuration
- Cookie authentication with 7-day expiration
- Session management with 30-minute idle timeout
- Global authorization filter
- Custom authorization middleware
- Database initialization on startup

## Usage Examples

### Checking User Role in Razor Pages
```razor
@if (User.IsInRole("Admin"))
{
    <p>Admin content</p>
}
```

### Requiring Role in Page Model
```csharp
[Authorize(Roles = "Admin")]
public class AdminPageModel : PageModel
{
    // Only admins can access
}
```

### Using Custom Authorization Attributes
```csharp
[RequireAdmin]  // Custom attribute from Filters/RequireRoleAttribute.cs
public class AdminOnlyPageModel : PageModel
{
}
```

### Checking Permissions in Services
```csharp
public async Task<bool> CanAccessWebsite(int websiteId)
{
    return await _authorizationService.CanAccessWebsiteAsync(User, websiteId);
}
```

## Testing Authentication

A test page is available at `/TestAuth` that displays:
- Current user authentication status
- User claims (ID, username, role, email)
- Role membership checks

## Notes

1. The system does not use ASP.NET Identity, providing a simpler, more controllable authentication system
2. BCrypt is used for password hashing as it's currently considered more secure than ASP.NET Identity's default hashing
3. All authentication-related data is stored in the SQLite database
4. The system includes comprehensive logging for security auditing
5. Session management includes protection against session hijacking and stale sessions