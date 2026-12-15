using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Slx.Client.Core;

namespace Slx.Client.Windows;

// Local-only. Neither the executable path nor the identity hash is part of a support report.
public sealed record ToolService(string Name, string Product, string Executable, bool Running, string Identity)
{
    internal static readonly string[] Names = ["zapret", "zapret2", "GoodbyeDPI"];
    internal static ToolService? Match(string name, string command, uint type, uint state)
    {
        if (type != 0x10 || state is not (1 or 4) || !Names.Contains(name, StringComparer.Ordinal)
            || command.Length is 0 or > 8192 || command.Any(char.IsControl)) return null;
        var line = command.Trim();
        if (line.Length == 0) return null;
        string exe;
        if (line[0] == '"')
        {
            int end = line.IndexOf('"', 1);
            if (end < 2 || end + 1 < line.Length && line[end + 1] != ' ') return null;
            exe = line[1..end];
        }
        else exe = line.Split(' ', 2)[0];
        if (exe.Length < 7 || !char.IsAsciiLetter(exe[0]) || exe[1..3] != @":\"
            || exe[3..].IndexOfAny([':', '/', '%', '"', '|', '*', '?', '<', '>']) >= 0
            || exe.Any(c => char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)
            || exe.Split('\\').Any(part => part.Length == 0 || part.EndsWith('.') || part.EndsWith(' '))) return null;
        var file = Path.GetFileName(exe).ToLowerInvariant();
        bool goodbye = name == "GoodbyeDPI";
        if (goodbye ? file != "goodbyedpi.exe" : file is not ("winws.exe" or "winws2.exe")) return null;
        var identity = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name + "\n" + command)));
        return new(name, goodbye ? "GoodbyeDPI" : "Zapret", exe, state == 4, identity);
    }

    public static ToolService[]? Observe() => ToolServiceControl.Observe();

    internal static bool Valid(string[] args) =>
        args is ["--slx-network-tool", "pause" or "remove", _, _, "ru" or "en"]
        && Names.Contains(args[2], StringComparer.Ordinal) && args[3].Length == 64 && args[3].All(char.IsAsciiHexDigit);

    public static async Task<int> RequestAsync(ToolService target, bool remove, string language)
    {
        string[] args = ["--slx-network-tool", remove ? "remove" : "pause", target.Name, target.Identity, language];
        if (!Valid(args) || target.Running == remove) return 1;
        try
        {
            string root = IntegratedUpdatePaths.ValidateInstallation(AppContext.BaseDirectory);
            string service = Path.Combine(root, "service", "SLX.Service.exe");
            var version = FileVersionInfo.GetVersionInfo(service).ProductVersion;
            if (version is null || version != FileVersionInfo.GetVersionInfo(Path.Combine(root, "SLX VPN.exe")).ProductVersion) return 1;
            var start = new ProcessStartInfo(service)
            {
                UseShellExecute = true, Verb = "runas", WorkingDirectory = Path.GetDirectoryName(service)!,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var child = Process.Start(start);
            if (child is null) return 1;
            await child.WaitForExitAsync().ConfigureAwait(false);
            return child.ExitCode;
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 1223) { return 2; }
        catch (Exception error) when (error is ClientFault or Win32Exception or IOException or UnauthorizedAccessException
            or InvalidOperationException or System.Security.SecurityException) { return 1; }
    }

    public static int ConfirmAction(string[] args) => Valid(args) ? ToolServiceControl.Confirm(args) : 1;
}
