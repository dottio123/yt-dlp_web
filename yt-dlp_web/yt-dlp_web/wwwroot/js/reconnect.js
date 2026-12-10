// YT-DLP Web: auto-reload page when the Blazor circuit can no longer be rejoined.
// Keeps the default reconnect modal; watches it and, once reconnection has
// failed, polls /healthz and reloads the page as soon as the server answers.
// Guards ensure only one /healthz polling chain ever runs and stop after reload.
// This is the only observer of the reconnect modal: when the modal's show class
// clears without a terminal failure (a successful reconnect), it publishes the
// 'yt-circuit-recovered' window event that stickybar.js subscribes its replay
// to. Terminal failure publishes nothing (the page reloads instead).
(function () {
    const HEALTH_URL = '/healthz';
    const POLL_INTERVAL_MS = 3000;
    const RECOVERED_EVENT = 'yt-circuit-recovered';

    var polling = false;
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
        var text = (modal.innerText || modal.textContent || '').toLowerCase();
        return /could not reconnect|reload the page/i.test(text);
    }

    function pollHealthAndReload() {
        if (polling) return;
        polling = true;
        fetch(HEALTH_URL, { cache: 'no-store', credentials: 'same-origin' })
            .then(function (response) {
                if (response.ok) {
                    location.reload();
                } else {
                    setTimeout(pollHealthAndReload, POLL_INTERVAL_MS);
                }
            })
            .catch(function () {
                setTimeout(pollHealthAndReload, POLL_INTERVAL_MS);
            });
    }

    function startWatching() {
        var modal = document.getElementById('components-reconnect-modal');
        if (!modal) {
            // Modal may not exist yet (connection not lost); retry shortly.
            setTimeout(startWatching, 500);
            return;
        }
        try {
            reconnectShowing = modal.classList.contains('components-reconnect-show');
        } catch (e) {
            reconnectShowing = false;
        }
        if (isReconnectFailed(modal)) {
            pollHealthAndReload();
        }
        var observer = new MutationObserver(function () {
            // Terminal failure wins over a simultaneous show-class clear: no
            // recovered event, the /healthz poll + reload path owns the page.
            if (!polling && isReconnectFailed(modal)) {
                observer.disconnect();
                pollHealthAndReload();
                return;
            }
            if (polling) return;
            var showing = false;
            try {
                showing = modal.classList.contains('components-reconnect-show');
            } catch (e) { }
            if (reconnectShowing && !showing) publishRecovered();
            reconnectShowing = showing;
        });
        observer.observe(modal, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ['class'],
            characterData: true
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', startWatching);
    } else {
        startWatching();
    }
})();
