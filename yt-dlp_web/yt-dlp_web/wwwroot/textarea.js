// YT-DLP Web: grow the multi-URL box with its content, from 2 rows up to about 8 rows.
(function () {
    window.ytTextarea = {
        autoGrow: function (id) {
            var el = typeof id === 'string' ? document.getElementById(id) : id;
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
        }
    };
})();
