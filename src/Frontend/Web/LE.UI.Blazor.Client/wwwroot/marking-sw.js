// Service worker for the offline marking app (/marking).
//
// It keeps the app shell (the /marking page, the WebAssembly runtime and assemblies, styles and scripts) so the app
// opens without a connection. Requests go to the network first; the cache answers when the network fails or is too
// slow and a copy is cached. API calls are never cached: scripts and marks live only in the encrypted store
// (marking-store.js).
//
// Raise VERSION when this file's caching changes; activating a new version deletes the old caches.

const VERSION = 'v1';
const PREFIX = 'llaned-marking-shell-';
const CACHE = PREFIX + VERSION;
const SHELL = '/marking';
const NETWORK_WAIT_MS = 4000;

self.addEventListener('install', (event) => {
    event.waitUntil(caches.open(CACHE).then((cache) => cache.add(SHELL)).catch(() => undefined).then(() => self.skipWaiting()));
});

self.addEventListener('activate', (event) => {
    event.waitUntil(caches.keys()
        .then((names) => Promise.all(names.filter((name) => name.startsWith(PREFIX) && name !== CACHE).map((name) => caches.delete(name))))
        .then(() => self.clients.claim()));
});

// The page lists what it loaded before this worker controlled it, so those files are kept too.
self.addEventListener('message', (event) => {
    if (event.data?.type !== 'cache-shell' || !Array.isArray(event.data.urls)) {
        return;
    }

    const urls = event.data.urls.filter(isShellFile);
    event.waitUntil(caches.open(CACHE).then(async (cache) => {
        await cache.add(SHELL).catch(() => undefined);

        for (const url of urls) {
            if (!(await cache.match(url))) {
                await cache.add(url).catch(() => undefined);
            }
        }
    }));
});

self.addEventListener('fetch', (event) => {
    const request = event.request;

    if (request.method !== 'GET') {
        return;
    }

    if (request.mode === 'navigate') {
        // Every /marking page is the same shell; the WebAssembly router picks the screen.
        event.respondWith(networkFirst(request, SHELL));
        return;
    }

    if (isShellFile(request.url)) {
        event.respondWith(networkFirst(request, request));
    }
});

function isShellFile(url) {
    const parsed = new URL(url);

    if (parsed.origin !== self.location.origin) {
        return false;
    }

    const path = parsed.pathname.toLowerCase();
    return !path.startsWith('/marking/api/') && !path.startsWith('/api/') && !path.startsWith('/_blazor');
}

async function networkFirst(request, cacheKey) {
    const cache = await caches.open(CACHE);
    const network = fetch(request).then(async (response) => {
        if (response.ok && response.type === 'basic' && !response.redirected) {
            await cache.put(cacheKey, response.clone());
        }

        return response;
    });
    network.catch(() => undefined);

    // On a slow connection, answer from the cache after a few seconds; the network still refreshes the cache.
    const slow = new Promise((resolve) => setTimeout(resolve, NETWORK_WAIT_MS, 'slow'));

    try {
        const first = await Promise.race([network, slow]);

        if (first !== 'slow') {
            return first;
        }

        const cached = await cache.match(cacheKey);
        return cached ?? await network;
    } catch (error) {
        const cached = await cache.match(cacheKey);

        if (cached) {
            return cached;
        }

        throw error;
    }
}
