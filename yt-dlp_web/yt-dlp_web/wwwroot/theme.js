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

    window.ytTheme = {
        get: function () {
            return getPreferredTheme();
        },
        set: function (theme) {
            if (theme !== 'dark' && theme !== 'light' && theme !== 'system') return;
            try {
                localStorage.setItem(STORAGE_KEY, theme);
            } catch (e) { }
            applyTheme(theme);
        },
        toggle: function () {
            const order = ['dark', 'light', 'system'];
            const current = getPreferredTheme();
            const next = order[(order.indexOf(current) + 1) % order.length];
            this.set(next);
            return next;
        },
        resolved: function () {
            return getResolvedTheme();
        }
    };
})();
