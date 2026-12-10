// YT-DLP Web: warn before leaving while downloads are active in a tab that cannot
// keep them running (plain HTTP: no secure browser ID, so "Keep downloading if I
// close this tab" is unavailable). Home drives this via interop: set(true) while
// any job is queued/downloading, set(false) once none are — or on dispose.
(function () {
    var listening = false;

    function onBeforeUnload(event) {
        // Browsers ignore custom message text; preventing the default (and setting
        // returnValue for older engines) is what triggers the leave/ stay prompt.
        event.preventDefault();
        event.returnValue = '';
    }

    function set(active) {
        try {
            if (active && !listening) {
                window.addEventListener('beforeunload', onBeforeUnload);
                listening = true;
            } else if (!active && listening) {
                window.removeEventListener('beforeunload', onBeforeUnload);
                listening = false;
            }
            return listening;
        } catch (e) {
            return false;
        }
    }

    window.ytUnloadGuard = {
        set: set,
        clear: function () { return set(false); }
    };
})();
