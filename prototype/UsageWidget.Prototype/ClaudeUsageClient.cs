// PROTOTYPE: throwaway. Reads the Claude Code token read-only and asks for Usage (ADR 0001).
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace UsageWidget.Prototype;

// A Reset is null while that window hasn't started, e.g. no Session since the last one ended.
record Usage(double SessionPct, DateTimeOffset? SessionReset, double WeeklyPct, DateTimeOffset? WeeklyReset);

static class ClaudeUsageClient
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    static readonly string CredentialsPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", ".credentials.json");

    /// Set by the last FetchAsync when the server asked to wait before the next Update.
    public static TimeSpan? RetryAfter { get; private set; }

    /// `byUser`: the user clicked the widget or chose Update now, so the CLI refresh runs even inside the 10 minutes.
    public static async Task<(Usage? Usage, string? Error)> FetchAsync(bool byUser = false)
    {
        RetryAfter = null;
        if (!File.Exists(CredentialsPath)) return (null, "Sign in to Claude Code first");

        var (token, expires) = await ReadToken();
        // Only the command-line claude refreshes this file (the desktop app keeps its own sign-in), so it can sit
        // expired while the user works. Ask the CLI to refresh it rather than refreshing it ourselves.
        if (expires < DateTimeOffset.UtcNow)
        {
            var why = await RefreshWithCli(byUser);
            (token, expires) = await ReadToken();
            if (expires < DateTimeOffset.UtcNow) return (null, $"Token expired: {why}");
        }

        var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/api/oauth/usage");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Headers.Add("anthropic-beta", "oauth-2025-04-20");
        req.Headers.UserAgent.ParseAdd("claude-usage-widget-prototype");

        try
        {
            using var res = await Http.SendAsync(req);
            if (res.StatusCode == HttpStatusCode.Unauthorized) return (null, "Open Claude Code to sign in again");
            // Too many Updates close together (e.g. several restarts): wait as long as the server asks.
            if (res.StatusCode == HttpStatusCode.TooManyRequests)
            {
                RetryAfter = res.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(2);
                return (null, "Rate limited");
            }
            if (!res.IsSuccessStatusCode) return (null, $"Offline (HTTP {(int)res.StatusCode})");

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            var five = doc.RootElement.GetProperty("five_hour");
            var seven = doc.RootElement.GetProperty("seven_day");
            return (new Usage(
                five.GetProperty("utilization").GetDouble(),
                Reset(five),
                seven.GetProperty("utilization").GetDouble(),
                Reset(seven)), null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return (null, "Offline");
        }
    }

    static async Task<(string Token, DateTimeOffset Expires)> ReadToken()
    {
        // Share everything so Claude Code can keep writing the file while we read it. Never write it.
        using var stream = new FileStream(CredentialsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var doc = await JsonDocument.ParseAsync(stream);
        var oauth = doc.RootElement.GetProperty("claudeAiOauth");
        return (oauth.GetProperty("accessToken").GetString()!,
            DateTimeOffset.FromUnixTimeMilliseconds(oauth.GetProperty("expiresAt").GetInt64()));
    }

    static DateTime lastRefresh = DateTime.MinValue;
    static Process? running;

    /// Runs `claude mcp list`, which makes the CLI refresh the expired token and save it (it signs in to the claude.ai
    /// connectors), without using any
    /// Usage. Returns why the token is still expired if it is, shown after "Token expired: ". On its own at most every
    /// 10 minutes, so a CLI that can't refresh isn't started on every Update; a click runs it at once.
    static async Task<string> RefreshWithCli(bool byUser)
    {
        const string retry = "click the widget to try again, or run claude in a terminal";
        // A slow start from an earlier Update may still be refreshing: wait for it instead of starting a second CLI.
        if (running is { HasExited: false } busy) return await Finish(busy);
        if (!byUser && DateTime.Now - lastRefresh < TimeSpan.FromMinutes(10))
            return $"the claude command could not refresh it; {retry}";
        lastRefresh = DateTime.Now;
        if (FindClaude() is not { } exe) return "the claude command was not found. Install Claude Code, then run claude once";
        try
        {
            var start = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? new ProcessStartInfo(exe, "mcp list")
                : new ProcessStartInfo("cmd.exe", $"/c \"\"{exe}\" mcp list\"");
            start.CreateNoWindow = true;
            start.UseShellExecute = false;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            // Started from inside a Claude Code session, the CLI would use that session's sign-in, not the file's.
            foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("CLAUDE") || k.StartsWith("ANTHROPIC")).ToList())
                start.Environment.Remove(name);
            running = Process.Start(start)!;
            // Read both streams, so a full pipe can never stall the CLI.
            running.OutputDataReceived += (_, _) => { };
            running.ErrorDataReceived += (_, _) => { };
            running.BeginOutputReadLine();
            running.BeginErrorReadLine();
            return await Finish(running);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return $"the claude command could not start; {retry}";
        }

        static async Task<string> Finish(Process cli)
        {
            // A cold start on a busy PC can take a while. Past the wait the CLI is left running: it still saves the
            // token when it gets there, and the next Update reads it.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            try { await cli.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { return $"the claude command is still starting; {retry}"; }
            return cli.ExitCode == 0
                ? $"the claude command ran but did not refresh it; {retry}"
                : $"the claude command failed (exit {cli.ExitCode}); {retry}";
        }
    }

    /// claude on PATH, else where its installer puts it: the widget may start at login with a PATH that lacks it.
    static string? FindClaude()
    {
        var dirs = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"));
        foreach (var dir in dirs)
            foreach (var ext in new[] { ".exe", ".cmd" })
            {
                try { if (Path.Combine(dir.Trim('"'), "claude" + ext) is var p && File.Exists(p)) return p; }
                catch (ArgumentException) { } // a malformed PATH entry
            }
        return null;
    }

    static DateTimeOffset? Reset(JsonElement window) =>
        window.TryGetProperty("resets_at", out var at) && at.GetString() is { } s ? DateTimeOffset.Parse(s) : null;
}
