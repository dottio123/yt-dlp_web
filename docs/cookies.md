# YouTube cookies

Cookie upload, deletion, and cookie-assisted downloads require HTTPS through your reverse proxy. On the server itself, you can also use HTTP with `localhost`, `127.0.0.1`, or `[::1]` in the address bar. An HTTP LAN address supports ordinary downloads only.

If you uploaded cookies before this update, upload them again to associate them with the new browser ID.

The server checks the request host and scheme to decide whether to show cookie controls. The browser's Secure flag protects the browser ID in transit. For forwarded HTTPS, use a trusted reverse proxy that sets `X-Forwarded-Proto` and restrict direct access to the app.

For Chrome or Edge, use **Get cookies.txt LOCALLY**. For Firefox, use **cookies.txt**.

1. Open a private or incognito window.
2. Sign in to YouTube.
3. Export cookies for youtube.com as a Netscape cookies.txt file.
4. Close the private window.
5. Upload the .txt file (maximum 1 MB) on the Cookies page or under **Download Options → Use cookies**.

**Warning:** Do not use the old "Get cookies.txt" extension without "LOCALLY"; it was removed for stealing data.

**Use cookies** starts on when this browser has saved cookies. When on, YouTube downloads use them on the first attempt. Turn it off for an anonymous download. If YouTube asks you to sign in, Download Options opens with an uploader and a **Try again** button.

Uploads are encrypted. The upload keeps YouTube and Google cookies and drops other domains. You can delete your cookies on the Cookies page. API downloads run without cookies.

Cookie-assisted downloads appear in shared History. Anyone who can reach the app can see and download those files.

## Server notes

Encrypted cookies are stored under `config/cookies`. `YtDlp__CookieIdleHours` sets the idle deletion period (default `24`, minimum `1`). `YtDlp__MaxCookieBrowsers` sets the maximum number of browsers with stored cookies (default `50`, minimum `1`); the oldest idle entry is evicted when space is needed. Opening the app or downloading refreshes activity; an active download keeps cookies alive.

The ASP.NET Core Data Protection keys in `config/keys` decrypt the cookies in `config/cookies`. Anyone who can read the config folder or a backup containing both directories can decrypt the stored cookies. Restrict access and protect the folder and its backups like a secret.

Upload cookies again if their Data Protection key has been revoked.
