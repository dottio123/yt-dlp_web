# DRH-219-backend-fix2

- `origin/master` merged as `b6b0724` without conflicts.
- Ownership tests bind live browser and tab attempts, reject foreign cancellation, and confirm owner cancellation.
- Submit and retry return attached attempts for registration outside the registry lock, closing the cancel-before-bind window.
- Shutdown signals attempts asynchronously and drains within the host deadline. Gated tests cover both behaviors.
- Docker SDK 8.0 Alpine fallback passed 347 tests, 0 failed, 0 skipped.
