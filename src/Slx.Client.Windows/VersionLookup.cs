using Slx.Client.Core;
namespace Slx.Client.Windows;

/// <summary>A version can change only inside the same product directory, for the same executable role.</summary>
internal sealed record VersionLookup(string Root, string Pattern, string Member, bool Stable = false, bool Code = false)
{
    internal static VersionLookup? Match(string path, bool recovery)
    {
        if (!PlanValidator.IsExecutablePath(path)) return null;
        path = path.Replace('/', '\\');
        if (!Same(path, Path.GetFullPath(path))) return null;
        string file = Path.GetFileName(path), parent = Up(path), root = Up(parent);
        string version = Path.GetFileName(parent);
        foreach (var (suffix, name) in Browsers)
        {
            if (!Same(file, name)) continue;
            if (Ends(parent, suffix)) return new(parent, "*", name, true);
            if (Ends(root, suffix) && Numeric(version)) return new(root, "*", name, true);
        }
        if (Same(file, "Discord.exe"))
        {
            if (Ends(parent, "Discord")) return new(parent, "app-*", file, true);
            if (Ends(root, "Discord") && Starts(version, "app-")) return new(root, "app-*", file, true);
        }
        if (Same(file, "RobloxPlayerBeta.exe") && Starts(version, "version-") && Ends(root, @"Roblox\Versions"))
            return new(root, "version-*", file);
        if (!recovery) return null; // The desktop has its own per-user registration and group discovery.
        if (Same(file, "claude.exe") && Build(version)) { parent = root; root = Up(parent); version = Path.GetFileName(parent); }
        if (Same(file, "claude.exe") && Ends(root, @"Roaming\Claude\claude-code") && Numeric(version))
            return new(root, "*", file, Code: true);
        string member = file;
        if (Same(file, "chrome-native-host.exe") && Same(version, "resources"))
        {
            member = Path.Combine("resources", file);
            parent = root; root = Up(parent); version = Path.GetFileName(parent);
        }
        if (Ends(root, @"Local\AnthropicClaude") && Starts(version, "app-") && Numeric(version[4..])
            && (Same(member, "claude.exe") || Same(member, "squirrel.exe") || Same(member, @"resources\chrome-native-host.exe")))
            return new(root, "app-*", member, Same(file, "claude.exe"));
        if (Ends(root, @"Local\OpenAI\Codex\bin") && (Same(file, "codex.exe") || Same(file, "codex-code-mode-host.exe"))
            && BuildName(version)) return new(root, "*", file);
        var packages = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps");
        if (!Starts(path, packages + "\\")) return null;
        string[] parts = path[(packages.Length + 1)..].Split('\\', 2);
        return parts.Length == 2 && CodexPackage(parts[0])
            && (Same(parts[1], @"app\ChatGPT.exe") || Same(parts[1], @"app\resources\codex.exe"))
            ? new(packages, "OpenAI.Codex_*_x64__2p2nqsd0c76g0", parts[1]) : null;
    }
    private static readonly (string, string)[] Browsers = [
        (@"Yandex\YandexBrowser\Application", "browser.exe"),
        (@"Google\Chrome\Application", "chrome.exe"),
        (@"Microsoft\Edge\Application", "msedge.exe")
    ];
    internal bool Accepts(string directory)
    {
        string name = Path.GetFileName(directory);
        if (Pattern.StartsWith("OpenAI.", StringComparison.Ordinal)) return CodexPackage(name);
        if (Ends(Root, @"Local\OpenAI\Codex\bin")) return BuildName(name);
        if (Pattern == "*") return Numeric(name);
        if (Ends(Root, @"Local\AnthropicClaude")) return Starts(name, "app-") && Numeric(name[4..]);
        return Starts(name, Pattern[..^1]) && BuildName(name[(Pattern.Length - 1)..]);
    }
    internal static bool CodexPackage(string name)
    {
        var parts = name.Split('_');
        return parts.Length == 5 && Same(parts[0], "OpenAI.Codex") && Numeric(parts[1]) && parts[1].Count(c => c == '.') == 3
            && Same(parts[2], "x64") && parts[3].Length == 0 && Same(parts[4], "2p2nqsd0c76g0");
    }
    internal static bool Build(string name) => name.Length == 12 && name.All(char.IsAsciiHexDigit);
    private static bool BuildName(string name) => name.Length is > 0 and <= 128 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');
    private static bool Numeric(string name) => name.Length <= 64 && name.All(c => char.IsAsciiDigit(c) || c == '.') && Version.TryParse(name, out _);
    private static string Up(string path) => Path.GetDirectoryName(path) ?? "";
    private static bool Ends(string path, string suffix) => path.EndsWith("\\" + suffix, StringComparison.OrdinalIgnoreCase);
    private static bool Starts(string value, string prefix) => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
}
