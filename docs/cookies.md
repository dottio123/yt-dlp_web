# YouTube cookies

For Chrome or Edge, use **Get cookies.txt LOCALLY**. For Firefox, use **cookies.txt**.

1. Open a private or incognito window.
2. Sign in to YouTube.
3. Export cookies for youtube.com as a Netscape cookies.txt file.
4. Close the private window.
5. Open the Cookies page and upload the .txt file (maximum 1 MB).

**Warning:** Do not use the old "Get cookies.txt" extension without "LOCALLY"; it was removed for stealing data.

Cookies are only used when YouTube asks for sign-in, are stored encrypted, and are never used by the API. The upload keeps YouTube and Google cookies and drops other domains. You can delete your cookies on the Cookies page.

## Server notes

Encrypted cookies are stored under `config/cookies`. `YtDlp__CookieIdleHours` sets the idle deletion period (default `24`, minimum `1`). `YtDlp__MaxCookieBrowsers` sets the maximum number of browsers with stored cookies (default `50`, minimum `1`); the oldest idle entry is evicted when space is needed. Opening the app or downloading refreshes activity; an active download keeps cookies alive.
