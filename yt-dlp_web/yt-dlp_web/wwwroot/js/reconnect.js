// YT-DLP Web: auto-reload page when the Blazor circuit can no longer be rejoined.
// Keeps the default reconnect modal; watches it and, once reconnection has
// failed, polls /healthz and reloads the page as soon as the server answers.
(function () {
    const HEALTH_URL = '/healthz';
    const POLL_INTERVAL_MS = 3000;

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
        if (isReconnectFailed(modal)) {
            pollHealthAndReload();
        }
        new MutationObserver(function () {
            if (isReconnectFailed(modal)) {
                pollHealthAndReload();
            }
        }).observe(modal, {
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
