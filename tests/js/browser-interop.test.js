// Browser-interop ownership tests for the pkg2 cleanups (notify/nav/stickybar
// instance tokens, single reconnect-modal observer, one send per sticky
// observer callback). Run with: node --test tests/js/browser-interop.test.js
// No DOM library: each script runs in a vm sandbox with fake window/document.
'use strict';

const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const WWWROOT = path.join(__dirname, '..', '..', 'yt-dlp_web', 'yt-dlp_web', 'wwwroot');

function makeRef(name) {
    return {
        name,
        calls: [],
        invokeMethodAsync(method, arg) {
            this.calls.push([method, arg]);
            return Promise.resolve();
        },
    };
}

function makeEnv(makeDocumentElement) {
    const winListeners = new Map();
    const docListeners = new Map();
    const mutationObservers = [];
    const intersectionObservers = [];
    const timers = [];
    let nextTimerId = 0;

    class MutationObserver {
        constructor(callback) {
            this.callback = callback;
            this.target = null;
            this.disconnected = false;
            mutationObservers.push(this);
        }
        observe(target, options) { this.target = target; this.options = options; }
        disconnect() { this.disconnected = true; }
        trigger() { if (!this.disconnected) this.callback(); }
    }
    class IntersectionObserver {
        constructor(callback, options) {
            this.callback = callback;
            this.options = options;
            this.targets = [];
            this.disconnects = 0;
            intersectionObservers.push(this);
        }
        observe(target) { this.targets.push(target); }
        disconnect() { this.disconnects++; }
    }
    class CustomEvent {
        constructor(type) { this.type = type; }
    }
    class FakeElement {
        constructor(id) {
            this.id = id;
            this.classes = new Set();
            this.classList = {
                contains: (c) => this.classes.has(c),
                add: (c) => this.classes.add(c),
                remove: (c) => this.classes.delete(c),
            };
            this.innerText = '';
            this.textContent = '';
            this.style = { display: '' };
            this.attributes = new Map();
            this.rect = { top: 10, bottom: 700 };
            this.rectCalls = 0;
        }
        getBoundingClientRect() { this.rectCalls++; return this.rect; }
        getAttribute(k) { return this.attributes.has(k) ? this.attributes.get(k) : null; }
        setAttribute(k, v) { this.attributes.set(k, v); }
        removeAttribute(k) { this.attributes.delete(k); }
        hasAttribute(k) { return this.attributes.has(k); }
    }

    const modal = new FakeElement('components-reconnect-modal');
    const target = new FakeElement('download-jobs');
    const elements = new Map([
        ['components-reconnect-modal', modal],
        ['download-jobs', target],
    ]);
    const storage = new Map([['yt_dlp_notify', '1']]);

    const sandbox = {
        Promise,
        MutationObserver,
        IntersectionObserver,
        CustomEvent,
        innerHeight: 800,
        isSecureContext: true,
        Notification: Object.assign(function Notification() {}, {
            permission: 'granted',
            requestPermission: () => Promise.resolve('granted'),
        }),
        localStorage: {
            getItem: (k) => (storage.has(k) ? storage.get(k) : null),
            setItem: (k, v) => storage.set(k, String(v)),
        },
        location: { reloads: 0, reload() { this.reloads++; } },
        fetchCalls: 0,
        fetch: () => { sandbox.fetchCalls++; return Promise.resolve({ ok: true }); },
        setTimeout: (fn, ms) => {
            const id = ++nextTimerId;
            timers.push({ fn, ms, id, cleared: false, ran: false });
            return id;
        },
        clearTimeout: (id) => {
            const t = timers.find((x) => x.id === id);
            if (t) t.cleared = true;
        },
        addEventListener: (type, fn) => {
            if (!winListeners.has(type)) winListeners.set(type, []);
            winListeners.get(type).push(fn);
        },
        removeEventListener: (type, fn) => {
            const arr = winListeners.get(type) || [];
            winListeners.set(type, arr.filter((f) => f !== fn));
        },
        dispatchEvent: (event) => {
            sandbox.dispatchWindow(event.type, event);
            return true;
        },
        dispatchWindow: (type, event) => {
            for (const fn of (winListeners.get(type) || []).slice()) fn(event || {});
        },
        matchMedia: () => ({ matches: true }),
        document: {
            readyState: 'complete',
            hidden: false,
            title: '',
            hasFocus: () => true,
            documentElement: makeDocumentElement ? makeDocumentElement(FakeElement) : new FakeElement('html'),
            getElementById: (id) => elements.get(id) || null,
            querySelector: () => null,
            addEventListener: (type, fn) => {
                if (!docListeners.has(type)) docListeners.set(type, []);
                docListeners.get(type).push(fn);
            },
            removeEventListener: (type, fn) => {
                const arr = docListeners.get(type) || [];
                docListeners.set(type, arr.filter((f) => f !== fn));
            },
        },
        dispatchDocument: (type, event) => {
            for (const fn of (docListeners.get(type) || []).slice()) fn(event || {});
        },
    };
    sandbox.window = sandbox;

    function load(relativePath) {
        vm.createContext(sandbox);
        const code = fs.readFileSync(path.join(WWWROOT, relativePath), 'utf8');
        vm.runInContext(code, sandbox, { filename: relativePath });
    }

    return {
        sandbox, modal, target, elements, timers,
        mutationObservers, intersectionObservers, winListeners, docListeners, load,
        pendingTimers: () => timers.filter((t) => !t.cleared && !t.ran).length,
        fireNextTimer: () => {
            const t = timers.find((x) => !x.cleared && !x.ran);
            if (!t) return false;
            t.ran = true;
            t.fn();
            return true;
        },
    };
}

const flushMicrotasks = async () => { await Promise.resolve(); await Promise.resolve(); };

test('notify: late old dispose does not clear the replacement callback or listeners', () => {
    const env = makeEnv();
    env.load('notify.js');
    const oldRef = makeRef('old');
    const newRef = makeRef('new');

    env.sandbox.ytNotify.init(oldRef, 'old-token');
    env.sandbox.ytNotify.init(newRef, 'new-token');
    env.sandbox.ytNotify.dispose('old-token'); // disposed after replacement registered

    env.sandbox.dispatchWindow('focus');
    assert.deepEqual(newRef.calls.map((c) => c[0]), ['OnTabActivated']);
    assert.deepEqual(oldRef.calls, []);

    env.sandbox.document.hidden = false;
    env.sandbox.dispatchDocument('visibilitychange');
    assert.deepEqual(newRef.calls.map((c) => c[0]), ['OnTabActivated', 'OnTabActivated']);

    // Owner dispose still tears everything down.
    env.sandbox.ytNotify.dispose('new-token');
    env.sandbox.dispatchWindow('focus');
    env.sandbox.dispatchDocument('visibilitychange');
    assert.deepEqual(newRef.calls.map((c) => c[0]), ['OnTabActivated', 'OnTabActivated']);
    assert.equal((env.winListeners.get('focus') || []).length, 0);
    assert.equal((env.docListeners.get('visibilitychange') || []).length, 0);
});

test('notify: tokenless dispose keeps the legacy unconditional teardown', () => {
    const env = makeEnv();
    env.load('notify.js');
    const ref = makeRef('only');
    env.sandbox.ytNotify.init(ref);
    env.sandbox.ytNotify.dispose();
    env.sandbox.dispatchWindow('focus');
    assert.deepEqual(ref.calls, []);
});

test('nav: late old unwatch does not remove the replacement Escape listener', () => {
    const env = makeEnv();
    env.load('nav.js');
    const oldRef = makeRef('old');
    const newRef = makeRef('new');

    env.sandbox.ytNav.watchMobileDrawer(oldRef, 'old-token');
    env.sandbox.ytNav.watchMobileDrawer(newRef, 'new-token');
    env.sandbox.ytNav.unwatchMobileDrawer(oldRef, 'old-token');

    env.sandbox.dispatchDocument('keydown', { key: 'Escape' });
    assert.deepEqual(newRef.calls.map((c) => c[0]), ['CloseMobileNav']);
    assert.deepEqual(oldRef.calls, []);

    env.sandbox.ytNav.unwatchMobileDrawer(newRef, 'new-token');
    env.sandbox.dispatchDocument('keydown', { key: 'Escape' });
    assert.deepEqual(newRef.calls.map((c) => c[0]), ['CloseMobileNav']);
});

test('sticky: one geometry read and one send per observer callback, latest kept if invoke fails', () => {
    const env = makeEnv();
    env.load('stickybar.js');
    const ref = makeRef('bar');

    assert.equal(env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok'), true);
    const io = env.intersectionObservers[env.intersectionObservers.length - 1];
    const baseCalls = ref.calls.length;
    const baseRects = env.target.rectCalls;
    assert.equal(baseCalls, 1); // watch replay

    env.target.rect = { top: -5, bottom: 900 };
    io.callback([{}, {}, {}]);
    assert.equal(ref.calls.length - baseCalls, 1);
    assert.equal(env.target.rectCalls - baseRects, 1);
    assert.deepEqual(ref.calls[ref.calls.length - 1], ['OnDownloadsVisibilityChanged', true]);

    // Empty callback: nothing read, nothing sent.
    io.callback([]);
    assert.equal(ref.calls.length - baseCalls, 1);
    assert.equal(env.target.rectCalls - baseRects, 1);

    // Invoke throws: latest state is still kept (target-gone fallback proves it).
    env.target.rect = { top: 10, bottom: 700 }; // fully visible -> false
    ref.invokeMethodAsync = () => { throw new Error('circuit gone'); };
    io.callback([{}]);
    env.elements.delete('download-jobs');
    assert.equal(env.sandbox.ytStickyBar.current(), false);

    env.target.rect = { top: -5, bottom: 900 }; // clipped -> true
    env.elements.set('download-jobs', env.target);
    io.callback([{}]);
    env.elements.delete('download-jobs');
    assert.equal(env.sandbox.ytStickyBar.current(), true);
});

test('sticky: token-scoped unwatch leaves a replacement watch alone', () => {
    const env = makeEnv();
    env.load('stickybar.js');
    const oldRef = makeRef('old');
    const newRef = makeRef('new');

    env.sandbox.ytStickyBar.watch(oldRef, 'download-jobs', 'old-token');
    env.sandbox.ytStickyBar.watch(newRef, 'download-jobs', 'new-token');
    env.sandbox.ytStickyBar.unwatch('old-token');

    const io = env.intersectionObservers[env.intersectionObservers.length - 1];
    io.callback([{}]);
    assert.ok(newRef.calls.length > 0);
    const newCalls = newRef.calls.length;
    assert.equal(oldRef.calls.length, 1); // only its own watch replay

    env.sandbox.ytStickyBar.unwatch('new-token');
    io.callback([{}]);
    assert.equal(newRef.calls.length, newCalls);
});

test('reconnect: recovered transition publishes once and sticky replays; single modal observer', () => {
    const env = makeEnv();
    env.load('js/reconnect.js');
    env.load('stickybar.js');
    const ref = makeRef('bar');

    assert.equal(env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok'), true);
    // Exactly one MutationObserver (reconnect.js) watches the modal; sticky adds none.
    const modalObservers = env.mutationObservers.filter((o) => o.target === env.modal);
    assert.equal(modalObservers.length, 1);
    assert.equal(env.mutationObservers.length, 1);

    const baseCalls = ref.calls.length;
    env.target.rect = { top: -5, bottom: 900 };

    // Modal shows (rising edge): no publish, no replay.
    env.modal.classes.add('components-reconnect-show');
    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls);

    // Modal clears (recovered): exactly one replay with the live state.
    env.modal.classes.delete('components-reconnect-show');
    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls + 1);
    assert.deepEqual(ref.calls[ref.calls.length - 1], ['OnDownloadsVisibilityChanged', true]);

    // No further transition: no further replay.
    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls + 1);

    // First-watch/current-state sync still live-computes.
    env.target.rect = { top: 10, bottom: 700 };
    assert.equal(env.sandbox.ytStickyBar.current(), false);
});

test('reconnect: modal already showing at load still publishes when it clears after first watch', () => {
    const env = makeEnv();
    env.modal.classes.add('components-reconnect-show');
    env.load('js/reconnect.js');
    env.load('stickybar.js');
    const ref = makeRef('bar');
    env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok');
    const baseCalls = ref.calls.length;

    env.modal.classes.delete('components-reconnect-show');
    env.mutationObservers.find((o) => o.target === env.modal).trigger();
    assert.equal(ref.calls.length, baseCalls + 1);
});

test('reconnect: terminal failure publishes nothing, disconnects, and polls /healthz', async () => {
    const env = makeEnv();
    env.load('js/reconnect.js');
    env.load('stickybar.js');
    const ref = makeRef('bar');
    env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok');
    const baseCalls = ref.calls.length;
    const modalObserver = env.mutationObservers.find((o) => o.target === env.modal);

    env.modal.classes.add('components-reconnect-show');
    modalObserver.trigger();
    assert.equal(ref.calls.length, baseCalls);

    // Failure class arrives together with the show class clearing.
    env.modal.classes.add('components-reconnect-failed');
    env.modal.classes.delete('components-reconnect-show');
    modalObserver.trigger();

    assert.equal(ref.calls.length, baseCalls); // no recovered replay
    assert.equal(modalObserver.disconnected, true);
    assert.equal(env.sandbox.fetchCalls, 1);
    await flushMicrotasks();
    assert.equal(env.sandbox.location.reloads, 1);
});

// The app ships no #components-reconnect-modal element, so Blazor 8.0.34 uses
// its default modal: inline display block/none, no show class, failure only
// via message text. These simulate DefaultReconnectDisplay show/update/hide
// and failed()/rejected() exactly (display stays 'block' on failure).
test('reconnect (default modal): inline-display recovery publishes once and sticky replays', () => {
    const env = makeEnv();
    env.modal.style.display = 'none';
    env.load('js/reconnect.js');
    env.load('stickybar.js');
    const ref = makeRef('bar');

    assert.equal(env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok'), true);
    const modalObservers = env.mutationObservers.filter((o) => o.target === env.modal);
    assert.equal(modalObservers.length, 1);
    assert.equal(modalObservers[0].options.attributeFilter.join(','), 'class,style');

    const baseCalls = ref.calls.length;
    env.target.rect = { top: -5, bottom: 900 };

    // show(): display 'block', attempting text. Rising edge: no publish.
    env.modal.style.display = 'block';
    env.modal.textContent = 'Attempting to reconnect to the server...';
    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls);

    // update(): attempt counter text changes while still showing.
    env.modal.textContent = 'Attempting to reconnect to the server: 2 of 5';
    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls);

    // hide() on recovery: display 'none' -> exactly one publish + replay.
    env.modal.style.display = 'none';
    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls + 1);
    assert.deepEqual(ref.calls[ref.calls.length - 1], ['OnDownloadsVisibilityChanged', true]);

    modalObservers[0].trigger();
    assert.equal(ref.calls.length, baseCalls + 1);
});

test('reconnect (default modal): rejected() text stays silent, disconnects, polls /healthz', async () => {
    const env = makeEnv();
    env.modal.style.display = 'none';
    env.load('js/reconnect.js');
    env.load('stickybar.js');
    const ref = makeRef('bar');
    env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok');
    const baseCalls = ref.calls.length;
    const modalObserver = env.mutationObservers.find((o) => o.target === env.modal);

    env.modal.style.display = 'block';
    env.modal.textContent = 'Attempting to reconnect to the server...';
    modalObserver.trigger();
    assert.equal(ref.calls.length, baseCalls);

    // rejected(): text changes, display stays 'block' (never hides).
    env.modal.textContent = 'Could not reconnect to the server. Reload the page to restore functionality.';
    modalObserver.trigger();

    assert.equal(ref.calls.length, baseCalls); // no recovered replay
    assert.equal(modalObserver.disconnected, true);
    assert.equal(env.sandbox.fetchCalls, 1);
    await flushMicrotasks();
    assert.equal(env.sandbox.location.reloads, 1);
});

test('reconnect (default modal): failed() after exhausted retries stays silent and polls /healthz', async () => {
    const env = makeEnv();
    env.modal.style.display = 'none';
    env.load('js/reconnect.js');
    env.load('stickybar.js');
    const ref = makeRef('bar');
    env.sandbox.ytStickyBar.watch(ref, 'download-jobs', 'tok');
    const baseCalls = ref.calls.length;
    const modalObserver = env.mutationObservers.find((o) => o.target === env.modal);

    env.modal.style.display = 'block';
    env.modal.textContent = 'Attempting to reconnect to the server: 5 of 5';
    modalObserver.trigger();
    assert.equal(ref.calls.length, baseCalls);
    assert.equal(env.sandbox.fetchCalls, 0);

    // failed(): "Reconnection failed. Try reloading the page ..." (the old
    // regex missed 'reloading'); display stays 'block'.
    env.modal.textContent = "Reconnection failed. Try reloading the page if you're unable to reconnect.";
    modalObserver.trigger();

    assert.equal(ref.calls.length, baseCalls); // no recovered replay
    assert.equal(modalObserver.disconnected, true);
    assert.equal(env.sandbox.fetchCalls, 1);
    await flushMicrotasks();
    assert.equal(env.sandbox.location.reloads, 1);
});

test('reconnect: 503, then 503, then 200 reloads exactly once (sequential chain)', async () => {
    const env = makeEnv();
    env.modal.style.display = 'block';
    const responses = [
        { ok: false, status: 503 },
        { ok: false, status: 503 },
        { ok: true, status: 200 },
    ];
    let fetches = 0;
    env.sandbox.fetch = () => { fetches++; return Promise.resolve(responses.shift()); };
    env.load('js/reconnect.js');
    const modalObserver = env.mutationObservers.find((o) => o.target === env.modal);

    // Terminal failure discovered by mutation: first attempt runs immediately.
    env.modal.textContent = 'Could not reconnect to the server. Reload the page to restore functionality.';
    modalObserver.trigger();
    assert.equal(fetches, 1);
    assert.equal(env.pendingTimers(), 0); // no timer while the request is in flight

    await flushMicrotasks();
    // 503 settles -> exactly one retry timer; no second request yet.
    assert.equal(fetches, 1);
    assert.equal(env.pendingTimers(), 1);
    assert.equal(env.sandbox.location.reloads, 0);

    assert.equal(env.fireNextTimer(), true);
    assert.equal(fetches, 2);
    assert.equal(env.pendingTimers(), 0);
    await flushMicrotasks();
    assert.equal(fetches, 2);
    assert.equal(env.pendingTimers(), 1);
    assert.equal(env.sandbox.location.reloads, 0);

    assert.equal(env.fireNextTimer(), true);
    assert.equal(fetches, 3);
    await flushMicrotasks();
    assert.equal(env.sandbox.location.reloads, 1);
    // Chain stopped on reload: no timers left, further firing does nothing.
    assert.equal(env.pendingTimers(), 0);
    assert.equal(env.fireNextTimer(), false);
    await flushMicrotasks();
    assert.equal(fetches, 3);
    assert.equal(env.sandbox.location.reloads, 1);
});

test('reconnect: network error retries sequentially, then reloads once on success', async () => {
    const env = makeEnv();
    env.modal.style.display = 'block';
    let fetches = 0;
    env.sandbox.fetch = () => {
        fetches++;
        return fetches === 1 ? Promise.reject(new Error('offline')) : Promise.resolve({ ok: true });
    };
    env.load('js/reconnect.js');
    const modalObserver = env.mutationObservers.find((o) => o.target === env.modal);

    env.modal.classes.add('components-reconnect-failed');
    modalObserver.trigger();
    assert.equal(fetches, 1);
    await flushMicrotasks();
    assert.equal(fetches, 1);
    assert.equal(env.pendingTimers(), 1);

    assert.equal(env.fireNextTimer(), true);
    assert.equal(fetches, 2);
    await flushMicrotasks();
    assert.equal(env.sandbox.location.reloads, 1);
    assert.equal(env.pendingTimers(), 0);
});

test('reconnect: modal already terminal at discovery polls and attaches no observer', async () => {
    const env = makeEnv();
    env.modal.style.display = 'block';
    env.modal.textContent = 'Could not reconnect to the server. Reload the page to restore functionality.';
    env.load('js/reconnect.js');

    // Polling started synchronously during discovery...
    assert.equal(env.sandbox.fetchCalls, 1);
    // ...and no observer was attached to the modal.
    assert.equal(env.mutationObservers.filter((o) => o.target === env.modal).length, 0);
    assert.equal(env.mutationObservers.length, 0);
    await flushMicrotasks();
    assert.equal(env.sandbox.location.reloads, 1);
});
