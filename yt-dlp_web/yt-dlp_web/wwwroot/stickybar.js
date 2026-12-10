// YT-DLP Web: sticky mini progress bar visibility (Q15 addendum). <DownloadStickyBar>
// drives this module via interop: watch() observes the Downloads card with an
// IntersectionObserver and reports crossings, so the bar (pinned to the bottom of the
// window) shows only while that card is out of view and downloads are active.
(function () {
    var observer = null;
    var dotNetRef = null;

    function invoke(method, arg) {
        if (!dotNetRef) return;
        try {
            var result = dotNetRef.invokeMethodAsync(method, arg);
            if (result && result.catch) result.catch(function () { });
        } catch (e) { }
    }

    function onEntries(entries) {
        try {
            for (var i = 0; i < entries.length; i++) {
                // true = the Downloads card has left the viewport.
                invoke('OnDownloadsVisibilityChanged', !entries[i].isIntersecting);
            }
        } catch (e) { }
    }

    function unwatch() {
        try {
            if (observer) {
                observer.disconnect();
                observer = null;
            }
        } catch (e) { }
        dotNetRef = null;
        return false;
    }

    window.ytStickyBar = {
        watch: function (ref, targetId) {
            try {
                if (typeof IntersectionObserver === 'undefined') return false;
                var target = document.getElementById(targetId || 'download-jobs');
                if (!target) return false;
                dotNetRef = ref || null;
                if (!observer) {
                    observer = new IntersectionObserver(onEntries, { threshold: 0 });
                }
                // Re-watching (or a second bar) replaces any previous target.
                observer.disconnect();
                observer.observe(target);
                return true;
            } catch (e) {
                return unwatch();
            }
        },
        unwatch: unwatch
    };
})();
