# Use the official ASP.NET 10 runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

# Copy published application from the publish folder
COPY ./publish/ ./

# Create data directory for SQLite database and data protection keys
RUN mkdir -p /app/data /app/data/keys

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/WebsiteMonitor.db"
ENV DATA_PROTECTION_PATH="/app/data/keys"

ENTRYPOINT ["dotnet", "WebsiteMonitor.dll"]
