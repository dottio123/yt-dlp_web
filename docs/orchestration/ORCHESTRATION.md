# Orchestration — yt-dlp_web

Lead orchestrates only; workers implement. Global rules: `ghostex coordinator guide` + D:\Ghostex\ghostex-lead\skills\*.
Project rules: AGENTS.md (no CLAUDE.md/GEMINI.md in repo, so no duplication).

## Team roster (cheapest first)
| Pool | Use for | Start flags |
|---|---|---|
| Local (Ollama) | Log triage, drafts (tests, boilerplate, commit msgs) | `ollama-draft.ps1` / `--agent opencode --model ollama/lfm3` |
| Free (OpenCode → Freebuff → Cursor) | Docs, renames, lint, summaries; non-sensitive only | see pool-recipes |
| Codex Luna (default implementer) | Fixes, tests, boilerplate | `--agent codex --model gpt-6-luna` |
| Claude Sonnet | Judgment edits, multi-file work | `--agent claude --model sonnet --effort medium` |
| Codex Terra | Scoped fixes Luna missed | `--agent codex --model gpt-6.1-terra` |
| Gemini Hydrogen | Reviews, Blazor/CSS UI builds | `--agent antigravity --model gemini-4-hydrogen --effort medium` |
| Codex Sol / Claude Opus | Hard work | `--model gpt-6.2-sol` / `--agent claude --model opus` |
| Astra / Argon | User approval only | — |
| Colab batch (Google AI Pro) | Batched GPU jobs only (model evals, heavy one-off scripts); ~6 min cold start, CU cap 20/task; never repo code, secrets or config/ | `python D:\Ghostex\docs\orchestration\colab\colab_batch.py` (pools skill) |

## Routing rules (project-specific)
- Security-sensitive areas → no free pool: `YtDlpArguments` (process args), `DownloadStore.TryResolve` (path traversal), `ClientInfoService`, Data Protection keys, anything under `config/`.
- Review required for: process/argument building, file-path resolution, `DownloadLimiter`/`CircuitConnectionTracker` (concurrency), delete endpoints, multi-file changes.
- UI (`Components/**/*.razor`, `wwwroot/app.css`) → Gemini Hydrogen; must keep dark + light themes.
- New features / direction changes → user design sign-off first (feature-design skill).

## Checks
- Build: `dotnet build yt-dlp_web.slnx`
- Test: `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (Docker fallback in AGENTS.md if App Control blocks the test host)
- Container: `docker compose up --build -d` → http://localhost:7022

## Task file template (`docs/orchestration/tasks/<id>.md`, ≤40 lines)
```
# <id>: <title>
Goal: … | Scope (files): … | Do not touch: config/, Package/*.zip, build outputs
Constraints: AGENTS.md rules (ArgumentList, TryResolve, MediaFileTypes, ILoggingService)
Acceptance: <check command> passes; <behaviour>
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write docs/orchestration/reports/<id>.md (≤15 lines: changes, diff stat, tests, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
```

## Report template (`docs/orchestration/reports/<id>.md`, ≤15 lines)
Changes · Diff stat · Tests (summary/failing lines only) · Open issues
