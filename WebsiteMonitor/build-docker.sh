#!/bin/bash
# Build and package WebsiteMonitor for Docker deployment

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_NAME="WebsiteMonitor"
IMAGE_NAME="websitemonitor"
IMAGE_TAG="${1:-latest}"
TAR_FILE="${IMAGE_NAME}-${IMAGE_TAG}.tar"

echo "=========================================="
echo "Building ${PROJECT_NAME}"
echo "=========================================="

# Clean previous builds
echo "Cleaning previous builds..."
rm -rf "${SCRIPT_DIR}/publish"
rm -f "${SCRIPT_DIR}/${TAR_FILE}"

# Restore dependencies
echo "Restoring dependencies..."
dotnet restore "${SCRIPT_DIR}/${PROJECT_NAME}.csproj"

# Publish the application
echo "Publishing application..."
dotnet publish "${SCRIPT_DIR}/${PROJECT_NAME}.csproj" \
    -c Release \
    -o "${SCRIPT_DIR}/publish" \
    --no-restore

# Remove development files from publish folder
echo "Cleaning up publish folder..."
rm -f "${SCRIPT_DIR}/publish/appsettings.Development.json" 2>/dev/null || true

echo "=========================================="
echo "Building Docker image"
echo "=========================================="

# Build Docker image
docker build -t "${IMAGE_NAME}:${IMAGE_TAG}" "${SCRIPT_DIR}"

# Save Docker image to tar file
echo "Saving Docker image to ${TAR_FILE}..."
docker save -o "${SCRIPT_DIR}/${TAR_FILE}" "${IMAGE_NAME}:${IMAGE_TAG}"

# Compress the tar file
echo "Compressing tar file..."
gzip -f "${SCRIPT_DIR}/${TAR_FILE}"

echo "=========================================="
echo "Build complete!"
echo "=========================================="
echo ""
echo "Files created:"
echo "  - publish/           : Published application files"
echo "  - ${TAR_FILE}.gz     : Docker image archive"
echo ""
echo "To load the image on another machine:"
echo "  gunzip ${TAR_FILE}.gz"
echo "  docker load -i ${TAR_FILE}"
echo ""
echo "To run with docker-compose:"
echo "  docker-compose up -d"
echo ""
echo "The app will be available at: http://localhost:5001/monitor"
