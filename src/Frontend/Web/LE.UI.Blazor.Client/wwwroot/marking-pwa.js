// Registers the marking-area service worker. Scope /marking keeps it away from the server-rendered app.
if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/marking-sw.js', { scope: '/marking' })
        .catch((error) => console.warn('Marking service worker registration failed:', error));
}