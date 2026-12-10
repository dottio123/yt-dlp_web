// YT-DLP Web: sticky mini progress bar visibility (Q15 addendum). <DownloadStickyBar>
// drives this module via interop: watch() observes the Downloads card with an
// IntersectionObserver and reports crossings, so the bar (pinned to the bottom of the
// window) shows only while that card is not fully in view and downloads are active.
// Fully-vs-not-fully (DRH-256): watching for the whole card to leave the viewport meant
// a tall batch card still intersected it even at maximum scroll on short pages, so
// the bar never appeared during batches (a single short card scrolled away easily).
//
// Robustness (review round):
// - The latest not-fully-visible state is kept here, updated on every observer entry
//   even when the SignalR circuit is down and the invoke to .NET is lost. It is
//   replayed on every (re)watch, the component asks current() after each (re)watch,
//   and a circuit reconnect replays it too — so a crossing during a disconnect cannot
//   leave the bar wrong after reconnect. The reconnect modal itself is observed only
//   by reconnect.js, which publishes the recovered transition as the
//   'yt-circuit-recovered' window event this module subscribes to (plus Blazor's
//   own 'circuitreconnected'); this module no longer reads the modal.
// - Each watch carries an instance token (the nav.js owner pattern): the cleanup of a
//   disposed component whose watch was still pending can only tear down its own
//   observer, never a replacement component's.
(function () {
    var observer = null;
    var dotNetRef = null;
    var ownerToken = null;
    var watchedTargetId = 'download-jobs';
    var latestNotFullyVisible = null;
    var circuitEventBound = false;
    var recoveredEventBound = false;

    function invoke(method, arg) {
        if (!dotNetRef) return;
        try {
            var result = dotNetRef.invokeMethodAsync(method, arg);
            if (result && result.catch) result.catch(function () { });
        } catch (e) { }
    }

    // Ground truth at call time: true while any part of the card is clipped by (or
    // outside) the viewport; falls back to the last observed state when the target
    // is gone.
    function computeNotFullyVisible() {
        try {
            var target = document.getElementById(watchedTargetId);
            if (!target) return latestNotFullyVisible === true;
            var rect = target.getBoundingClientRect();
            return rect.top < 0 || rect.bottom > window.innerHeight;
        } catch (e) {
            return latestNotFullyVisible === true;
        }
    }

    function replay() {
        if (!dotNetRef) return;
        latestNotFullyVisible = computeNotFullyVisible();
        invoke('OnDownloadsVisibilityChanged', latestNotFullyVisible);
    }

    function onEntries(entries) {
        try {
            if (!entries || entries.length === 0) return;
            // Entries are just triggers (thresholds [0, 1] fire on enter/leave and on
            // becoming fully visible or leaving full visibility); the state itself is
            // always recomputed live, so partial states of a taller-than-viewport
            // card need no further entries. Read the geometry and send once per
            // callback, however many entries it carries — and keep the result as
            // the latest state first, so a failed invoke still leaves a correct
            // value for the next replay.
            latestNotFullyVisible = computeNotFullyVisible();
            invoke('OnDownloadsVisibilityChanged', latestNotFullyVisible);
        } catch (e) { }
    }

    // Same-circuit reconnects do not re-run the component's first render, so replay
    // the kept state when the circuit comes back. Both subscriptions are bound once
    // and left in place across unwatch (replay() no-ops while no owner is
    // registered; the next watch replays immediately and the component asks
    // current(), so no transition can be stranded):
    // - Blazor's circuitreconnected event, when available;
    // - the 'yt-circuit-recovered' window event reconnect.js publishes when its
    //   (single) reconnect-modal observer sees the modal hide (default modal:
    //   inline display cleared; custom modal: show class cleared) without a
    //   terminal failure. Terminal failure publishes nothing.
    function ensureReconnectWatch() {
        try {
            if (!circuitEventBound && window.Blazor && window.Blazor.addEventListener) {
                window.Blazor.addEventListener('circuitreconnected', function () { replay(); });
                circuitEventBound = true;
            }
        } catch (e) { }
        try {
            if (!recoveredEventBound && window.addEventListener) {
                window.addEventListener('yt-circuit-recovered', function () { replay(); });
                recoveredEventBound = true;
            }
        } catch (e) { }
    }

    function unwatch(token) {
        // Only the registered owner may tear the observer down: a disposed component
        // must not disconnect a replacement's watch (token mismatch = not ours).
        if (token && ownerToken && token !== ownerToken) return false;
        try {
            if (observer) observer.disconnect();
        } catch (e) { }
        observer = null;
        dotNetRef = null;
        ownerToken = null;
        latestNotFullyVisible = null;
        return false;
    }

    window.ytStickyBar = {
        watch: function (ref, targetId, token) {
            try {
                if (typeof IntersectionObserver === 'undefined') return false;
                watchedTargetId = targetId || 'download-jobs';
                var target = document.getElementById(watchedTargetId);
                if (!target) return false;
                dotNetRef = ref || null;
                ownerToken = token || null;
                if (!observer) {
                    observer = new IntersectionObserver(onEntries, { threshold: [0, 1] });
                }
                // Re-watching (or a second bar) replaces any previous target/owner.
                observer.disconnect();
                observer.observe(target);
                ensureReconnectWatch();
                // Replay immediately: covers entries that fired (and were lost)
                // while disconnected or before this ref registered.
                replay();
                return true;
            } catch (e) {
                return unwatch(token);
            }
        },
        // .NET asks for the current state after each (re)watch; live-computed, so it
        // is correct even if every observer invoke was lost while disconnected.
        current: function (targetId) {
            if (targetId) watchedTargetId = targetId;
            latestNotFullyVisible = computeNotFullyVisible();
            return latestNotFullyVisible;
        },
        unwatch: unwatch
    };
})();
