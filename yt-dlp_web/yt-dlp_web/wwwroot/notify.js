// YT-DLP Web: browser notifications (DRH-226 part 1, Q15 addendum).
// Client-side only: <DownloadNotifier> drives this module via interop. The initial
// tab title comes from Blazor's <PageTitle> (prerender); this module reports
// focus/visibility/permission state, shows finish/fail notifications (background
// tabs only) plus "started" notifications (any tab state, auto-closed after ~4 s),
// and mirrors the live title Home pushes via setTabTitle (the static <HeadOutlet>
// in App.razor never sees interactive rerenders).
(function () {
    var STORAGE_KEY = 'yt_dlp_notify';
    var dotNetRef = null;
    var ownerToken = null;
    var listening = false;

    function supported() {
        try {
            return !!window.Notification && !!window.isSecureContext;
        } catch (e) {
            return false;
        }
    }

    function availability() {
        if (!supported()) return 'unsupported';
        try {
            return window.Notification.permission || 'default';
        } catch (e) {
            return 'unsupported';
        }
    }

    function isBackground() {
        try {
            return document.hidden || !(document.hasFocus && document.hasFocus());
        } catch (e) {
            return false;
        }
    }

    function storedEnabled() {
        try {
            return localStorage.getItem(STORAGE_KEY) === '1';
        } catch (e) {
            return false;
        }
    }

    function invoke(method, arg) {
        if (!dotNetRef) return;
        try {
            var result = arg === undefined
                ? dotNetRef.invokeMethodAsync(method)
                : dotNetRef.invokeMethodAsync(method, arg);
            if (result && result.catch) result.catch(function () { });
        } catch (e) { }
    }

    function onTabActivated() {
        invoke('OnTabActivated');
    }

    function onTabBackgrounded() {
        invoke('OnTabBackgrounded');
    }

    function onVisibilityChange() {
        if (document.hidden) onTabBackgrounded();
        else onTabActivated();
    }

    function showNotification(title, body, jobId, batchId, started) {
        try {
            if (!supported() || window.Notification.permission !== 'granted') return false;
            if (!storedEnabled()) return false;
            // DRH-226 Q2: finish/fail only when the tab is in the background.
            // Started notifications are the Q15 exception and show regardless.
            if (!started && !isBackground()) return false;
            var notification = new window.Notification(title, {
                body: body || '',
                tag: started
                    ? (jobId ? 'yt-dlp-started-job-' + jobId : 'yt-dlp-started-batch-' + (batchId || 'batch'))
                    : (jobId ? 'yt-dlp-job-' + jobId : 'yt-dlp-batch-' + (batchId || 'batch'))
            });
            notification.onclick = function () {
                try { window.focus(); } catch (e) { }
                invoke(started ? 'OnStartedNotificationClicked' : 'OnNotificationClicked', jobId || null);
                try { notification.close(); } catch (e) { }
            };
            if (started) {
                setTimeout(function () {
                    try { notification.close(); } catch (e) { }
                }, 4000);
            }
            return true;
        } catch (e) {
            return false;
        }
    }

    window.ytNotify = {
        init: function (ref, token) {
            dotNetRef = ref || null;
            ownerToken = token || null;
            if (!listening) {
                document.addEventListener('visibilitychange', onVisibilityChange);
                window.addEventListener('focus', onTabActivated);
                window.addEventListener('blur', onTabBackgrounded);
                listening = true;
            }
            return {
                Permission: availability(),
                Enabled: storedEnabled(),
                Background: isBackground()
            };
        },
        dispose: function (token) {
            // Only the registered owner may tear down: a disposed component whose
            // init was pending must not clear a replacement's callback/listeners
            // when its late dispose arrives after the replacement registered
            // (the stickybar.js/nav.js owner pattern). No token = legacy path.
            if (token && ownerToken && token !== ownerToken) return;
            if (listening) {
                document.removeEventListener('visibilitychange', onVisibilityChange);
                window.removeEventListener('focus', onTabActivated);
                window.removeEventListener('blur', onTabBackgrounded);
                listening = false;
            }
            dotNetRef = null;
            ownerToken = null;
        },
        requestPermission: function () {
            if (!supported()) {
                return Promise.resolve('unsupported');
            }
            try {
                return window.Notification.requestPermission().then(function (permission) {
                    return permission || availability();
                }, function () {
                    return availability();
                });
            } catch (e) {
                return Promise.resolve(availability());
            }
        },
        setTabTitle: function (title) {
            try {
                if (typeof title === 'string' && document.title !== title) document.title = title;
            } catch (e) { }
        },
        setEnabled: function (enabled) {
            try {
                localStorage.setItem(STORAGE_KEY, enabled ? '1' : '0');
                return true;
            } catch (e) {
                return false;
            }
        },
        show: function (title, body, jobId, batchId) {
            return showNotification(title, body, jobId, batchId, false);
        },
        // Q15: a download just started. Unlike finish/fail this shows even while the
        // tab is visible (the one exception to Q2), auto-closes after about 4 s, and
        // clicking it focuses the tab and scrolls to the Downloads list.
        showStarted: function (title, body, jobId, batchId) {
            return showNotification(title, body, jobId, batchId, true);
        }
    };
})();
