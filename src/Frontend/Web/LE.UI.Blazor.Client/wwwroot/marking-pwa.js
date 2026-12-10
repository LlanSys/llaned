// Registers the marking-area service worker. Scope /marking keeps it away from the server-rendered app.
// The worker keeps the files this page loads so /marking opens without a connection (see marking-sw.js); the page
// lists them from resource timing, so keep room for every WebAssembly file.
performance.setResourceTimingBufferSize?.(2000);

if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/marking-sw.js', { scope: '/marking', updateViaCache: 'none' })
        .catch((error) => console.warn('Marking service worker registration failed:', error));
}
