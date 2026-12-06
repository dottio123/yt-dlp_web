// YT-DLP Web: native <dialog> helper for modal focus trapping, Escape, backdrop close, and focus restoration.
(function () {
    const state = new WeakMap();

    function cleanup(dialog) {
        const entry = state.get(dialog);
        if (!entry) return null;
        dialog.removeEventListener('cancel', entry.onCancel);
        dialog.removeEventListener('click', entry.onClick);
        state.delete(dialog);
        return entry.opener;
    }

    function restoreFocus(opener) {
        if (opener && typeof opener.focus === 'function' && document.contains(opener)) {
            try {
                opener.focus({ preventScroll: true });
            } catch (e) { }
        }
    }

    window.ytDialog = {
        open: function (dialog, dotNetRef) {
            if (!dialog || typeof dialog.showModal !== 'function') return;
            if (!dialog.open) {
                const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
                const onCancel = function (e) {
                    e.preventDefault();
                    if (dotNetRef) {
                        dotNetRef.invokeMethodAsync('RequestClose').catch(function () { });
                    }
                };
                const onClick = function (e) {
                    if (e.target === dialog && dotNetRef) {
                        dotNetRef.invokeMethodAsync('RequestClose').catch(function () { });
                    }
                };
                state.set(dialog, { opener: opener, onCancel: onCancel, onClick: onClick });
                dialog.addEventListener('cancel', onCancel);
                dialog.addEventListener('click', onClick);
                dialog.showModal();
            }
        },
        close: function (dialog) {
            if (!dialog) return;
            const opener = cleanup(dialog);
            if (dialog.open) {
                dialog.close();
            }
            restoreFocus(opener);
        }
    };
})();
