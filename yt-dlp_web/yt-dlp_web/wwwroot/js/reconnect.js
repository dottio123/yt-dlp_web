// YT-DLP Web: auto-reload page when the Blazor circuit can no longer be rejoined.
// Keeps the default reconnect modal; watches it and, once reconnection has
// failed, polls /healthz and reloads the page as soon as the server answers.
// Guards ensure only one sequential /healthz polling chain ever runs (the
// next request is scheduled only after the previous one settles) and the
// chain stops when the page reloads.
// This is the only observer of the reconnect modal: when the modal hides
// without a terminal failure (a successful reconnect), it publishes the
// 'yt-circuit-recovered' window event that stickybar.js subscribes its replay
// to. Terminal failure publishes nothing (the page reloads instead).
// The app provides no #components-reconnect-modal element, so Blazor uses its
// default modal, which shows/hides by toggling inline display (block/none)
// and signals failure only through its message text. A user-specified modal
// would instead toggle the components-reconnect-show/-hide classes. Recovery
// is detected on either signal; the modal's own markup/styling is unchanged.
(function () {
    const HEALTH_URL = '/healthz';
    const POLL_INTERVAL_MS = 3000;
    const RECOVERED_EVENT = 'yt-circuit-recovered';

    var polling = false;
    var pollTimer = null;
    var reconnectShowing = false;

    function publishRecovered() {
        try {
            window.dispatchEvent(new CustomEvent(RECOVERED_EVENT));
        } catch (e) { }
    }

    function isReconnectFailed(modal) {
        var cl = modal.classList;
        if (cl.contains('components-reconnect-failed') ||
            cl.contains('components-reconnect-rejected')) {
            return true;
        }
        // Default-modal terminal texts: rejected() says "Could not reconnect
        // to the server. Reload the page ...", failed() (retries exhausted)
        // says "Reconnection failed. Try reloading the page ...".
        var text = (modal.innerText || modal.textContent || '').toLowerCase();
        return /could not reconnect|reconnection failed|reload(?:ing)? the page/i.test(text);
    }

    // Visible on either modal flavour: the default modal toggles inline
    // display ('block' shown / 'none' hidden); a user-specified modal toggles
    // the show class (and adds the hide class on recovery).
    function isShowing(modal) {
        try {
            var cl = modal.classList;
            if (cl && cl.contains('components-reconnect-show')) return true;
            if (cl && cl.contains('components-reconnect-hide')) return false;
            return !!(modal.style && modal.style.display === 'block');
        } catch (e) {
            return false;
        }
    }

    // One sequential chain: a retry timer exists only between attempts (never
    // alongside an in-flight request), and success stops the chain — clearing
    // any pending timer and releasing the guard — before reloading.
    function scheduleHealthRetry() {
        pollTimer = setTimeout(function () {
            pollTimer = null;
            attemptHealthReload();
        }, POLL_INTERVAL_MS);
    }

    function attemptHealthReload() {
        fetch(HEALTH_URL, { cache: 'no-store', credentials: 'same-origin' })
            .then(function (response) {
                if (response.ok) {
                    polling = false;
                    if (pollTimer !== null) {
                        clearTimeout(pollTimer);
                        pollTimer = null;
                    }
                    location.reload();
                } else {
                    scheduleHealthRetry();
                }
            })
            .catch(function () {
                scheduleHealthRetry();
            });
    }

    function pollHealthAndReload() {
        if (polling) return;
        polling = true;
        attemptHealthReload();
    }

    function startWatching() {
        var modal = document.getElementById('components-reconnect-modal');
        if (!modal) {
            // Modal may not exist yet (connection not lost); retry shortly.
            setTimeout(startWatching, 500);
            return;
        }
        reconnectShowing = isShowing(modal);
        if (isReconnectFailed(modal)) {
            // Already terminal at discovery: poll/reload owns the page, so
            // return without attaching an observer that would sit inert.
            pollHealthAndReload();
            return;
        }
        var observer = new MutationObserver(function () {
            // Terminal failure wins over a simultaneous hide: no recovered
            // event, the /healthz poll + reload path owns the page.
            if (!polling && isReconnectFailed(modal)) {
                observer.disconnect();
                pollHealthAndReload();
                return;
            }
            if (polling) return;
            var showing = isShowing(modal);
            if (reconnectShowing && !showing) publishRecovered();
            reconnectShowing = showing;
        });
        observer.observe(modal, {
            childList: true,
            subtree: true,
            attributes: true,
            // 'class' for a user-specified modal, 'style' for the default
            // modal's inline display toggle; text for failure detection.
            attributeFilter: ['class', 'style'],
            characterData: true
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', startWatching);
    } else {
        startWatching();
    }
})();
