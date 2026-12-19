// PROTOTYPE: throwaway. Reads the Claude Code token read-only and asks for Usage (ADR 0001).
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace UsageWidget.Prototype;

// A Reset is null while that window hasn't started, e.g. no Session since the last one ended.
// Spend is set instead of the two windows on a plan billed by use (Enterprise): then both % are the Spend %.
record Usage(double SessionPct, DateTimeOffset? SessionReset, double WeeklyPct, DateTimeOffset? WeeklyReset, Spend? Spend = null);

/// How much of a monthly spend limit is used. Unit is the reply's currency, or "credits" when it names none.
record Spend(double Used, double Limit, double Pct, string Unit)
{
    public string Amounts => $"{Used:N2} of {Limit:N2} {Unit}";
    public string Short => $"{Used:N0} {Unit}";
}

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
        // After a sign-out the file stays, with an empty token. No refresh can bring that back.
        if (string.IsNullOrEmpty(token)) return (null, "Signed out: sign in to Claude Code again");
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
            var root = doc.RootElement;
            var five = root.GetProperty("five_hour");
            var seven = root.GetProperty("seven_day");
            // Enterprise: no 5-hour or 7-day limit, only a monthly spend limit.
            if (five.ValueKind == JsonValueKind.Null && seven.ValueKind == JsonValueKind.Null && SpendOf(root) is { } spend)
                return (new Usage(spend.Pct, null, spend.Pct, null, spend), null);
            return (new Usage(Utilization(five), Reset(five), Utilization(seven), Reset(seven)), null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return (null, "Offline");
        }
        // A reply in a shape we don't know must not close the widget.
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            return (null, "Unexpected reply: the usage format may have changed");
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

    /// From a click on "Token expired": ask the CLI to refresh now, even if it tried a minute ago. True when the token is good again.
    public static async Task<bool> RefreshNowAsync()
    {
        await RefreshWithCli(byUser: true);
        return (await ReadToken()).Expires > DateTimeOffset.UtcNow;
    }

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
        if ((FindClaude() ?? (CliPath() is var app && File.Exists(app) ? app : null)) is not { } exe) return "the claude command was not found. Install Claude Code, then run claude once";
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

    /// `claude` from PATH when it's there. Otherwise the newest CLI the Claude desktop app keeps in
    /// %APPDATA%\Claude\claude-code\<version>\<hash>\claude.exe, which it never puts on PATH.
    internal static string CliPath()
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var name in new[] { "claude.exe", "claude.cmd" })
                if (File.Exists(Path.Combine(dir.Trim('"'), name))) return "claude";

        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Claude", "claude-code");
        if (!Directory.Exists(root)) return "claude";
        return Directory.EnumerateDirectories(root)
            .Select(d => (Dir: d, Version: Version.TryParse(Path.GetFileName(d), out var v) ? v : new Version()))
            .OrderByDescending(d => d.Version)
            .SelectMany(d => Directory.EnumerateFiles(d.Dir, "claude.exe", SearchOption.AllDirectories))
            .FirstOrDefault() ?? "claude";
    }

    /// The monthly spend limit, from `spend` (`used` and `limit` in minor units with an exponent); null when the plan has none.
    static Spend? SpendOf(JsonElement root)
    {
        if (!root.TryGetProperty("spend", out var spend) || spend.ValueKind != JsonValueKind.Object) return null;
        static double? Amount(JsonElement s, string name) =>
            s.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Object
            && a.TryGetProperty("amount_minor", out var m) && m.ValueKind == JsonValueKind.Number
                ? m.GetDouble() / Math.Pow(10, a.TryGetProperty("exponent", out var e) && e.ValueKind == JsonValueKind.Number ? e.GetInt32() : 0)
                : null;
        if (Amount(spend, "used") is not { } used || Amount(spend, "limit") is not { } limit || limit <= 0) return null;
        var unit = spend.GetProperty("limit").TryGetProperty("currency", out var c) && c.ValueKind == JsonValueKind.String
            ? c.GetString()! : "credits";
        return new Spend(used, limit, used / limit * 100, unit);
    }

    // A window is null when the plan has no such limit; read it as 0% so an unknown plan doesn't close the widget.
    static double Utilization(JsonElement window) =>
        window.ValueKind == JsonValueKind.Object && window.TryGetProperty("utilization", out var u) && u.ValueKind == JsonValueKind.Number
            ? u.GetDouble() : 0;

    static DateTimeOffset? Reset(JsonElement window) =>
        window.ValueKind == JsonValueKind.Object && window.TryGetProperty("resets_at", out var at)
        && at.ValueKind == JsonValueKind.String ? DateTimeOffset.Parse(at.GetString()!) : null;
}
