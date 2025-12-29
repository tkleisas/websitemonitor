// WebsiteMonitor JavaScript
// HTMX and Alpine.js integration

// Initialize when DOM is loaded
document.addEventListener('DOMContentLoaded', function() {
    initializeHTMX();
    initializeAlpine();
    initializeNotifications();
    initializeTheme();
    initializeUIComponents();
});

// HTMX configuration and extensions
function initializeHTMX() {
    // Add CSRF token to all HTMX requests
    document.body.addEventListener('htmx:configRequest', function(event) {
        const csrfToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (csrfToken) {
            event.detail.headers['RequestVerificationToken'] = csrfToken;
        }
        
        // Add loading class to body during requests
        document.body.classList.add('htmx-request');
    });

    // Remove loading class after request
    document.body.addEventListener('htmx:afterRequest', function() {
        document.body.classList.remove('htmx-request');
    });

    // Handle HTMX errors
    document.body.addEventListener('htmx:responseError', function(event) {
        console.error('HTMX request failed:', event.detail);
        showNotification('An error occurred. Please try again.', 'is-danger');
    });

    // Show loading indicators
    document.body.addEventListener('htmx:beforeRequest', function(event) {
        const target = event.detail.target;
        if (target) {
            target.classList.add('is-loading');
        }
    });

    document.body.addEventListener('htmx:afterRequest', function(event) {
        const target = event.detail.target;
        if (target) {
            target.classList.remove('is-loading');
        }
    });
    
    // Handle authentication redirects
    document.body.addEventListener('htmx:responseError', function(event) {
        if (event.detail.xhr.status === 401) {
            // Redirect to login page
            window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname);
        }
    });
    
    // Initialize HTMX extensions
    if (typeof htmx !== 'undefined') {
        // Add class swapping extension
        htmx.defineExtension('class-tools', {
            onEvent: function(name, evt) {
                if (name === 'htmx:beforeSwap') {
                    const target = evt.detail.target;
                    const classes = target.getAttribute('data-classes');
                    if (classes) {
                        classes.split(' ').forEach(className => {
                            if (className.startsWith('+')) {
                                target.classList.add(className.substring(1));
                            } else if (className.startsWith('-')) {
                                target.classList.remove(className.substring(1));
                            } else if (className.startsWith('~')) {
                                target.classList.toggle(className.substring(1));
                            }
                        });
                    }
                }
            }
        });
    }
}

// Alpine.js store and components
function initializeAlpine() {
    // Initialize Alpine.js components
    if (typeof Alpine !== 'undefined') {
        // Add global components
        Alpine.data('dropdown', () => ({
            open: false,
            toggle() {
                this.open = !this.open;
            },
            close() {
                this.open = false;
            }
        }));
        
        Alpine.data('modal', () => ({
            open: false,
            toggle() {
                this.open = !this.open;
            },
            close() {
                this.open = false;
            }
        }));
        
        Alpine.data('tabs', () => ({
            activeTab: 0,
            setActiveTab(index) {
                this.activeTab = index;
            }
        }));
        
        Alpine.data('accordion', () => ({
            open: false,
            toggle() {
                this.open = !this.open;
            }
        }));
        
        // Global store for UI state
        Alpine.store('ui', {
            sidebarOpen: false,
            notifications: [],
            theme: localStorage.getItem('theme') || 'light',
            
            toggleSidebar() {
                this.sidebarOpen = !this.sidebarOpen;
            },
            
            addNotification(message, type = 'info') {
                this.notifications.push({
                    id: Date.now(),
                    message,
                    type,
                    timestamp: new Date()
                });
            },
            
            removeNotification(id) {
                this.notifications = this.notifications.filter(n => n.id !== id);
            },
            
            setTheme(theme) {
                this.theme = theme;
                localStorage.setItem('theme', theme);
                setTheme(theme);
            }
        });
    }
}

// Notification system
function initializeNotifications() {
    // Create notification container if it doesn't exist
    if (!document.getElementById('notification-container')) {
        const container = document.createElement('div');
        container.id = 'notification-container';
        container.className = 'notification-container';
        container.style.cssText = `
            position: fixed;
            top: 20px;
            right: 20px;
            z-index: 9999;
            max-width: 400px;
        `;
        document.body.appendChild(container);
    }
}

// Theme initialization
function initializeTheme() {
    // Load saved theme preference
    const savedTheme = localStorage.getItem('theme') || 'light';
    setTheme(savedTheme);
    
    // Initialize theme toggle if it exists
    const themeToggle = document.getElementById('theme-toggle');
    if (themeToggle) {
        themeToggle.checked = savedTheme === 'dark';
        themeToggle.addEventListener('change', function() {
            const theme = this.checked ? 'dark' : 'light';
            setTheme(theme);
            localStorage.setItem('theme', theme);
            
            // Update Alpine store if it exists
            if (typeof Alpine !== 'undefined' && Alpine.store('ui')) {
                Alpine.store('ui').theme = theme;
            }
        });
    }
}

// Initialize UI components
function initializeUIComponents() {
    // Add delete button functionality to all notifications
    document.querySelectorAll('.notification .delete').forEach(button => {
        button.addEventListener('click', function() {
            this.parentElement.remove();
        });
    });
    
    // Initialize tooltips
    initializeTooltips();
    
    // Initialize modals
    initializeModals();
    
    // Initialize dropdowns
    initializeDropdowns();
    
    // Initialize tabs
    initializeTabs();
    
    // Initialize accordions
    initializeAccordions();
}

// Initialize tooltips
function initializeTooltips() {
    const tooltipElements = document.querySelectorAll('[title]');
    tooltipElements.forEach(element => {
        if (!element.hasAttribute('data-tooltip')) {
            const title = element.getAttribute('title');
            if (title) {
                element.setAttribute('data-tooltip', title);
                element.removeAttribute('title');
            }
        }
    });
}

// Initialize modals
function initializeModals() {
    document.querySelectorAll('.modal .delete, .modal .modal-close, .modal .modal-background').forEach(element => {
        element.addEventListener('click', function() {
            this.closest('.modal').classList.remove('is-active');
        });
    });
    
    document.querySelectorAll('[data-toggle="modal"]').forEach(element => {
        element.addEventListener('click', function() {
            const modalId = this.getAttribute('data-target');
            const modal = document.getElementById(modalId);
            if (modal) {
                modal.classList.add('is-active');
            }
        });
    });
}

// Initialize dropdowns
function initializeDropdowns() {
    // Close dropdowns when clicking outside
    document.addEventListener('click', function(event) {
        if (!event.target.closest('.dropdown')) {
            document.querySelectorAll('.dropdown.is-active').forEach(dropdown => {
                dropdown.classList.remove('is-active');
            });
        }
    });
    
    // Toggle dropdowns
    document.querySelectorAll('.dropdown-trigger').forEach(trigger => {
        trigger.addEventListener('click', function(event) {
            event.stopPropagation();
            const dropdown = this.closest('.dropdown');
            if (dropdown) {
                dropdown.classList.toggle('is-active');
            }
        });
    });
}

// Initialize tabs
function initializeTabs() {
    document.querySelectorAll('.tabs li').forEach(tab => {
        tab.addEventListener('click', function() {
            const tabGroup = this.closest('.tabs');
            const tabIndex = Array.from(tabGroup.querySelectorAll('li')).indexOf(this);
            
            // Update active tab
            tabGroup.querySelectorAll('li').forEach(t => t.classList.remove('is-active'));
            this.classList.add('is-active');
            
            // Show corresponding content
            const tabContentId = tabGroup.getAttribute('data-target');
            if (tabContentId) {
                const tabContent = document.getElementById(tabContentId);
                if (tabContent) {
                    tabContent.querySelectorAll('.tab-content').forEach(content => {
                        content.classList.remove('is-active');
                    });
                    tabContent.querySelectorAll('.tab-content')[tabIndex]?.classList.add('is-active');
                }
            }
        });
    });
}

// Initialize accordions
function initializeAccordions() {
    document.querySelectorAll('.accordion-header').forEach(header => {
        header.addEventListener('click', function() {
            const accordion = this.closest('.accordion');
            const content = this.nextElementSibling;
            
            accordion.classList.toggle('is-active');
            if (content) {
                if (accordion.classList.contains('is-active')) {
                    content.style.maxHeight = content.scrollHeight + 'px';
                } else {
                    content.style.maxHeight = null;
                }
            }
        });
    });
}

// Set theme
function setTheme(theme) {
    if (theme === 'dark') {
        document.documentElement.classList.add('dark-theme');
        document.documentElement.setAttribute('data-theme', 'dark');
    } else {
        document.documentElement.classList.remove('dark-theme');
        document.documentElement.setAttribute('data-theme', 'light');
    }
}

// Show notification function
function showNotification(message, type = 'is-info', duration = 5000) {
    const container = document.getElementById('notification-container');
    if (!container) return;

    const notification = document.createElement('div');
    notification.className = `notification ${type}`;
    notification.innerHTML = `
        <button class="delete" onclick="this.parentElement.remove()"></button>
        ${message}
    `;

    container.appendChild(notification);

    // Auto-remove after duration
    if (duration > 0) {
        setTimeout(() => {
            if (notification.parentElement) {
                notification.remove();
            }
        }, duration);
    }

    return notification;
}

// Form validation helpers
function validateForm(form) {
    let isValid = true;
    const inputs = form.querySelectorAll('input[required], select[required], textarea[required]');
    
    inputs.forEach(input => {
        if (!input.value.trim()) {
            input.classList.add('is-danger');
            isValid = false;
        } else {
            input.classList.remove('is-danger');
        }
    });

    return isValid;
}

// URL validation
function isValidUrl(string) {
    try {
        new URL(string);
        return true;
    } catch (_) {
        return false;
    }
}

// Format date/time
function formatDateTime(date) {
    if (!date) return 'Never';
    
    const d = new Date(date);
    return d.toLocaleString();
}

// Format time ago
function timeAgo(date) {
    if (!date) return 'Never';
    
    const seconds = Math.floor((new Date() - new Date(date)) / 1000);
    
    let interval = Math.floor(seconds / 31536000);
    if (interval >= 1) return interval + ' year' + (interval === 1 ? '' : 's') + ' ago';
    
    interval = Math.floor(seconds / 2592000);
    if (interval >= 1) return interval + ' month' + (interval === 1 ? '' : 's') + ' ago';
    
    interval = Math.floor(seconds / 86400);
    if (interval >= 1) return interval + ' day' + (interval === 1 ? '' : 's') + ' ago';
    
    interval = Math.floor(seconds / 3600);
    if (interval >= 1) return interval + ' hour' + (interval === 1 ? '' : 's') + ' ago';
    
    interval = Math.floor(seconds / 60);
    if (interval >= 1) return interval + ' minute' + (interval === 1 ? '' : 's') + ' ago';
    
    return 'just now';
}

// Copy to clipboard
function copyToClipboard(text) {
    navigator.clipboard.writeText(text).then(() => {
        showNotification('Copied to clipboard!', 'is-success', 2000);
    }).catch(err => {
        console.error('Failed to copy: ', err);
        showNotification('Failed to copy to clipboard', 'is-danger');
    });
}

// Toggle password visibility
function togglePasswordVisibility(inputId) {
    const input = document.getElementById(inputId);
    if (!input) return;
    
    const type = input.getAttribute('type') === 'password' ? 'text' : 'password';
    input.setAttribute('type', type);
    
    // Toggle icon
    const icon = document.querySelector(`[data-toggle="${inputId}"] i`);
    if (icon) {
        icon.className = type === 'password' ? 'fas fa-eye' : 'fas fa-eye-slash';
    }
}

// HTMX helper functions
function htmxTrigger(element, event = 'click') {
    if (typeof htmx !== 'undefined' && element) {
        htmx.trigger(element, event);
    }
}

function htmxSwap(target, url) {
    if (typeof htmx !== 'undefined' && target) {
        htmx.ajax('GET', url, target);
    }
}

// Debounce function for performance
function debounce(func, wait) {
    let timeout;
    return function executedFunction(...args) {
        const later = () => {
            clearTimeout(timeout);
            func(...args);
        };
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
}

// Throttle function for performance
function throttle(func, limit) {
    let inThrottle;
    return function() {
        const args = arguments;
        const context = this;
        if (!inThrottle) {
            func.apply(context, args);
            inThrottle = true;
            setTimeout(() => inThrottle = false, limit);
        }
    };
}

// Export functions to global scope
window.showNotification = showNotification;
window.validateForm = validateForm;
window.isValidUrl = isValidUrl;
window.formatDateTime = formatDateTime;
window.timeAgo = timeAgo;
window.copyToClipboard = copyToClipboard;
window.togglePasswordVisibility = togglePasswordVisibility;
window.htmxTrigger = htmxTrigger;
window.htmxSwap = htmxSwap;
window.debounce = debounce;
window.throttle = throttle;