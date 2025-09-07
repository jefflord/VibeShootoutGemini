VibeShootoutGemini
===================

Overview
--------
VibeShootoutGemini is a .NET 8 (Windows Forms + minimal ASP.NET Core) desktop app that:
- Watches a local Git repository for changes
- Collects the working directory diff
- Sends the diff to a selected LLM provider (Ollama or OpenAI-compatible endpoint)
- Streams back structured status + final review via Server-Sent Events (SSE)
- Renders a local web UI (served from an embedded Kestrel instance) inside a WebView2 control

Architecture
-----------
Components:
- Program.cs: boots WinForms UI + background web server (Kestrel) + repo watcher
- MainForm.cs: Hosts WebView2 to display http://localhost:5632/
- AppConfig.cs: Loads/saves JSON config under %APPDATA%/VibeShootoutGemini/appconfig.json
- RepoWatcher.cs: Debounced FileSystemWatcher that triggers review pipeline
- SseHub.cs: Lightweight SSE hub for pushing status/review events to browser clients
- OllamaClient.cs / OpenAIClient.cs: Provider-specific HTTP clients that wrap diff into a prompt
- wwwroot/: Static web assets (HTML/JS/CSS) served to the embedded WebView2

Data Flow
---------
1. App starts, loads config, spins up web server on http://localhost:5632
2. RepoWatcher (if RepoPath configured) debounces filesystem changes
3. On change: Git diff collected (GitHelper.GetWorkingDiff)
4. Chosen provider (Provider=ollama|openai) invoked with prompt + diff
5. Result broadcast via SseHub as event: "review"; progress/status via event: "status"
6. Web UI receives events over /api/stream and updates display

Config
------
Stored at: %APPDATA%/VibeShootoutGemini/appconfig.json
Fields:
- Provider: "ollama" or "openai"
- OllamaUrl: Base URL for Ollama (e.g. http://localhost:11434)
- OpenAIUrl: Base URL for OpenAI-compatible endpoint
- CodeReviewPrompt: Instruction prefix for the diff
- RepoPath: Local path to git repository to watch
- LLMModel: Model name (e.g. gpt-oss:20b, mistral, gpt-4o, etc.)

REST Endpoints
--------------
- GET /api/config/load -> current config JSON
- POST /api/config/save -> persist new config
- GET /api/stream -> SSE stream (events: status, review)
- Static UI -> / (served from wwwroot)

SSE Event Shapes (examples)
---------------------------
status:
  { kind: "started", text: "Sending diff to Ollama (gpt-oss:20b)...", provider, model, repo, timestamp }
review:
  { text: "<LLM review markdown>", provider, model, repo, timestamp }
error status:
  { kind: "error", text: "<message>", timestamp }

Adding Providers
----------------
1. Create new *Client class with GenerateAsync(baseUrl, model, prompt, diff, ct)
2. Extend provider selection logic in Program.cs
3. Add config field(s) if needed

Extending Reviews
-----------------
- Adjust CodeReviewPrompt
- Wrap diff differently (currently inserted as fenced ```diff block)
- Add multi-pass analysis (queue tasks, push intermediate SSE events)

Build & Run
-----------
Requirements:
- Windows 10/11
- .NET 8 SDK
- WebView2 Runtime installed

Steps:
1. dotnet build -c Release
2. Run exe (opens WinForms window pointing to local server)
3. Configure repository + model via UI (calls /api/config/save)
4. Edit code in watched repo; upon save the diff is reviewed

Git Diff Logic
--------------
GitHelper.GetWorkingDiff(path) expected to return staged + unstaged working diff (implementation file present in project).

Safety / Limits
---------------
- No authentication (local use only)
- Diff size not truncated; very large diffs may slow or fail provider
- No streaming partial tokens (uses non-stream endpoints)

Planned Ideas
-------------
- Streaming token support (SSE incremental)
- Multiple concurrent repo watchers
- Persistent review history
- UI to choose commits vs working tree

License
-------
Add a license file if distributing.
