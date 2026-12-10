# Info

YT-DLP Web is an experiment in AI-built software: a human sets the direction, approves designs, and reviews the running app, while AI agents write, test, and review the code.

## How It Evolved

- **Early Builds:** The project began in Visual Studio with GitHub Copilot, then moved to Google Antigravity using Gemini and Claude.
- **Current Workflow:** Development is now coordinated by a lead AI coordinator in Ghostex that plans work, routes tasks to worker agents, and manages reviews and releases.

## Agent Workflow

- **Worker Agents:** Implementation tasks are handed to worker agents across multiple pools—OpenCode (with DeepSeek V4.1 Flash via OpenCode Go and free models), OpenAI Codex, Gemini in Antigravity, and Claude.
- **Code & UI Review:** Every code change is reviewed by a stronger model before merging. UI changes are checked by Gemini before going to the user for visual review.
- **Human in the Loop:** The user approves feature designs, picks between UI layouts, and performs the final visual check in a browser on the test server.

## Stack & Credits

- **Application Stack:** ASP.NET Core 8 with Blazor Interactive Server, packaged as an Alpine Linux Docker container with `ffmpeg`/`ffprobe` and Node.js.
- **Core Download Engine:** Powered by the upstream [yt-dlp](https://github.com/yt-dlp/yt-dlp) project.
