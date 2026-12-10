# Download started feedback (Q15)
Branch: feat/download-started-feedback
Button: spinner while submitting, then "Added ✓" / "Added N ✓" for ~2 s via DownloadSubmitFeedback (still usable meanwhile); success tint in both themes.
Sticky bar: new DownloadStickyBar + DownloadStickyProgress + stickybar.js (IntersectionObserver on #download-jobs); shows active title or "N downloading" with overall % only while the card is out of view and jobs are active; click scrolls to Downloads; bottom offset uses safe-area-inset, z-index below modals, reduced-motion respected.
Started notification: tracker queues one started event per Register in a separate StartedNotifications list (Kind=Started; finish/fail rules and tab title unchanged); DownloadNotifier routes it to notify.js showStarted — Notify-me gated, visible even in a foreground tab, auto-closes after ~4 s, click focuses the tab and scrolls to Downloads.
Diff: 14 files, 824 insertions(+), 37 deletions(-) (incl. tests + this report).
Tests: Docker SDK 8.0 build of server csproj 0 warnings (no local SDK; SDK 8 cannot read .slnx, solution has only these two projects); dotnet test 667 passed, 0 failed — new coverage: tracker started x6, sticky progress x8, submit-feedback label x5 cases.
Untested: live browser behaviour (button timing, sticky-bar show/hide at 390 px, real started notification + auto-close/click, dark/light visuals) per no-screenshots constraint; notify.js/stickybar.js pass node --check.
