# Privacy policy

The Coding Agent Usage Meter runs only on your PC. It has no server of its own, no account, no analytics and no telemetry. Nobody, including the author, receives data from it.

## What it reads on your PC

- `%USERPROFILE%\.claude\.credentials.json`: the Claude Code sign-in token. It is only read, never changed or copied.
- `%USERPROFILE%\.codex\auth.json`: the Codex sign-in token. It is only read, never changed or copied.
- The list of programs that listen on local ports, to show your dev servers.
- Its own settings in `%APPDATA%\ClaudeUsageWidget\settings.json`.

## What it sends, and where

| Request | Sent to | Carries |
|---|---|---|
| Claude usage limits | `api.anthropic.com` | your Claude token, as Claude Code itself sends it |
| Codex usage limits | `chatgpt.com` | your Codex token, as Codex itself sends it |
| Update check | `api.github.com` | nothing about you; it asks for the newest commit of this repository |
| Dev server names | `localhost` only | nothing leaves your PC |

Each token goes only to the company that issued it. When the Claude token has expired, the widget runs `claude mcp list` so the Claude CLI refreshes it. That command also checks the MCP servers set up in Claude Code.

## Removing it

Delete the widget's folder, the desktop shortcut, the Startup entry and `%APPDATA%\ClaudeUsageWidget`. Nothing else is left behind.

## Contact

Open an issue at https://github.com/photomohsen/Coding-Agent-Usage-Meter/issues.
