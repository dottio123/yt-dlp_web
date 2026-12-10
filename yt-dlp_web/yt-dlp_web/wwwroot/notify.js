// YT-DLP Web: browser notifications (DRH-226 part 1).
// Client-side only: <DownloadNotifier> drives this module via interop. The initial
// tab title comes from Blazor's <PageTitle> (prerender); this module reports
// focus/visibility/permission state, shows notifications (background tabs only),
// and mirrors the live title Home pushes via setTabTitle (the static <HeadOutlet>
// in App.razor never sees interactive rerenders).
(function () {
    var STORAGE_KEY = 'yt_dlp_notify';
    var dotNetRef = null;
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

    window.ytNotify = {
        init: function (ref) {
            dotNetRef = ref || null;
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
        dispose: function () {
            if (listening) {
                document.removeEventListener('visibilitychange', onVisibilityChange);
                window.removeEventListener('focus', onTabActivated);
                window.removeEventListener('blur', onTabBackgrounded);
                listening = false;
            }
            dotNetRef = null;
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
            try {
                if (!supported() || window.Notification.permission !== 'granted') return false;
                if (!storedEnabled()) return false;
                // DRH-226 Q2: only when the tab is in the background.
                if (!isBackground()) return false;
                var notification = new window.Notification(title, {
                    body: body || '',
                    tag: jobId ? 'yt-dlp-job-' + jobId : 'yt-dlp-batch-' + (batchId || 'batch')
                });
                notification.onclick = function () {
                    try { window.focus(); } catch (e) { }
                    invoke('OnNotificationClicked', jobId || null);
                    try { notification.close(); } catch (e) { }
                };
                return true;
            } catch (e) {
                return false;
            }
        }
    };
})();
