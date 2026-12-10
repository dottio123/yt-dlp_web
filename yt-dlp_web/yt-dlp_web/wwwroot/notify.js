// YT-DLP Web: browser notifications + tab-title progress (DRH-226 part 1).
// Client-side only: Home drives this module via interop. Notifications are shown
// only while the tab is in the background, and the ✓/✕ end title is reset when
// the tab becomes visible/focused again.
(function () {
    var STORAGE_KEY = 'yt_dlp_notify';
    var dotNetRef = null;
    var defaultTitle = 'YT-DLP Web | Download';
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

    function resetTitle() {
        try {
            document.title = defaultTitle;
        } catch (e) { }
    }

    function onTabActivated() {
        // Only the end-state title resets on activation; a progress title
        // while downloading belongs to Blazor and re-renders on its own.
        var title = '';
        try { title = document.title || ''; } catch (e) { }
        if (title.indexOf('✓') !== 0 && title.indexOf('✕') !== 0) return;
        resetTitle();
        if (dotNetRef) {
            try {
                dotNetRef.invokeMethodAsync('OnTabActivated').catch(function () { });
            } catch (e) { }
        }
    }

    function onVisibilityChange() {
        if (!document.hidden) onTabActivated();
    }

    window.ytNotify = {
        init: function (ref, normalTitle) {
            dotNetRef = ref || null;
            if (normalTitle) defaultTitle = normalTitle;
            if (!listening) {
                document.addEventListener('visibilitychange', onVisibilityChange);
                window.addEventListener('focus', onTabActivated);
                listening = true;
            }
            return availability();
        },
        dispose: function () {
            if (listening) {
                document.removeEventListener('visibilitychange', onVisibilityChange);
                window.removeEventListener('focus', onTabActivated);
                listening = false;
            }
            dotNetRef = null;
        },
        getAvailability: function () {
            return availability();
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
        isEnabled: function () {
            try {
                return localStorage.getItem(STORAGE_KEY) === '1';
            } catch (e) {
                return false;
            }
        },
        setEnabled: function (enabled) {
            try {
                localStorage.setItem(STORAGE_KEY, enabled ? '1' : '0');
                return true;
            } catch (e) {
                return false;
            }
        },
        isBackground: function () {
            return isBackground();
        },
        setTitle: function (title) {
            try {
                document.title = title;
                return true;
            } catch (e) {
                return false;
            }
        },
        resetTitle: function () {
            resetTitle();
            return true;
        },
        show: function (title, body, jobId) {
            try {
                if (!supported() || window.Notification.permission !== 'granted') return false;
                if (!window.ytNotify.isEnabled()) return false;
                // DRH-226 Q2: only when the tab is in the background.
                if (!isBackground()) return false;
                var notification = new window.Notification(title, {
                    body: body || '',
                    tag: jobId ? 'yt-dlp-job-' + jobId : 'yt-dlp-batch'
                });
                notification.onclick = function () {
                    try { window.focus(); } catch (e) { }
                    if (dotNetRef) {
                        try {
                            dotNetRef.invokeMethodAsync('OnNotificationClicked', jobId || null)
                                .catch(function () { });
                        } catch (e) { }
                    }
                    try { notification.close(); } catch (e) { }
                };
                return true;
            } catch (e) {
                return false;
            }
        }
    };
})();
