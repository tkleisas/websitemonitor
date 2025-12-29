# Use the ASP.NET runtime image for .NET 10
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS base
WORKDIR /app
EXPOSE 8080

# Create a non-root user for security
RUN adduser --disabled-password --gecos '' appuser

# Copy published application
COPY publish/ .

# Create data directory for SQLite database and set permissions
RUN mkdir -p /app/data && chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/WebsiteMonitor.db"

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/Account/Login || exit 1

ENTRYPOINT ["dotnet", "WebsiteMonitor.dll"]
