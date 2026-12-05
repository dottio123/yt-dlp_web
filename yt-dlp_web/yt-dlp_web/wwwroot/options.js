window.ytDownloadOptions = {
    get: function () {
        try {
            return JSON.parse(localStorage.getItem('yt_dlp_download_options'));
        } catch (e) {
            return null;
        }
    },
    set: function (options) {
        try {
            localStorage.setItem('yt_dlp_download_options', JSON.stringify(options));
        } catch (e) { }
    }
};
