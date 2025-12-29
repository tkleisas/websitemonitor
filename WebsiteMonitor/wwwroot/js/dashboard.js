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
            
            // Show success notification
            showNotification('Dashboard updated successfully', 'success');
        }
    });
    
    // Handle errors in HTMX requests
    document.body.addEventListener('htmx:responseError', function(evt) {
        console.error('HTMX request error:', evt.detail);
        showNotification('Error updating dashboard. Please try again.', 'danger');
    });
    
    // Handle chart data loading
    document.body.addEventListener('htmx:afterRequest', function(evt) {
        if (evt.detail.requestConfig.path.includes('ChartData')) {
            try {
                const response = JSON.parse(evt.detail.xhr.responseText);
                if (response.error) {
                    console.error('Chart data error:', response.error);
                    showNotification('Error loading chart data: ' + response.error, 'danger');
                } else {
                    updateCharts(response);
                }
            } catch (error) {
                console.error('Error parsing chart data:', error);
                showNotification('Error loading chart data', 'danger');
            }
        }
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
    
    // Add tooltips to last check times
    const lastCheckTimes = document.querySelectorAll('.last-check-time[title]');
    lastCheckTimes.forEach(element => {
        if (!element.hasAttribute('data-tooltip')) {
            const title = element.getAttribute('title');
            if (title) {
                element.setAttribute('data-tooltip', title);
                element.removeAttribute('title');
            }
        }
    });
    
    // Add tooltips to response time indicators
    const responseTimeIndicators = document.querySelectorAll('.response-time-indicator');
    responseTimeIndicators.forEach(element => {
        if (!element.hasAttribute('data-tooltip')) {
            const text = element.textContent.trim();
            const className = element.className;
            let tooltip = '';
            
            if (className.includes('fast')) {
                tooltip = 'Fast response time (< 500ms)';
            } else if (className.includes('medium')) {
                tooltip = 'Medium response time (500ms - 2000ms)';
            } else if (className.includes('slow')) {
                tooltip = 'Slow response time (> 2000ms)';
            }
            
            if (tooltip) {
                element.setAttribute('data-tooltip', tooltip);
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
    // Get chart data from server
    fetch('/Dashboard?handler=ChartData')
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
            showNotification('Error loading chart data: ' + error.message, 'danger');
            showChartError('Unable to load chart data. Please try again later.');
        });
}

// Update charts with new data
function updateCharts(chartData) {
    // Clear any existing chart errors
    clearChartErrors();
    
    // Status chart (line chart)
    const statusCtx = document.getElementById('statusChart')?.getContext('2d');
    if (statusCtx && chartData.statusData) {
        if (window.statusChart) {
            window.statusChart.destroy();
        }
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
                    },
                    tooltip: {
                        mode: 'index',
                        intersect: false,
                        callbacks: {
                            label: function(context) {
                                return `${context.dataset.label}: ${context.parsed.y}`;
                            }
                        }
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
    
    // Response time chart (line chart)
    const responseTimeCtx = document.getElementById('responseTimeChart')?.getContext('2d');
    if (responseTimeCtx && chartData.responseTimeData) {
        if (window.responseTimeChart) {
            window.responseTimeChart.destroy();
        }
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
                    },
                    tooltip: {
                        mode: 'index',
                        intersect: false,
                        callbacks: {
                            label: function(context) {
                                return `${context.dataset.label}: ${context.parsed.y.toFixed(0)} ms`;
                            }
                        }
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
    
    // Status distribution chart (doughnut chart)
    const statusDistributionCtx = document.getElementById('statusDistributionChart')?.getContext('2d');
    if (statusDistributionCtx && chartData.statusDistribution) {
        if (window.statusDistributionChart) {
            window.statusDistributionChart.destroy();
        }
        window.statusDistributionChart = new Chart(statusDistributionCtx, {
            type: 'doughnut',
            data: chartData.statusDistribution,
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: true,
                        position: 'right'
                    },
                    tooltip: {
                        callbacks: {
                            label: function(context) {
                                const label = context.label || '';
                                const value = context.raw || 0;
                                const total = context.dataset.data.reduce((a, b) => a + b, 0);
                                const percentage = Math.round((value / total) * 100);
                                return `${label}: ${value} (${percentage}%)`;
                            }
                        }
                    }
                }
            }
        });
    }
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
        // Enable auto-refresh
        if (statsContainer) {
            statsContainer.setAttribute('hx-trigger', 'load, every 30s');
        }
        if (websitesContainer) {
            websitesContainer.setAttribute('hx-trigger', 'load, every 30s');
        }
        
        // Start chart refresh if not already started
        if (!window.chartRefreshInterval) {
            setupChartRefresh();
        }
    } else {
        // Disable auto-refresh
        if (statsContainer) {
            statsContainer.setAttribute('hx-trigger', 'load');
        }
        if (websitesContainer) {
            websitesContainer.setAttribute('hx-trigger', 'load');
        }
        
        // Stop chart refresh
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
    if (statsContainer) {
        htmx.trigger(statsContainer, 'htmx:trigger');
    }
}

function refreshWebsites() {
    const websitesContainer = document.getElementById('websites-container');
    if (websitesContainer) {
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
    const chartContainers = document.querySelectorAll('.card-content canvas');
    chartContainers.forEach(container => {
        const errorDiv = document.createElement('div');
        errorDiv.className = 'chart-error has-text-centered has-text-danger';
        errorDiv.innerHTML = `
            <i class="fas fa-exclamation-triangle mr-2"></i>
            ${message}
        `;
        container.parentElement.appendChild(errorDiv);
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
    
    if (window.statusChart) {
        window.statusChart.destroy();
    }
    
    if (window.responseTimeChart) {
        window.responseTimeChart.destroy();
    }
    
    if (window.statusDistributionChart) {
        window.statusDistributionChart.destroy();
    }
});

// Initialize when HTMX loads new content
document.addEventListener('htmx:afterSwap', function() {
    // Re-initialize dashboard if we're on the dashboard page
    if (window.location.pathname.includes('/Dashboard')) {
        initDashboard();
        initCharts();
        initAutoRefresh();
    }
});