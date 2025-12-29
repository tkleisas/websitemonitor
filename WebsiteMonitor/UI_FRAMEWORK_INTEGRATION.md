# UI Framework Integration Documentation

## Overview
The WebsiteMonitor application uses a modern UI stack consisting of:
- **Bulma CSS** for styling and responsive design
- **Font Awesome** for icons
- **HTMX** for dynamic content updates without full page reloads
- **Alpine.js** for client-side interactivity

## File Structure

### Layout Files
- `Pages/Shared/_Layout.cshtml` - Main layout with navigation and framework includes
- `Pages/_ViewImports.cshtml` - Global imports and tag helpers
- `Pages/_ViewStart.cshtml` - Layout initialization

### CSS Files
- `wwwroot/css/site.css` - Custom styles and Bulma enhancements
- `wwwroot/lib/bulma/css/bulma.min.css` - Bulma CSS framework (local fallback)

### JavaScript Files
- `wwwroot/js/site.js` - Main JavaScript with HTMX and Alpine.js integration
- `wwwroot/js/dashboard.js` - Dashboard-specific JavaScript
- `wwwroot/lib/htmx/htmx.min.js` - HTMX library (local fallback)
- `wwwroot/lib/alpinejs/alpine.min.js` - Alpine.js library (local fallback)
- `wwwroot/lib/chart.js/chart.umd.js` - Chart.js for dashboard charts

### Font Files
- `wwwroot/lib/font-awesome/css/all.min.css` - Font Awesome CSS (local fallback)
- `wwwroot/lib/font-awesome/webfonts/` - Font Awesome webfonts

## Framework Integration Details

### Bulma CSS Integration
- **CDN**: `https://cdn.jsdelivr.net/npm/bulma@1.0.0/css/bulma.min.css`
- **Local Fallback**: `~/lib/bulma/css/bulma.min.css`
- **Custom Styles**: Extended in `site.css` with custom variables and components
- **Responsive Design**: Uses Bulma's responsive grid system and components

### Font Awesome Integration
- **CDN**: `https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.1/css/all.min.css`
- **Local Fallback**: `~/lib/font-awesome/css/all.min.css`
- **Webfonts**: Local webfonts for offline support
- **Usage**: Icons used throughout navigation, buttons, and status indicators

### HTMX Integration
- **CDN**: `https://unpkg.com/htmx.org@1.9.12`
- **Local Fallback**: `~/lib/htmx/htmx.min.js`
- **Configuration**: Custom configuration in `site.js` for CSRF tokens and error handling
- **Features**:
  - Dynamic content loading
  - Form submissions without page refresh
  - Polling for real-time updates
  - Loading indicators

### Alpine.js Integration
- **CDN**: `https://cdn.jsdelivr.net/npm/alpinejs@3.13.10/dist/cdn.min.js`
- **Local Fallback**: `~/lib/alpinejs/alpine.min.js`
- **Components**: Dropdowns, modals, tabs, accordions
- **Stores**: Authentication state, UI state, notifications
- **Features**:
  - Reactive UI components
  - Client-side state management
  - Interactive elements without complex JavaScript

## Key Features

### Responsive Navigation
- Mobile-friendly hamburger menu
- Role-based menu items (Admin vs User)
- Authentication-aware navigation
- Theme toggle

### Notification System
- Toast notifications with auto-dismiss
- Multiple notification types (success, error, warning, info)
- Positioned in top-right corner
- Accessible via JavaScript API

### Theme Support
- Light/dark theme toggle
- Theme persistence in localStorage
- Custom CSS variables for theming
- Smooth transitions

### Form Handling
- HTMX-powered form submissions
- Real-time validation
- Loading states
- Error handling

### Dynamic Content
- HTMX for partial page updates
- Alpine.js for interactive components
- Chart.js for data visualization
- Real-time polling for dashboard updates

## Usage Examples

### Adding Icons
```html
<i class="fas fa-home"></i> <!-- Solid icon -->
<i class="fab fa-github"></i> <!-- Brand icon -->
```

### Using Bulma Components
```html
<div class="card">
    <div class="card-header">
        <p class="card-header-title">Title</p>
    </div>
    <div class="card-content">
        Content here
    </div>
</div>
```

### HTMX Attributes
```html
<button hx-get="/api/data" hx-target="#result">
    Load Data
</button>
<div id="result"></div>
```

### Alpine.js Components
```html
<div x-data="{ open: false }">
    <button @click="open = !open">Toggle</button>
    <div x-show="open">Content</div>
</div>
```

## Testing
A test page is available at `/UIFrameworkTest` to verify all UI framework components are working correctly.

## Browser Support
- Modern browsers (Chrome, Firefox, Safari, Edge)
- Responsive design for mobile devices
- Progressive enhancement for older browsers

## Performance Considerations
- CDN usage for faster initial loads
- Local fallbacks for offline/network issues
- Lazy loading of non-critical resources
- Minified production assets