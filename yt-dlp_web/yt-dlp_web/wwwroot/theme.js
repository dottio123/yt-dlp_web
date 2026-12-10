// YT-DLP Web Theme Management & Enhanced Navigation Persistence
(function () {
    const STORAGE_KEY = 'yt_dlp_theme';

    function getPreferredTheme() {
        try {
            const stored = localStorage.getItem(STORAGE_KEY);
            if (stored === 'dark' || stored === 'light' || stored === 'system') {
                return stored;
            }
        } catch (e) { }
        return 'dark'; // Default to sleek dark mode
    }

    function resolveSystem() {
        return window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
    }

    function getResolvedTheme() {
        const choice = getPreferredTheme();
        if (choice === 'system') {
            return resolveSystem();
        }
        return choice;
    }

    function applyTheme(theme) {
        if (!theme) theme = getPreferredTheme();
        let actual = theme;
        if (theme === 'system') {
            actual = resolveSystem();
        }
        if (document.documentElement) {
            document.documentElement.setAttribute('data-theme', actual);
            document.documentElement.setAttribute('data-bs-theme', actual);
        }
        if (document.body) {
            document.body.setAttribute('data-theme', actual);
            document.body.setAttribute('data-bs-theme', actual);
        }
        return actual;
    }

    // matchMedia listener for system mode (only acts while choice is system)
    const systemMedia = window.matchMedia('(prefers-color-scheme: light)');
    function onSystemChange(e) {
        if (getPreferredTheme() === 'system') {
            applyTheme('system');
        }
    }
    systemMedia.addEventListener('change', onSystemChange);

    // The sidebar radiogroup (NavMenu) handles Arrow/Home/End selection in
    // Blazor; stop those keys from scrolling the page while focus is on a
    // segment. Blazor cannot preventDefault conditionally, hence this guard.
    document.addEventListener('keydown', function (e) {
        if (e.key !== 'ArrowRight' && e.key !== 'ArrowDown' && e.key !== 'ArrowLeft' &&
            e.key !== 'ArrowUp' && e.key !== 'Home' && e.key !== 'End') return;
        const t = e.target;
        if (t && t.classList && t.classList.contains('theme-segment')) {
            e.preventDefault();
        }
    });

    // Apply immediately to prevent flash
    const initialTheme = getPreferredTheme();
    applyTheme(initialTheme);

    // Watch for Blazor enhanced navigation resetting documentElement attributes
    let isApplying = false;
    const observer = new MutationObserver(function (mutations) {
        if (isApplying) return;
        const expected = getResolvedTheme();
        const current = document.documentElement.getAttribute('data-theme');
        if (current !== expected) {
            isApplying = true;
            applyTheme(getPreferredTheme());
            isApplying = false;
        }
    });

    if (document.documentElement) {
        observer.observe(document.documentElement, {
            attributes: true,
            attributeFilter: ['data-theme', 'data-bs-theme']
        });
    }

    // Also hook Blazor enhanced navigation events
    function hookBlazor() {
        if (window.Blazor && window.Blazor.addEventListener) {
            window.Blazor.addEventListener('enhancedload', function () {
                applyTheme(getPreferredTheme());
            });
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', hookBlazor);
    } else {
        hookBlazor();
    }

    function setTheme(theme) {
        if (theme !== 'dark' && theme !== 'light' && theme !== 'system') return;
        try {
            localStorage.setItem(STORAGE_KEY, theme);
        } catch (e) { }
        applyTheme(theme);
    }

    function toggleTheme() {
        const order = ['dark', 'light', 'system'];
        const current = getPreferredTheme();
        const next = order[(order.indexOf(current) + 1) % order.length];
        setTheme(next);
        return next;
    }

    window.ytTheme = {
        getTheme: getPreferredTheme,
        setTheme,
        toggleTheme,
        resolved: getResolvedTheme,
        get: getPreferredTheme,
        set: setTheme,
        toggle: toggleTheme
    };
})();
