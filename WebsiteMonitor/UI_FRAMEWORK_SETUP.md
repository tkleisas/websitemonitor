# UI Framework Setup Guide

## Quick Start

The UI framework is already fully integrated into the WebsiteMonitor application. To verify everything is working:

1. Run the application: `dotnet run`
2. Navigate to: `/UIFrameworkTest`
3. Test all UI components on the test page

## Framework Versions

- **Bulma CSS**: 1.0.0
- **Font Awesome**: 6.5.1
- **HTMX**: 1.9.12
- **Alpine.js**: 3.13.10
- **Chart.js**: Latest (via CDN)

## Adding New Pages

When creating new Razor Pages, they will automatically use the `_Layout.cshtml` which includes all UI frameworks.

### Basic Page Template
```html
@page
@model YourNamespace.YourPageModel
@{
    ViewData["Title"] = "Page Title";
}

<div class="container">
    <h1 class="title">@ViewData["Title"]</h1>
    
    <!-- Your content here -->
    
</div>

@section Scripts {
    <!-- Page-specific JavaScript -->
}
```

## Customizing Styles

### Adding Custom CSS
1. Edit `wwwroot/css/site.css`
2. Use CSS variables for consistent theming:
```css
:root {
    --primary-color: #00d1b2;
    --secondary-color: #3273dc;
    --success-color: #23d160;
    --danger-color: #ff3860;
    --warning-color: #ffdd57;
    --info-color: #209cee;
}
```

### Adding Utility Classes
Add new utility classes to the bottom of `site.css`:
```css
/* Custom utility classes */
.your-utility-class {
    /* styles */
}
```

## JavaScript Integration

### Global Functions
The following functions are available globally via `site.js`:
- `showNotification(message, type, duration)` - Show toast notification
- `validateForm(form)` - Validate required form fields
- `copyToClipboard(text)` - Copy text to clipboard
- `formatDateTime(date)` - Format date for display
- `timeAgo(date)` - Relative time formatting

### HTMX Usage
```html
<!-- Basic HTMX example -->
<button hx-get="/api/data" 
        hx-target="#result"
        hx-indicator="#loading">
    Load Data
</button>
<div id="loading" class="htmx-indicator">Loading...</div>
<div id="result"></div>
```

### Alpine.js Components
```html
<!-- Dropdown component -->
<div x-data="dropdown">
    <button @click="toggle()">Toggle Dropdown</button>
    <div x-show="open">Dropdown Content</div>
</div>

<!-- Modal component -->
<div x-data="modal">
    <button @click="toggle()">Open Modal</button>
    <div x-show="open" class="modal is-active">Modal Content</div>
</div>
```

## Authentication-Aware UI

The navigation automatically adjusts based on authentication state:

### Navigation Items
- **All Users**: Home, Dashboard, Websites
- **Authenticated Users**: User dropdown (Profile, Change Password, Logout)
- **Admin Users**: Admin dropdown (Users, Test Email, Test Monitoring)

### Alpine.js Auth Store
```javascript
// Access authentication state
Alpine.store('auth').isAuthenticated  // true/false
Alpine.store('auth').username         // Current username
Alpine.store('auth').isAdmin          // true/false
```

## Responsive Design

The layout uses Bulma's responsive grid system:

### Grid Columns
```html
<div class="columns">
    <div class="column is-12-mobile is-6-tablet is-4-desktop">
        <!-- Responsive column -->
    </div>
</div>
```

### Breakpoints
- **Mobile**: < 768px
- **Tablet**: 768px - 1023px
- **Desktop**: ≥ 1024px

## Testing

### UI Framework Test Page
Visit `/UIFrameworkTest` to test:
- Bulma components (forms, buttons, cards)
- Font Awesome icons
- HTMX dynamic loading
- Alpine.js interactivity
- JavaScript functions
- Responsive design

### Manual Testing Checklist
- [ ] Navigation works on mobile/desktop
- [ ] Icons display correctly
- [ ] Notifications appear and dismiss
- [ ] Forms validate properly
- [ ] HTMX requests work
- [ ] Alpine.js components are interactive
- [ ] Theme toggle works
- [ ] Authentication-aware UI functions

## Troubleshooting

### Common Issues

1. **Icons not displaying**
   - Check Font Awesome CSS is loaded
   - Verify icon class names (fas vs fab)
   - Check network tab for failed requests

2. **HTMX not working**
   - Verify HTMX script is loaded
   - Check browser console for errors
   - Ensure proper `hx-` attributes

3. **Alpine.js components not interactive**
   - Verify Alpine.js is loaded
   - Check `x-data` initialization
   - Look for JavaScript errors

4. **Styles not applying**
   - Check Bulma CSS is loaded
   - Verify custom CSS is included
   - Check for CSS specificity issues

### Debugging Tools
- Browser Developer Tools (F12)
- Network tab for resource loading
- Console for JavaScript errors
- Elements tab for CSS debugging

## Updating Frameworks

### CDN Updates
Update the CDN links in `_Layout.cshtml` with new versions.

### Local Files
Download updated library files to `wwwroot/lib/` directories.

### Version Compatibility
Test thoroughly after updating any framework version.