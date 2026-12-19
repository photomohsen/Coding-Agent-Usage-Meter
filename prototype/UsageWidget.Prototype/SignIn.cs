// PROTOTYPE: throwaway. Signs in to Claude Code or Codex from the widget: a terminal runs the agent's own login,
// so the widget still never writes a token itself (ADR 0001).
using System.Diagnostics;

namespace UsageWidget.Prototype;

static class SignIn
{
    /// Opens a terminal with `claude auth login` or `codex login` and finishes when that window closes.
    /// The window closes by itself after a good sign-in and waits for a key after a failed one, so the error can be read.
    /// False when the terminal could not start.
    public static async Task<bool> RunAsync(string agent)
    {
        var command = agent == "claude" ? $"\"{ClaudeUsageClient.CliPath()}\" auth login" : "codex login";
        // The widget runs with a hidden console, which a child cmd would share, so `start` opens a new, visible
        // console window. /wait keeps this hidden cmd running until that window closes.
        var start = new ProcessStartInfo("cmd.exe", $"/c start \"Sign in to {Name(agent)}\" /wait cmd /c \"{command} || pause\"")
        {
            UseShellExecute = false, CreateNoWindow = true,
        };
        // Started from inside a Claude Code session, the CLI would sign in that session, not the one the widget reads.
        foreach (var key in start.Environment.Keys.Where(k => k.StartsWith("CLAUDE") || k.StartsWith("ANTHROPIC")).ToList())
            start.Environment.Remove(key);
        try
        {
            using var terminal = Process.Start(start)!;
            await terminal.WaitForExitAsync();
            return true;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    public static string Name(string agent) => agent == "claude" ? "Claude" : "Codex";
}
