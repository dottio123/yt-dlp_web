// YT-DLP Web sidebar collapse (icon rail) persistence, kept across Blazor enhanced navigation
(function () {
    const STORAGE_KEY = 'yt_dlp_nav_collapsed';
    const ATTR = 'data-nav-collapsed';

    function isCollapsed() {
        try {
            return localStorage.getItem(STORAGE_KEY) === '1';
        } catch (e) {
            return false;
        }
    }

    function apply() {
        const root = document.documentElement;
        if (!root) return;
        if (isCollapsed()) {
            if (root.getAttribute(ATTR) !== '1') root.setAttribute(ATTR, '1');
        } else if (root.hasAttribute(ATTR)) {
            root.removeAttribute(ATTR);
        }
    }

    function setCollapsed(collapsed) {
        try {
            localStorage.setItem(STORAGE_KEY, collapsed ? '1' : '0');
        } catch (e) {
            // Storage blocked: the choice still applies to this page, it just isn't remembered.
        }
        if (collapsed) {
            document.documentElement.setAttribute(ATTR, '1');
        } else {
            document.documentElement.removeAttribute(ATTR);
        }
        return collapsed;
    }

    function toggle() {
        return setCollapsed(document.documentElement.getAttribute(ATTR) !== '1');
    }

    apply();

    // Blazor enhanced navigation can reset <html> attributes; put ours back.
    const observer = new MutationObserver(function () {
        const want = isCollapsed();
        const has = document.documentElement.getAttribute(ATTR) === '1';
        if (want !== has) apply();
    });
    observer.observe(document.documentElement, { attributes: true, attributeFilter: [ATTR] });

    function hookBlazor() {
        if (window.Blazor && window.Blazor.addEventListener) {
            window.Blazor.addEventListener('enhancedload', apply);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', hookBlazor);
    } else {
        hookBlazor();
    }

    window.ytNav = {
        isCollapsed: function () { return document.documentElement.getAttribute(ATTR) === '1'; },
        setCollapsed,
        toggle
    };
})();
