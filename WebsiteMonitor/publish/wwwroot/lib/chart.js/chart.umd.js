/* Chart.js - Local fallback version */
/* This is a placeholder file. In production, download the actual Chart.js from: */
/* https://cdn.jsdelivr.net/npm/chart.js/dist/chart.umd.js */

/* For development, you can download the file and replace this placeholder */
/* or use the CDN version which is the primary source in _Layout.cshtml */

console.log('Chart.js placeholder loaded. Using CDN version is recommended.');

// Minimal Chart.js-like functionality for fallback
if (typeof Chart === 'undefined') {
  window.Chart = {
    version: '4.4.0 (placeholder)',
    register: function() {
      console.log('Chart.js placeholder register called');
    },
    getChart: function(id) {
      console.log('Chart.js placeholder getChart called for:', id);
      return null;
    }
  };
}