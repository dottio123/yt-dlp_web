Final pre-release fixes

- Updated startup updater failures to clean temp file and continue with existing executable.
- Rejected directories and symlinks in `TryResolve`; handled DNS `ArgumentException`.
- Added symlink and overlong-hostname regressions.
- Diff: 5 files, 39 insertions(+), 2 deletions(-).
- Checks: normalized `sh -n` passed; Docker tests 277 passed, 0 failed, 0 skipped, 0 warnings.
- Open issues: None.
