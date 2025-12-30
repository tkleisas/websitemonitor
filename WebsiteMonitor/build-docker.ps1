# Build and package WebsiteMonitor for Docker deployment
# PowerShell script for Windows

param(
    [string]$ImageTag = "latest"
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectName = "WebsiteMonitor"
$ImageName = "websitemonitor"
$TarFile = "${ImageName}-${ImageTag}.tar"

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Building ${ProjectName}" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan

# Clean previous builds
Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
if (Test-Path "$ScriptDir\publish") {
    Remove-Item -Recurse -Force "$ScriptDir\publish"
}
if (Test-Path "$ScriptDir\$TarFile") {
    Remove-Item -Force "$ScriptDir\$TarFile"
}
if (Test-Path "$ScriptDir\$TarFile.gz") {
    Remove-Item -Force "$ScriptDir\$TarFile.gz"
}

# Restore dependencies
Write-Host "Restoring dependencies..." -ForegroundColor Yellow
dotnet restore "$ScriptDir\$ProjectName.csproj"

# Publish the application (framework-dependent for smaller image size)
Write-Host "Publishing application..." -ForegroundColor Yellow
dotnet publish "$ScriptDir\$ProjectName.csproj" `
    -c Release `
    -o "$ScriptDir\publish" `
    --no-restore

# Remove development files from publish folder
Write-Host "Cleaning up publish folder..." -ForegroundColor Yellow
$devSettings = "$ScriptDir\publish\appsettings.Development.json"
if (Test-Path $devSettings) {
    Remove-Item -Force $devSettings
}

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Building Docker image" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan

# Build Docker image
docker build -t "${ImageName}:${ImageTag}" "$ScriptDir"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Docker build failed!" -ForegroundColor Red
    exit 1
}

# Save Docker image to tar file
Write-Host "Saving Docker image to ${TarFile}..." -ForegroundColor Yellow
docker save -o "$ScriptDir\$TarFile" "${ImageName}:${ImageTag}"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Docker save failed!" -ForegroundColor Red
    exit 1
}

# Get file size
$FileSize = (Get-Item "$ScriptDir\$TarFile").Length / 1MB
$FileSizeFormatted = "{0:N2} MB" -f $FileSize

Write-Host "==========================================" -ForegroundColor Green
Write-Host "Build complete!" -ForegroundColor Green
Write-Host "==========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Files created:" -ForegroundColor White
Write-Host "  - publish\              : Published application files" -ForegroundColor Gray
Write-Host "  - $TarFile              : Docker image archive ($FileSizeFormatted)" -ForegroundColor Gray
Write-Host ""
Write-Host "To load the image on another machine:" -ForegroundColor White
Write-Host "  docker load -i $TarFile" -ForegroundColor Gray
Write-Host ""
Write-Host "To run with docker-compose:" -ForegroundColor White
Write-Host "  docker-compose up -d" -ForegroundColor Gray
Write-Host ""
Write-Host "The app will be available at: http://localhost:5001/monitor" -ForegroundColor Cyan
