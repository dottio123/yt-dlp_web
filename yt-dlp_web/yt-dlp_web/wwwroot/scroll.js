// YT-DLP Web: scroll a download result card or error alert into view once it renders.
(function () {
    function prefersReducedMotion() {
        return window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    }

    function focusHeading(el) {
        if (!el) return;
        // Don't steal keyboard focus from a video player (needs space/play etc.).
        if (el.querySelector('video')) return;
        const heading = el.querySelector('h1, h2, h3, h4, h5, h6');
        if (!heading) return;
        heading.tabIndex = -1;
        heading.focus({ preventScroll: true });
    }

    window.ytScroll = {
        to: function (id) {
            try {
                const el = document.getElementById(id);
                if (!el) return false;
                el.scrollIntoView({ behavior: prefersReducedMotion() ? 'auto' : 'smooth', block: 'start' });
                focusHeading(el);
                return true;
            } catch (e) {
                return false;
            }
        }
    };
})();
