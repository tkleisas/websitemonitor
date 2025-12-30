// Dashboard JavaScript for WebsiteMonitor

document.addEventListener('DOMContentLoaded', function() {
    console.log('Dashboard JavaScript loaded');
    
    // Initialize dashboard components
    initDashboard();
    
    // Initialize charts
    initCharts();
    
    // Initialize auto-refresh
    initAutoRefresh();
    
    // Initialize HTMX event handlers for dashboard
    initDashboardHtmxHandlers();
    
    // Initialize keyboard shortcuts
    initKeyboardShortcuts();
});

// Get the base path from the current page URL
function getBasePath() {
    // Get the base path from a meta tag or calculate from current URL
    const metaBase = document.querySelector('base')?.getAttribute('href');
    if (metaBase) {
        return metaBase.replace(/\/$/, ''); // Remove trailing slash
    }
    
    // Calculate from current URL - assume Dashboard is at /Dashboard
    const path = window.location.pathname;
    const dashboardIndex = path.indexOf('/Dashboard');
    if (dashboardIndex > 0) {
        return path.substring(0, dashboardIndex);
    }
    
    // Check if path starts with a known base path pattern
    const pathParts = path.split('/').filter(p => p);
    if (pathParts.length > 1 && pathParts[0] !== 'Dashboard') {
        return '/' + pathParts[0];
    }
    
    return '';
}

// Safely destroy a chart
function destroyChart(chart) {
    if (chart && typeof chart.destroy === 'function') {
        try {
            chart.destroy();
        } catch (e) {
            console.warn('Error destroying chart:', e);
        }
    }
    return null;
}

// Initialize dashboard components
function initDashboard() {
    // Update last updated time
    updateLastUpdatedTime();
    
    // Initialize tooltips
    initTooltips();
    
    // Initialize response time indicators
    initResponseTimeIndicators();
}

// Initialize charts
function initCharts() {
    // Check if Chart.js is available
    if (typeof Chart === 'undefined') {
        console.warn('Chart.js not available. Charts will not be rendered.');
        showChartError('Chart.js library not loaded. Please check your internet connection.');
        return;
    }
    
    // Load chart data
    loadChartData();
    
    // Set up chart refresh
    setupChartRefresh();
}

// Initialize auto-refresh
function initAutoRefresh() {
    const autoRefreshToggle = document.getElementById('auto-refresh-toggle');
    if (!autoRefreshToggle) return;
    
    // Load saved preference
    const savedPreference = localStorage.getItem('dashboardAutoRefresh');
    if (savedPreference !== null) {
        autoRefreshToggle.checked = savedPreference === 'true';
    }
    
    // Update auto-refresh state
    updateAutoRefreshState(autoRefreshToggle.checked);
    
    // Add event listener for toggle
    autoRefreshToggle.addEventListener('change', function() {
        updateAutoRefreshState(this.checked);
        localStorage.setItem('dashboardAutoRefresh', this.checked.toString());
        
        // Show notification
        showNotification(
            this.checked ? 'Auto-refresh enabled' : 'Auto-refresh disabled',
            this.checked ? 'success' : 'info'
        );
    });
}

// Initialize HTMX event handlers for dashboard
function initDashboardHtmxHandlers() {
    // Update last updated time after HTMX requests
    document.body.addEventListener('htmx:afterSwap', function(evt) {
        if (evt.detail.target.id === 'stats-container' || 
            evt.detail.target.id === 'websites-container') {
            updateLastUpdatedTime();
            
            // Re-initialize tooltips after content swap
            initTooltips();
            
            // Re-initialize response time indicators
            initResponseTimeIndicators();
        }
    });
    
    // Handle errors in HTMX requests
    document.body.addEventListener('htmx:responseError', function(evt) {
        console.error('HTMX request error:', evt.detail);
        showNotification('Error updating dashboard. Please try again.', 'danger');
    });
}

// Initialize keyboard shortcuts
function initKeyboardShortcuts() {
    document.addEventListener('keydown', function(event) {
        // Don't trigger shortcuts when user is typing in input fields
        if (event.target.tagName === 'INPUT' || 
            event.target.tagName === 'TEXTAREA' || 
            event.target.isContentEditable) {
            return;
        }
        
        // Ctrl/Cmd + R to refresh stats
        if ((event.ctrlKey || event.metaKey) && event.key === 'r') {
            event.preventDefault();
            refreshStats();
            showNotification('Refreshing dashboard stats...', 'info');
            return;
        }
        
        // Ctrl/Cmd + Shift + R to refresh websites
        if ((event.ctrlKey || event.metaKey) && event.shiftKey && event.key === 'r') {
            event.preventDefault();
            refreshWebsites();
            showNotification('Refreshing websites list...', 'info');
            return;
        }
        
        // Ctrl/Cmd + Shift + C to refresh charts
        if ((event.ctrlKey || event.metaKey) && event.shiftKey && event.key === 'c') {
            event.preventDefault();
            refreshCharts();
            showNotification('Refreshing charts...', 'info');
            return;
        }
        
        // Space to toggle auto-refresh
        if (event.key === ' ' && !event.repeat) {
            event.preventDefault();
            toggleAutoRefresh();
            return;
        }
    });
}

// Update last updated time
function updateLastUpdatedTime() {
    const lastUpdatedElement = document.getElementById('last-updated');
    if (lastUpdatedElement) {
        const now = new Date();
        lastUpdatedElement.textContent = `Last updated: ${now.toLocaleTimeString()}`;
        lastUpdatedElement.title = `Last updated at: ${now.toLocaleString()}`;
    }
}

// Initialize tooltips
function initTooltips() {
    // Add tooltips to status indicators
    const statusTags = document.querySelectorAll('.tag[title]');
    statusTags.forEach(tag => {
        if (!tag.hasAttribute('data-tooltip')) {
            const title = tag.getAttribute('title');
            if (title) {
                tag.setAttribute('data-tooltip', title);
                tag.removeAttribute('title');
            }
        }
    });
}

// Initialize response time indicators
function initResponseTimeIndicators() {
    const responseTimeElements = document.querySelectorAll('.response-time-indicator');
    responseTimeElements.forEach(element => {
        const text = element.textContent.trim();
        const match = text.match(/(\d+)\s*ms/);
        if (match) {
            const responseTime = parseInt(match[1]);
            element.className = 'response-time-indicator ' + getResponseTimeClass(responseTime);
        }
    });
}

// Get response time CSS class
function getResponseTimeClass(responseTimeMs) {
    if (responseTimeMs < 500) return 'fast';
    if (responseTimeMs < 2000) return 'medium';
    return 'slow';
}

// Load chart data
function loadChartData() {
    // Check if Chart.js is available
    if (typeof Chart === 'undefined') {
        console.warn('Chart.js not available');
        return;
    }
    
    // Build URL with base path
    const basePath = getBasePath();
    const url = `${basePath}/Dashboard?handler=ChartData`;
    
    console.log('Loading chart data from:', url);
    
    fetch(url)
        .then(response => {
            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }
            return response.json();
        })
        .then(data => {
            if (data.error) {
                throw new Error(data.error);
            }
            updateCharts(data);
        })
        .catch(error => {
            console.error('Error loading chart data:', error);
            showChartError('Unable to load chart data: ' + error.message);
        });
}

// Update charts with new data
function updateCharts(chartData) {
    // Check if Chart.js is available
    if (typeof Chart === 'undefined') {
        console.warn('Chart.js not available');
        return;
    }
    
    // Clear any existing chart errors
    clearChartErrors();
    
    // Status chart (line chart)
    const statusCanvas = document.getElementById('statusChart');
    if (statusCanvas && chartData.statusData) {
        const statusCtx = statusCanvas.getContext('2d');
        if (statusCtx) {
            window.statusChart = destroyChart(window.statusChart);
            window.statusChart = new Chart(statusCtx, {
                type: 'line',
                data: chartData.statusData,
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            display: true,
                            position: 'top'
                        }
                    },
                    scales: {
                        y: {
                            beginAtZero: true,
                            title: {
                                display: true,
                                text: 'Number of Checks'
                            }
                        },
                        x: {
                            title: {
                                display: true,
                                text: 'Time'
                            }
                        }
                    }
                }
            });
        }
    }
    
    // Response time chart (line chart)
    const responseTimeCanvas = document.getElementById('responseTimeChart');
    if (responseTimeCanvas && chartData.responseTimeData) {
        const responseTimeCtx = responseTimeCanvas.getContext('2d');
        if (responseTimeCtx) {
            window.responseTimeChart = destroyChart(window.responseTimeChart);
            window.responseTimeChart = new Chart(responseTimeCtx, {
                type: 'line',
                data: chartData.responseTimeData,
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            display: true,
                            position: 'top'
                        }
                    },
                    scales: {
                        y: {
                            beginAtZero: true,
                            title: {
                                display: true,
                                text: 'Response Time (ms)'
                            }
                        },
                        x: {
                            title: {
                                display: true,
                                text: 'Time'
                            }
                        }
                    }
                }
            });
        }
    }
    
    // Status distribution chart (doughnut chart)
    const statusDistCanvas = document.getElementById('statusDistributionChart');
    if (statusDistCanvas && chartData.statusDistribution) {
        const statusDistCtx = statusDistCanvas.getContext('2d');
        if (statusDistCtx) {
            window.statusDistributionChart = destroyChart(window.statusDistributionChart);
            window.statusDistributionChart = new Chart(statusDistCtx, {
                type: 'doughnut',
                data: chartData.statusDistribution,
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            display: true,
                            position: 'right'
                        }
                    }
                }
            });
        }
    }
    
    console.log('Charts updated successfully');
}

// Set up chart refresh
function setupChartRefresh() {
    // Clear any existing interval
    if (window.chartRefreshInterval) {
        clearInterval(window.chartRefreshInterval);
    }
    
    // Refresh charts every 60 seconds
    window.chartRefreshInterval = setInterval(() => {
        loadChartData();
    }, 60000);
}

// Update auto-refresh state
function updateAutoRefreshState(enabled) {
    const statsContainer = document.getElementById('stats-container');
    const websitesContainer = document.getElementById('websites-container');
    
    if (enabled) {
        if (statsContainer) {
            statsContainer.setAttribute('hx-trigger', 'load, every 30s');
        }
        if (websitesContainer) {
            websitesContainer.setAttribute('hx-trigger', 'load, every 30s');
        }
        if (!window.chartRefreshInterval) {
            setupChartRefresh();
        }
    } else {
        if (statsContainer) {
            statsContainer.setAttribute('hx-trigger', 'load');
        }
        if (websitesContainer) {
            websitesContainer.setAttribute('hx-trigger', 'load');
        }
        if (window.chartRefreshInterval) {
            clearInterval(window.chartRefreshInterval);
            window.chartRefreshInterval = null;
        }
    }
}

// Toggle auto-refresh
function toggleAutoRefresh() {
    const autoRefreshToggle = document.getElementById('auto-refresh-toggle');
    if (autoRefreshToggle) {
        autoRefreshToggle.checked = !autoRefreshToggle.checked;
        autoRefreshToggle.dispatchEvent(new Event('change'));
    }
}

// Manual refresh functions
function refreshStats() {
    const statsContainer = document.getElementById('stats-container');
    if (statsContainer && typeof htmx !== 'undefined') {
        htmx.trigger(statsContainer, 'htmx:trigger');
    }
}

function refreshWebsites() {
    const websitesContainer = document.getElementById('websites-container');
    if (websitesContainer && typeof htmx !== 'undefined') {
        htmx.trigger(websitesContainer, 'htmx:trigger');
    }
}

function refreshCharts() {
    loadChartData();
}

// Show notification
function showNotification(message, type = 'info') {
    const notificationContainer = document.getElementById('notification-container');
    if (!notificationContainer) return;
    
    const notification = document.createElement('div');
    notification.className = `notification is-${type}`;
    notification.innerHTML = `
        <button class="delete" onclick="this.parentElement.remove()"></button>
        ${message}
    `;
    
    notificationContainer.appendChild(notification);
    
    // Auto-remove after 5 seconds
    setTimeout(() => {
        if (notification.parentElement) {
            notification.remove();
        }
    }, 5000);
}

// Show chart error
function showChartError(message) {
    console.error('Chart error:', message);
    const chartContainers = document.querySelectorAll('.chart-container');
    chartContainers.forEach(container => {
        // Check if error already shown
        if (container.querySelector('.chart-error')) return;
        
        const errorDiv = document.createElement('div');
        errorDiv.className = 'chart-error has-text-centered has-text-danger p-3';
        errorDiv.innerHTML = `<i class="fas fa-exclamation-triangle mr-2"></i>${message}`;
        container.appendChild(errorDiv);
    });
}

// Clear chart errors
function clearChartErrors() {
    const chartErrors = document.querySelectorAll('.chart-error');
    chartErrors.forEach(error => error.remove());
}

// Export functions for global use
window.Dashboard = {
    refreshStats,
    refreshWebsites,
    refreshCharts,
    updateAutoRefreshState,
    toggleAutoRefresh,
    initDashboard,
    initCharts,
    showNotification
};

// Clean up on page unload
window.addEventListener('beforeunload', function() {
    if (window.chartRefreshInterval) {
        clearInterval(window.chartRefreshInterval);
    }
    
    window.statusChart = destroyChart(window.statusChart);
    window.responseTimeChart = destroyChart(window.responseTimeChart);
    window.statusDistributionChart = destroyChart(window.statusDistributionChart);
});