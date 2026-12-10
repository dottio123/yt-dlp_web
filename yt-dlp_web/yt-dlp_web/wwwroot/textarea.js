// YT-DLP Web: grow the multi-URL box with its content, from 2 rows up to about 8 rows;
// Ctrl/Cmd+Enter clicks the Download button (DRH-245 review) and the Paste button
// reads the clipboard in its own click handler, then forwards the text to Blazor.
(function () {
    var shortcutHandler = null;
    var shortcutElement = null;
    var shortcutButtonId = null;
    var pasteHandler = null;
    var pasteElement = null;
    var pasteRef = null;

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

    function invokePaste(method, arg) {
        if (!pasteRef) return;
        try {
            var result = arg === undefined
                ? pasteRef.invokeMethodAsync(method)
                : pasteRef.invokeMethodAsync(method, arg);
            if (result && result.catch) result.catch(function () { });
        } catch (e) { }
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
        focus: function (id) {
            var el = element(id);
            if (el) el.focus();
        },
        bindDownloadShortcut: function (id, buttonId) {
            var el = element(id);
            if (!el || typeof buttonId !== 'string' || !buttonId) return false;
            if (shortcutElement === el && shortcutHandler) {
                shortcutButtonId = buttonId;
                return true;
            }
            if (shortcutElement && shortcutHandler) {
                shortcutElement.removeEventListener('keydown', shortcutHandler, true);
            }
            shortcutElement = el;
            shortcutButtonId = buttonId;
            shortcutHandler = function (e) {
                if (!e || e.repeat || e.isComposing || e.key !== 'Enter' || !(e.ctrlKey || e.metaKey)) return;
                // Submit through the real button so Blazor's click render path runs
                // (validation/queue errors render immediately); a disabled button
                // (nothing valid to download) is left alone.
                e.preventDefault();
                var btn = document.getElementById(shortcutButtonId);
                if (btn && !btn.disabled) btn.click();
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
                shortcutButtonId = null;
            }
        },
        bindPasteButton: function (id, ref) {
            var el = element(id);
            if (!el || !ref) return false;
            if (pasteElement === el && pasteHandler) {
                pasteRef = ref;
                return true;
            }
            if (pasteElement && pasteHandler) {
                try { pasteElement.removeEventListener('click', pasteHandler); } catch (e) { }
            }
            pasteRef = ref;
            pasteElement = el;
            pasteHandler = function (e) {
                // readText() is called synchronously in this click handler, while
                // user activation is still valid (WebKit/Safari otherwise rejects
                // the read after a Blazor Server round trip). The text (or the
                // failure) is then forwarded to Blazor.
                if (!canReadClipboard()) {
                    invokePaste('OnClipboardPasteFailed');
                    return;
                }
                var reading;
                try {
                    reading = navigator.clipboard.readText();
                } catch (err) {
                    invokePaste('OnClipboardPasteFailed');
                    return;
                }
                if (!reading || typeof reading.then !== 'function') {
                    invokePaste('OnClipboardPasteFailed');
                    return;
                }
                reading.then(function (text) {
                    invokePaste('OnClipboardPasted', text || '');
                }, function () {
                    invokePaste('OnClipboardPasteFailed');
                });
            };
            el.addEventListener('click', pasteHandler);
            return true;
        },
        unbindPasteButton: function (id) {
            // Remove from the stored element, not by id lookup: Blazor may have
            // already reused that node as the Clear button (id gone), and the
            // paste listener must not survive on it.
            if (pasteElement && pasteHandler) {
                try { pasteElement.removeEventListener('click', pasteHandler); } catch (e) { }
            }
            pasteHandler = null;
            pasteElement = null;
            pasteRef = null;
        }
    };
})();
