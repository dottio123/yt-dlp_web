// YT-DLP Web: grow the multi-URL box with its content, from 2 rows up to about 8 rows;
// Ctrl/Cmd+Enter submits it (DRH-245) and the Paste button reads the clipboard.
(function () {
    var shortcutHandler = null;
    var shortcutElement = null;
    var shortcutRef = null;

    function element(id) {
        return typeof id === 'string' ? document.getElementById(id) : id;
    }

    function canReadClipboard() {
        try {
            return !!window.isSecureContext &&
                !!(navigator.clipboard && typeof navigator.clipboard.readText === 'function');
        } catch (e) {
            return false;
        }
    }

    window.ytTextarea = {
        autoGrow: function (id) {
            var el = element(id);
            if (!el) return;
            var style = window.getComputedStyle(el);
            var lineHeight = parseFloat(style.lineHeight);
            if (!lineHeight || isNaN(lineHeight)) {
                lineHeight = (parseFloat(style.fontSize) || 15) * 1.5;
            }
            var padding = (parseFloat(style.paddingTop) || 0) + (parseFloat(style.paddingBottom) || 0);
            var border = (parseFloat(style.borderTopWidth) || 0) + (parseFloat(style.borderBottomWidth) || 0);
            var min = lineHeight * 2 + padding + border;
            var max = lineHeight * 8 + padding + border;

            el.style.height = 'auto';
            var height = Math.min(Math.max(el.scrollHeight + border, min), max);
            el.style.height = height + 'px';
            el.style.overflowY = el.scrollHeight > max ? 'auto' : 'hidden';
        },
        canReadClipboard: canReadClipboard,
        readClipboardText: function () {
            if (!canReadClipboard()) return Promise.resolve(null);
            // null = read failed/unavailable (hide the button); "" = clipboard is empty.
            return navigator.clipboard.readText().then(function (text) {
                return text || '';
            }, function () {
                return null;
            });
        },
        focus: function (id) {
            var el = element(id);
            if (el) el.focus();
        },
        bindDownloadShortcut: function (id, ref) {
            var el = element(id);
            if (!el || !ref) return false;
            if (shortcutElement === el && shortcutHandler) {
                shortcutRef = ref;
                return true;
            }
            if (shortcutElement && shortcutHandler) {
                shortcutElement.removeEventListener('keydown', shortcutHandler, true);
            }
            shortcutRef = ref;
            shortcutElement = el;
            shortcutHandler = function (e) {
                if (!e || e.repeat || e.isComposing || e.key !== 'Enter' || !(e.ctrlKey || e.metaKey)) return;
                // Submit instead of inserting a newline; Home re-checks the shortcut
                // and the Download button's disabled state before starting.
                e.preventDefault();
                if (!shortcutRef) return;
                try {
                    var result = shortcutRef.invokeMethodAsync('OnDownloadShortcut', !!e.ctrlKey, !!e.metaKey, e.key);
                    if (result && result.catch) result.catch(function () { });
                } catch (err) { }
            };
            el.addEventListener('keydown', shortcutHandler, true);
            return true;
        },
        unbindDownloadShortcut: function (id) {
            var el = element(id);
            if (el && shortcutHandler && shortcutElement === el) {
                el.removeEventListener('keydown', shortcutHandler, true);
            }
            if (!el || shortcutElement === el) {
                shortcutHandler = null;
                shortcutElement = null;
                shortcutRef = null;
            }
        }
    };
})();
