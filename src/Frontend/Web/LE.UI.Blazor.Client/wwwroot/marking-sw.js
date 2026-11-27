// Service worker for the /marking area. Phase 0 skeleton: it installs, takes control and passes every
// request to the network. Offline caching of the app shell and review bundles arrives in roadmap Phase 5.
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (event) => event.waitUntil(self.clients.claim()));
self.addEventListener('fetch', () => { });