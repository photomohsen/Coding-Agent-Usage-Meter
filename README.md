# Coding Agent Usage Meter

**A small Windows widget that shows how much of your Claude Code and Codex limits you have used, and the local dev servers you have running.**

<p align="center">
  <img src="docs/images/hero.png" width="315" alt="The widget in the Bars look: Claude on top, Codex below, each with its 5-hour and 7-day use">
</p>

Claude Code and Codex both stop you when you hit a limit: one that resets every **5 hours** and one that resets every **7 days**. This widget sits on your desktop, above the clock, and shows both for each agent, so you always know how much you have left.

- **5h** and **7d** show how much of each limit is used. Blue is fine, **amber at 75%**, **red at 90%**.
- **2h 13m** is the time until the 5-hour limit resets.
- It updates by itself every few minutes. Click it to update now.
- If it can't update (offline, signed out), the numbers turn grey and it says why. Signed out? Click the red ⚠ to sign in.
- On an **Enterprise** plan there is no 5-hour or 7-day limit. Claude then shows one **mo** bar: how much of your monthly spend limit is used, with the amount beside it (for example *965 USD*). Hover for *used of limit*.
- It lists your **local dev servers** (`localhost:3000`, Docker containers in WSL and so on), so you can open or stop them in one click.

Codex shows up by itself if you have it installed. If not, you only see Claude.

> For **Windows 11** only. Not made by or connected to Anthropic or OpenAI.

## Contents

- [Install](#install)
- [Use it](#use-it)
- [Six looks](#six-looks)
- [What the colours and signs mean](#what-the-colours-and-signs-mean)
- [Settings](#settings)
- [Tray icon](#tray-icon)
- [Dev servers](#dev-servers)
- [Is it safe?](#is-it-safe)
- [For developers](#for-developers)

## Install

You need:

- **Windows 11**
- **Claude Code**, signed in with a Claude Pro, Max or Enterprise plan. Check by running `claude` in a terminal.
- **Codex** (optional), signed in with ChatGPT

### The quick way

Open **PowerShell** (Start → type `PowerShell`), paste this line and press Enter:

```powershell
irm https://raw.githubusercontent.com/photomohsen/Coding-Agent-Usage-Meter/main/install.ps1 | iex
```

It downloads the widget to `%LOCALAPPDATA%\Coding Agent Usage Meter`, installs .NET 10 if you don't have it, puts a **Coding Agent Usage Meter** shortcut on your desktop and starts the widget. It updates itself: every 6 hours it checks GitHub, and when there is a newer version it installs it and starts again, with a note by the clock (*Updated to the latest version*). Turn this off in **Settings → Update automatically**; then right-click the widget → **Check for updates**, which says **Update available…** when GitHub has a newer version. A copy you cloned with git never updates itself: use `git pull`.

### Or download the ZIP

1. **Download it.** On this page click **Code → Download ZIP**, then unzip it to a folder you'll keep (for example `Documents\Coding Agent Usage Meter`). The widget runs from this folder, so don't delete it.
2. **Double-click `Install.cmd`.** It installs .NET 10 if you don't have it, builds the widget, puts a **Coding Agent Usage Meter** shortcut on your desktop and starts the widget.
   If Windows shows *"Windows protected your PC"*, click **More info → Run anyway**.
3. **That's it.** The widget appears above the clock. Drag it anywhere.

To update, unzip the new ZIP over the old folder and double-click `Install.cmd` again. Your settings are kept.

<details>
<summary>Install by hand instead</summary>

```bash
winget install Microsoft.DotNet.SDK.10
git clone https://github.com/photomohsen/Coding-Agent-Usage-Meter.git
cd Coding-Agent-Usage-Meter
dotnet build prototype/UsageWidget.Prototype
```

Then double-click `Start Widget.vbs` to start it.

</details>

### Starting it later

- Double-click **Coding Agent Usage Meter** on your desktop.
- Or let it start by itself: right-click the widget → **Settings** → turn on **Start with Windows**.

To quit, right-click the widget → **Quit**.

### If it doesn't start

If **Smart App Control** is on, Windows sometimes blocks the widget, because a widget built on your PC is not signed. This happens most often just after you sign in. The launcher then tries again every 30 seconds for 4 minutes. If every try fails, you see the message *"Windows blocked the widget"*. Start the widget again: Windows lets it run some of the time. To stop the blocks, turn off Smart App Control in **Windows Security → App & browser control → Smart App Control settings**. Signed releases, which Smart App Control lets run, are on the way: see [Code signing](#code-signing).

## Use it

| Do this | To |
|---|---|
| Click | Update now |
| Drag | Move it (it remembers where). Drop it near the clock and it snaps into place just above it |
| Hover an agent | See a card with both limits, their reset times, and why the numbers are old if they are |
| Right-click | Open the menu: update, sign in (only when signed out), **Themes** (hover to pick a look), Compact, Settings, Help, Quit |
| Click a red ⚠ | Sign in: a terminal runs `claude auth login` or `codex login`, and the widget updates when it closes |
| Ctrl + mouse wheel | Make it bigger or smaller |
| ← / → | Switch look |

The widget also hides by itself while a full-screen app, game or presentation is open.

<p>
  <img src="docs/images/tip.png" width="300" alt="The hover card: both limits, their resets and the last update">
  &nbsp;
  <img src="docs/images/menu.png" width="150" alt="The right-click menu">
</p>

## Six looks

Pick one in **Settings → Look**, the right-click menu → **Themes**, or with ← / →. Each look has a **Full** set and a **Compact** set: Compact shows fewer parts (for example only the higher limit, no labels), so it takes less room.

| Look | Full | Compact |
|---|---|---|
| **Bars** (default) · a bar per limit | <img src="docs/images/looks/bars.png" width="260"> | <img src="docs/images/looks/bars-compact.png" width="260"> |
| **Rings** · a ring per limit around the logo | <img src="docs/images/looks/rings.png" width="260"> | <img src="docs/images/looks/rings-compact.png" width="260"> |
| **Target** · a double ring, like the tray icon | <img src="docs/images/looks/target.png" width="260"> | <img src="docs/images/looks/target-compact.png" width="260"> |
| **Gauge** · a half dial, 5h outside, 7d inside | <img src="docs/images/looks/gauge.png" width="260"> | <img src="docs/images/looks/gauge-compact.png" width="260"> |
| **Strip** · one thin line per agent | <img src="docs/images/looks/strip.png" width="260"> | <img src="docs/images/looks/strip-compact.png" width="260"> |
| **Numbers** · just the numbers, big | <img src="docs/images/looks/numbers.png" width="260"> | <img src="docs/images/looks/numbers-compact.png" width="260"> |

Every part of a look can be turned on or off in Settings. A few you might like:

| Pace tick and "fast" | Blocks instead of bars | Side by side | "Updated" time and clock time |
|---|---|---|---|
| <img src="docs/images/options/pace.png" width="200"> | <img src="docs/images/options/blocks.png" width="200"> | <img src="docs/images/options/side-by-side.png" width="200"> | <img src="docs/images/options/updated-clock.png" width="200"> |

The **pace tick** marks where you'd be if you used the limit evenly until it resets. "fast" means you're ahead of it.

## What the colours and signs mean

| Normal | High | Old numbers | Not signed in |
|---|---|---|---|
| <img src="docs/images/states/claude-only.png" width="200"> | <img src="docs/images/states/high.png" width="200"> | <img src="docs/images/states/stale.png" width="200"> | <img src="docs/images/states/signin.png" width="200"> |
| Blue: under 75% | Amber at 75%, red at 90% | Grey, with **⚠** and the reason | **—** and what to do |

When the numbers are old, hover the agent to see why and since when:

<img src="docs/images/tip-stale.png" width="320" alt="The hover card of an agent whose token expired">

## Settings

Right-click the widget → **Settings**.

<img src="docs/images/settings.png" width="330" align="right" alt="The Settings window">

- **Look** and **Compact**, and under them every part of that look: which limits, the logo, the percent, labels, bar style and length, the pace tick, the reset time (time left or clock time), the "Updated" time, and how much to say when the numbers are old. **Back to suggested** undoes your changes to that look.
- **Tray icon**: bars or rings.
- **Size** and **Opacity when idle**.
- **Update every** 1 to 30 minutes.
- **Always on top**, **Show Codex**, **Start with Windows**, **Update automatically** (on by default).
- **Reset position**, if it's ever off screen.

Settings are saved in `%APPDATA%\ClaudeUsageWidget\settings.json`.

<br clear="right">

## Tray icon

Next to the clock there is a small icon with two bars: Claude on top, Codex below. Each bar fills with the usage and turns amber at 75% and red at 90%. It turns grey when the numbers are old.

In **Settings → Tray icon** you can pick **Rings** instead: Claude is the outer ring and Codex the inner one. Without Codex, the outer ring is the 5-hour use and the inner ring the 7-day use.

<img src="docs/images/tray.png" width="500" alt="The tray icon in every state, as bars and as rings, on dark and light taskbars">

| Do this | To |
|---|---|
| Hover the icon | See the numbers |
| Click the icon | Hide or show the widget |
| Right-click the icon | Update now, Settings, Quit |

## Dev servers

Under the look, the widget lists the local dev servers you have running. Each row shows the port and the title of the page it serves. A server with no page (an API, a debugger port) shows its project name instead.

<p>
  <img src="docs/images/servers.png" width="315" alt="Three dev servers under the Bars look">
  &nbsp;
  <img src="docs/images/tip-server-wsl.png" width="420" alt="The hover card of a Docker project in WSL">
</p>

- **Click `:3000`** to open `localhost:3000` in your browser.
- **Hover a row** to see the project, its folder and what runs it.
- **Close** stops it. It always asks first.

It finds:

- **Programs on Windows**: node, deno, bun, python, dotnet, java, ruby, php, go, vite, hugo and a few more. The project is named after the git repo the server runs in, so a server started in `my-repo\app` shows as `my-repo`. A git worktree shows as its main repo. Without a repo, the name is the nearest folder with a `package.json`, `.csproj`, `pyproject.toml` and so on. Close stops the program and everything it started.
- **Docker containers in WSL**: shown under their Compose project (`accounting`, `erpnext`…), with the folder in WSL. Close runs `docker stop` on that project's containers. They keep their data and start again with `docker compose up`.
- **Programs running in WSL** (a node or python server started there), named after their git repo too. Close stops that program.

System services that also listen on a port never show, so you can't stop one by mistake.

<img src="docs/images/confirm.png" width="330" alt="Close asks first">

## Is it safe?

Yes. It only reads, on your own PC, the sign-in that Claude Code and Codex already saved, and asks Anthropic and OpenAI for your usage. Nothing is sent anywhere else, and it never changes your sign-in.

Each PC shows the usage of whoever is signed in on it.

| Agent | Reads | Asks |
|---|---|---|
| Claude Code | `~/.claude/.credentials.json` | `api.anthropic.com/api/oauth/usage` |
| Codex | `~/.codex/auth.json` | `chatgpt.com/backend-api/wham/usage` |

- The tokens are only read. When the Claude token has expired, the widget runs `claude mcp list` in the background so the Claude CLI refreshes it: on its own at most every 10 minutes, and at once when you click the widget.
- When Codex can't be reached, it shows the last limits from Codex's own logs (`~/.codex/sessions`), in grey.
- These endpoints aren't documented, so a change on their side can break the widget.

Full details: [PRIVACY.md](PRIVACY.md).

### Code signing

Windows Smart App Control blocks unsigned programs, so the releases on the [Releases](https://github.com/photomohsen/Coding-Agent-Usage-Meter/releases) page are signed. GitHub Actions builds them from this repository ([`release.yml`](.github/workflows/release.yml)), and SignPath signs them.

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## For developers

It's a WPF app on .NET 10, in [`prototype/UsageWidget.Prototype`](prototype/UsageWidget.Prototype).

```bash
dotnet build prototype/UsageWidget.Prototype
```

| File | What's in it |
|---|---|
| `PrototypeWindow.cs` | The widget window and the six looks |
| `Settings.cs`, `SettingsWindow.cs` | Saved settings and each look's options |
| `ClaudeUsageClient.cs`, `CodexUsageClient.cs` | Reading the usage |
| `DevServers.cs` | Finding and stopping dev servers, on Windows and in WSL |
| `TrayIcon.cs` | The tray icon |
| `Qa.cs`, `E2e.cs` | The screenshot check and the end-to-end test |

It runs through `dotnet.exe` instead of its own `.exe`, so it also works where company app control blocks unsigned programs. Smart App Control checks the `.dll` too, so it can still block the widget. `Start Widget.vbs` waits while the widget runs. When Smart App Control blocks it, the script tries again every 30 seconds, up to 8 times, and shows a message only when every try fails.

### Checks

**Screenshots of every look and state**, with made-up numbers. The pictures in this README come from it:

```bash
dotnet prototype/UsageWidget.Prototype/bin/Debug/net10.0-windows/UsageWidget.Prototype.dll --qa qa
```

**End-to-end test of the dev servers.** It starts a real server in WSL, a real Docker container and a Windows python server. It checks the widget finds each one under the right project, stops each one through the widget's own Close, and checks it's gone and that WSL's other ports still work. Name servers you already run to check they're found too:

```bash
dotnet prototype/UsageWidget.Prototype/bin/Debug/net10.0-windows/UsageWidget.Prototype.dll --e2e 8069:accounting,8080:erpnext
```

It prints one PASS or FAIL line per check, ends with `E2E PASSED` or `E2E FAILED`, and saves the same lines to `e2e.log` next to the dll. It needs WSL with Docker and the `redis:6.2-alpine` image, and cleans up after itself.

Why it works this way: [docs/adr](docs/adr). Words used in the code: [GLOSSARY.md](GLOSSARY.md).

## License

[MIT](LICENSE)
