// Encrypted storage for the offline marking app (/marking).
//
// Everything about a batch is kept in IndexedDB, encrypted with AES-GCM (Web Crypto). The key comes from the
// lecturer's offline PIN through PBKDF2 (SHA-256, 600,000 iterations, a random salt). The key is never stored: it
// lives in this module until the page closes or lock() is called. A verifier encrypted with the key tells a wrong PIN
// apart; five wrong PINs in a row delete everything. Only the salt, the verifier, the failed-attempt count and the wipe
// report keys are kept in clear. Each record is bound to its name (AES-GCM additional data), so records cannot be swapped.
//
// A wipe report key (one per device and workspace) can only tell the server that this device's copies are gone. It is
// kept in clear because the wrong-PIN wipe deletes the device token: after that wipe the keys move to 'pendingWipes',
// and the app sends them the next time it is online.
//
// The C# side (OfflineStore) decides what to store; this module only encrypts, stores and deletes.

const DB_NAME = 'llaned-marking';
const DB_VERSION = 1;
const META = 'meta';
const RECORDS = 'records';
const ITERATIONS = 600000;
const MAX_ATTEMPTS = 5;
const VERIFIER = 'llaned-offline-marking';

const encoder = new TextEncoder();
const decoder = new TextDecoder();

let key = null;
let database = null;

function request(operation) {
    return new Promise((resolve, reject) => {
        operation.onsuccess = () => resolve(operation.result);
        operation.onerror = () => reject(operation.error);
    });
}

function open() {
    if (!database) {
        const opening = indexedDB.open(DB_NAME, DB_VERSION);
        opening.onupgradeneeded = () => {
            opening.result.createObjectStore(META);
            opening.result.createObjectStore(RECORDS);
        };
        database = request(opening).then((db) => {
            db.onversionchange = () => db.close();
            return db;
        });
    }

    return database;
}

// Runs IndexedDB requests in one transaction. Crypto must happen before or after: a transaction ends once its
// requests are done, so it cannot wait for anything else.
async function transact(storeName, mode, work) {
    const db = await open();
    const transaction = db.transaction(storeName, mode);
    const done = new Promise((resolve, reject) => {
        transaction.oncomplete = resolve;
        transaction.onerror = () => reject(transaction.error);
        transaction.onabort = () => reject(transaction.error);
    });
    const result = await work(transaction.objectStore(storeName));
    await done;
    return result;
}

function range(prefix) {
    return IDBKeyRange.bound(prefix, prefix + '￿');
}

async function deriveKey(pin, salt, iterations) {
    const material = await crypto.subtle.importKey('raw', encoder.encode(pin), 'PBKDF2', false, ['deriveKey']);
    return crypto.subtle.deriveKey(
        { name: 'PBKDF2', hash: 'SHA-256', salt, iterations },
        material,
        { name: 'AES-GCM', length: 256 },
        false,
        ['encrypt', 'decrypt']);
}

async function encrypt(withKey, name, bytes) {
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const data = await crypto.subtle.encrypt({ name: 'AES-GCM', iv, additionalData: encoder.encode(name) }, withKey, bytes);
    return { iv, data: new Uint8Array(data) };
}

async function decrypt(withKey, name, record) {
    const data = await crypto.subtle.decrypt({ name: 'AES-GCM', iv: record.iv, additionalData: encoder.encode(name) }, withKey, record.data);
    return new Uint8Array(data);
}

function requireKey() {
    if (!key) {
        throw new Error('The offline store is locked.');
    }

    return key;
}

async function readMeta() {
    return transact(META, 'readonly', async (store) => ({
        pin: await request(store.get('pin')),
        failed: (await request(store.get('failed'))) ?? 0,
        wipeKeys: (await request(store.get('wipeKeys'))) ?? [],
        pendingWipes: (await request(store.get('pendingWipes'))) ?? []
    }));
}

// One entry per device: a later key for the same device replaces the earlier one.
function withKey(list, entry) {
    return list.filter((item) => item.deviceId !== entry.deviceId).concat([entry]);
}

export async function status() {
    const meta = await readMeta();
    return {
        hasPin: !!meta.pin,
        failedAttempts: meta.failed,
        maxAttempts: MAX_ATTEMPTS,
        unlocked: !!key,
        pendingWipeReports: meta.pendingWipes.length
    };
}

// Sets the PIN on a device that has none, and unlocks the store with it.
export async function setPin(pin) {
    const meta = await readMeta();

    if (meta.pin) {
        throw new Error('This device already has an offline PIN.');
    }

    const salt = crypto.getRandomValues(new Uint8Array(16));
    const derived = await deriveKey(pin, salt, ITERATIONS);
    const verifier = await encrypt(derived, 'verifier', encoder.encode(VERIFIER));
    await transact(META, 'readwrite', (store) => {
        store.put({ salt, iterations: ITERATIONS, verifier }, 'pin');
        store.put(0, 'failed');
    });
    key = derived;
}

// Unlocks with the PIN. A wrong PIN counts; the fifth wrong PIN in a row deletes everything on this device.
export async function unlock(pin) {
    const meta = await readMeta();

    if (!meta.pin) {
        return { unlocked: false, wiped: false, attemptsLeft: 0 };
    }

    const derived = await deriveKey(pin, meta.pin.salt, meta.pin.iterations);

    try {
        const text = decoder.decode(await decrypt(derived, 'verifier', meta.pin.verifier));

        if (text === VERIFIER) {
            await transact(META, 'readwrite', (store) => store.put(0, 'failed'));
            key = derived;
            return { unlocked: true, wiped: false, attemptsLeft: MAX_ATTEMPTS };
        }
    } catch {
        // A wrong key fails authentication; that is the wrong-PIN case below.
    }

    const failed = meta.failed + 1;

    if (failed >= MAX_ATTEMPTS) {
        await wipe(true);
        return { unlocked: false, wiped: true, attemptsLeft: 0 };
    }

    await transact(META, 'readwrite', (store) => store.put(failed, 'failed'));
    return { unlocked: false, wiped: false, attemptsLeft: MAX_ATTEMPTS - failed };
}

export function lock() {
    key = null;
}

export async function put(name, text) {
    const record = await encrypt(requireKey(), name, encoder.encode(text));
    await transact(RECORDS, 'readwrite', (store) => store.put(record, name));
}

export async function get(name) {
    const withKey = requireKey();
    const record = await transact(RECORDS, 'readonly', (store) => request(store.get(name)));
    return record ? decoder.decode(await decrypt(withKey, name, record)) : null;
}

export async function putBytes(name, bytes) {
    const record = await encrypt(requireKey(), name, bytes);
    await transact(RECORDS, 'readwrite', (store) => store.put(record, name));
}

export async function getBytes(name) {
    const withKey = requireKey();
    const record = await transact(RECORDS, 'readonly', (store) => request(store.get(name)));
    return record ? await decrypt(withKey, name, record) : null;
}

export async function keys(prefix) {
    return transact(RECORDS, 'readonly', (store) => request(store.getAllKeys(range(prefix))));
}

export async function remove(prefix) {
    await transact(RECORDS, 'readwrite', (store) => store.delete(range(prefix)));
}

// Remembers the device's wipe report key. It works without the PIN, so it can be kept right after the exchange.
export async function keepWipeKey(deviceId, tenantId, wipeKey) {
    const meta = await readMeta();
    const keys = withKey(meta.wipeKeys, { deviceId, tenantId, key: wipeKey });
    await transact(META, 'readwrite', (store) => store.put(keys, 'wipeKeys'));
}

// The wipe reports still to send: { deviceId, tenantId, key }.
export async function pendingWipeReports() {
    return (await readMeta()).pendingWipes;
}

// The server has the report (or will never take it): the key is no longer needed.
export async function forgetWipeReport(deviceId) {
    const meta = await readMeta();
    const pending = meta.pendingWipes.filter((item) => item.deviceId !== deviceId);
    await transact(META, 'readwrite', (store) => store.put(pending, 'pendingWipes'));
}

// Deletes the whole store: every batch, the device token and the PIN. Wipe reports not yet sent are kept. After five
// wrong PINs (report true) the device's wipe report keys join them, so the server can end the copies that were here.
export async function wipe(report) {
    let pending = [];

    try {
        const meta = await readMeta();
        pending = report ? meta.wipeKeys.reduce(withKey, meta.pendingWipes) : meta.pendingWipes;
    } catch {
        // An unreadable store has nothing to report; it is deleted all the same.
    }

    key = null;

    if (database) {
        (await database).close();
        database = null;
    }

    await new Promise((resolve, reject) => {
        const deleting = indexedDB.deleteDatabase(DB_NAME);
        deleting.onsuccess = resolve;
        deleting.onerror = () => reject(deleting.error);
        deleting.onblocked = resolve;
    });

    if (pending.length > 0) {
        await transact(META, 'readwrite', (store) => store.put(pending, 'pendingWipes'));
    }
}

export async function storage() {
    const estimate = navigator.storage?.estimate ? await navigator.storage.estimate() : {};
    const persisted = navigator.storage?.persisted ? await navigator.storage.persisted() : false;
    return { usage: estimate.usage ?? 0, quota: estimate.quota ?? 0, persisted };
}

export async function persist() {
    return navigator.storage?.persist ? navigator.storage.persist() : false;
}

export function isOnline() {
    return navigator.onLine;
}

// Tells .NET when the browser goes online or offline.
export function watchConnection(listener) {
    const notify = () => listener.invokeMethodAsync('OnConnectionChanged', navigator.onLine);
    window.addEventListener('online', notify);
    window.addEventListener('offline', notify);
    return navigator.onLine;
}

// Asks the service worker to keep every file this page loaded, so /marking opens without a connection.
export function cacheShell() {
    const controller = navigator.serviceWorker?.controller;

    if (!controller) {
        return false;
    }

    const urls = performance.getEntriesByType('resource')
        .map((entry) => entry.name)
        .filter((url) => url.startsWith(location.origin));
    controller.postMessage({ type: 'cache-shell', urls });
    return true;
}
