# cookies-9b: CHANGE to cookies-9 Fix 2 (user's new direction) — replaces the modal prompt

Keep cookies-9 Fix 1 (matcher) as is. Replace Fix 2 with a "Use cookies" checkbox on Home.razor, inline (no modal):

- A "Use cookies" checkbox in the existing Download Options list (Home.razor ~line 90, same `form-check` markup and
  small description as Extract audio / Subtitles / Thumbnail). Below, "the toggle" means this checkbox.
- Default: on if this browser has saved cookies (ICookieStore.GetStatus), off otherwise.
- On: the download uses this browser's saved cookies from the first attempt (no hidden retry needed). If no
  cookies are saved, an inline uploader appears right under the toggle.
- Off: no cookies are used. Remove the hidden automatic retry-with-cookies from the Home flow; the toggle decides.
  (Keep DownloadService able to run with or without cookies; `/api/download` still never uses cookies.)
- On a sign-in failure (IsSignInError) with the toggle off: the Options list opens (showOptions = true), the
  checkbox ticks itself and the inline uploader appears under it, with one line why ("YouTube needs you to be signed in for this video") and a link
  "How to export cookies" to /cookies, plus a "Try again" button that saves the chosen file (if any) and reruns
  the same download with cookies.
- On a sign-in failure with the toggle on (cookies already used): uploader appears with "Your saved cookies didn't
  work (expired or signed out). Upload fresh ones." and the same "Try again" button.
- Uploader: same ICookieStore.SaveAsync path, limits and kept/dropped message as Cookies.razor; share one
  component, don't copy code. Shows saved-cookie status (count, uploaded time) when present.
- Not a secure context (plain HTTP LAN): toggle disabled, short "Cookie upload needs HTTPS" note.
- Update docs/cookies.md and the Cookies page note ("only used when YouTube asks for sign-in") to describe the
  toggle. Update/replace tests that assumed the automatic retry.

Screenshots dark + light to C:\Users\admin\AppData\Local\Ghostex\Data\i\cookies-9\: toggle off, toggle on with
uploader, and the state after a sign-in failure. Everything else (acceptance, report) as in cookies-9.md.
