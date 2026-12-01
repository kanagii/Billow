// Offline cache for the published PWA (standard Blazor WebAssembly pattern, with two changes so updates reach users:
// a new version activates as soon as it has downloaded, and page loads fetch index.html from the network first).
self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(onInstall(event)));
self.addEventListener('activate', event => event.waitUntil(onActivate(event)));
self.addEventListener('fetch', event => event.respondWith(onFetch(event)));

const cacheNamePrefix = 'offline-cache-';
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`;
const offlineAssetsInclude = [/\.dll$/, /\.pdb$/, /\.wasm/, /\.html/, /\.js$/, /\.json$/, /\.css$/, /\.woff$/, /\.png$/, /\.jpe?g$/, /\.gif$/, /\.ico$/, /\.blat$/, /\.dat$/, /\.webmanifest$/];
const offlineAssetsExclude = [/^service-worker\.js$/];

const base = "/";
const baseUrl = new URL(base, self.origin);
const manifestUrlList = self.assetsManifest.assets.map(asset => new URL(asset.url, baseUrl).href);

async function onInstall(event) {
    console.info('Service worker: Install');
    const assetsRequests = self.assetsManifest.assets
        .filter(asset => offlineAssetsInclude.some(pattern => pattern.test(asset.url)))
        .filter(asset => !offlineAssetsExclude.some(pattern => pattern.test(asset.url)))
        .map(asset => new Request(asset.url, { integrity: asset.hash, cache: 'no-cache' }));
    await caches.open(cacheName).then(cache => cache.addAll(assetsRequests));
    // Don't wait for every open tab to close (phones keep tabs alive for days): take over as soon as the new files are cached.
    await self.skipWaiting();
}

async function onActivate(event) {
    console.info('Service worker: Activate');
    const cacheKeys = await caches.keys();
    await Promise.all(cacheKeys
        .filter(key => key.startsWith(cacheNamePrefix) && key !== cacheName)
        .map(key => caches.delete(key)));
    await self.clients.claim();
}

async function onFetch(event) {
    if (event.request.method !== 'GET') return fetch(event.request);

    // SPA navigation: network first, so a new deploy's index.html shows up straight away; the cached copy is the offline fallback.
    // Never intercept Supabase API calls (cross-origin, not in the manifest).
    const isNavigation = event.request.mode === 'navigate' && !manifestUrlList.some(url => url === event.request.url);
    const cache = await caches.open(cacheName);
    if (isNavigation) {
        try {
            const fresh = await fetch('index.html', { cache: 'no-cache' });
            if (fresh.ok) return fresh;
        } catch { /* offline */ }
        return (await cache.match('index.html')) || fetch(event.request);
    }

    // App files (dlls, wasm, css, js): cache first. They are replaced together when a new version installs.
    return (await cache.match(event.request)) || fetch(event.request);
}
