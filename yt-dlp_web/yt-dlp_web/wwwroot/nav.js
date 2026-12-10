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

    // Mobile drawer (<768px) Escape handling: NavMenu owns the open state, so
    // the keydown listener only forwards Escape to it. An open native <dialog>
    // keeps its own Escape handling, and desktop widths have no drawer to close.
    let mobileDrawerRef = null;
    let mobileDrawerToken = null;
    let mobileDrawerKeydown = null;

    function watchMobileDrawer(dotNetRef, token) {
        if (!dotNetRef) return;
        mobileDrawerRef = dotNetRef;
        mobileDrawerToken = token || null;
        if (mobileDrawerKeydown) return;
        mobileDrawerKeydown = function (event) {
            if (event.key !== 'Escape' && event.key !== 'Esc') return;
            if (!mobileDrawerRef) return;
            if (document.querySelector('dialog[open]')) return;
            if (!window.matchMedia('(max-width: 767.98px)').matches) return;
            mobileDrawerRef.invokeMethodAsync('CloseMobileNav').catch(function () { });
        };
        document.addEventListener('keydown', mobileDrawerKeydown);
    }

    function unwatchMobileDrawer(dotNetRef, token) {
        // Only the registered instance may remove the listener: an old NavMenu
        // disposed after a new one registered must not unwatch the new one.
        // The explicit token (when supplied) is the owner identity; the ref
        // identity check remains as the no-token fallback.
        if (token && mobileDrawerToken && token !== mobileDrawerToken) return;
        if (!token && dotNetRef && mobileDrawerRef && dotNetRef !== mobileDrawerRef) return;
        if (mobileDrawerKeydown) {
            document.removeEventListener('keydown', mobileDrawerKeydown);
            mobileDrawerKeydown = null;
        }
        mobileDrawerRef = null;
        mobileDrawerToken = null;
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
        toggle,
        watchMobileDrawer,
        unwatchMobileDrawer
    };
})();
