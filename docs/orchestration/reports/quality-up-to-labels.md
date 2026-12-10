# quality-up-to-labels

- `Components/Home/DownloadOptionsPanel.razor`: quality options relabeled "Up to 2160p (4K)", "Up to 1440p", "Up to 1080p", "Up to 720p", "Up to 480p"; "Best" and "Smallest file" unchanged. Values, gating, saved keys unchanged.
- `Components/Pages/Home.razor` `QualityPill`: now "≤2160p" style per quality value; fits pill without wrapping.
- No quality hint/tooltip existed, so no new UI added; no tests assert old labels.
- Docker SDK Alpine tests: 389 passed, 0 failed, 0 skipped.
