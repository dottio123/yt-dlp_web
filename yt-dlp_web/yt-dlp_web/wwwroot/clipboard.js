// YT-DLP Web: copy text to the clipboard (async Clipboard API, textarea fallback for non-secure contexts).
(function () {
    function legacyCopy(text) {
        try {
            const textarea = document.createElement('textarea');
            textarea.value = text;
            textarea.setAttribute('readonly', '');
            textarea.style.position = 'fixed';
            textarea.style.opacity = '0';
            document.body.appendChild(textarea);
            textarea.select();
            const ok = document.execCommand('copy');
            document.body.removeChild(textarea);
            return ok;
        } catch (e) {
            return false;
        }
    }

    window.ytClipboard = {
        copy: async function (text) {
            try {
                if (window.isSecureContext && navigator.clipboard && navigator.clipboard.writeText) {
                    await navigator.clipboard.writeText(text);
                    return true;
                }
            } catch (e) {
                // Fall through to the legacy path.
            }
            return legacyCopy(text);
        }
    };
})();
