using Slx.Client.Core;
namespace Slx.Client.Windows;
public static partial class VersionedApplicationPaths
{
    // Hold ancestors while enumerating. A single locked or reparse sibling cannot mask the rest.
    private static string[] Find(VersionLookup lookup, CancellationToken token)
    {
        var candidates = new List<(string Path, DateTime Written)>();
        void Add(string path)
        {
            try
            {
                using var file = ExactExecutablePath.Open(path, token);
                candidates.Add((file.Path, File.GetLastWriteTimeUtc(file.Path)));
            }
            catch (Exception error) when (Unavailable(error)) { }
        }
        try
        {
            using var directory = ExactExecutablePath.OpenDirectory(lookup.Root, token);
            if (lookup.Stable) Add(Path.Combine(directory.Path, lookup.Member));
            int remaining = 128;
            foreach (string version in Directory.EnumerateDirectories(directory.Path, lookup.Pattern).Take(64))
            {
                token.ThrowIfCancellationRequested();
                if (!lookup.Accepts(version)) continue;
                Add(Path.Combine(version, lookup.Member));
                if (!lookup.Code || remaining == 0) continue;
                try
                {
                    using var lease = ExactExecutablePath.OpenDirectory(version, token);
                    foreach (var build in Directory.EnumerateDirectories(lease.Path).Take(Math.Min(remaining, 64)))
                    {
                        token.ThrowIfCancellationRequested();
                        remaining--;
                        if (VersionLookup.Build(Path.GetFileName(build))) Add(Path.Combine(build, lookup.Member));
                    }
                }
                catch (Exception error) when (Unavailable(error)) { }
            }
        }
        catch (Exception error) when (Unavailable(error)) { return []; }
        return candidates.OrderByDescending(item => item.Written)
            .ThenByDescending(item => item.Path, StringComparer.OrdinalIgnoreCase).Take(20)
            .Select(item => item.Path).ToArray();
    }
    // A user-context hint, never a routing decision or proof of service access.
    public static bool HasUnavailablePath(IEnumerable<AppRule> rules, CancellationToken token) =>
        rules.Any(rule => rule.Enabled && !Exists(rule.ExecutablePath, token));
    private static bool Exists(string path, CancellationToken token)
    {
        try { using var file = ExactExecutablePath.Open(path, token); return true; }
        catch (Exception error) when (Unavailable(error)) { return false; }
    }
    private static bool Unavailable(Exception error) => error is IOException or UnauthorizedAccessException or ClientFault;
}
