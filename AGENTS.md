# Treasure Hunt Windows

Fix the clock, preserve the gameplay.

## Project directories

Keep deliberately generated project files under the repository root whenever technically possible. On Mike's computer the root is `C:\Users\Mike\source\Treasure-Hunt-Windows`. Use short, descriptive names.

- `bin\Debug` holds the current playable development build.
- `Tests` holds tracked regression test source and instructions.
- `TestBuilds\<topic>` holds separate playable testing builds.
- `Diagnostics\<topic>` holds diagnostic evidence, process dumps, logs and reports.
- `Installers` holds generated installation packages.
- `Dependencies` holds external runtime dependencies.

Keep generated testing builds, dumps, installers, personal saves and cheats out of Git. Preserve existing recordings, personal files and unrelated development changes. Verify copied evidence and accepted builds by SHA-256. Retain external archives and testing directories unless Mike approves deletion.

Do not use Codex visualization directories for project deliverables. Leave Codex-managed internal files alone.

Keep gameplay corrections isolated. Wait for Mike's interactive acceptance and explicit approval before committing or pushing gameplay changes.
