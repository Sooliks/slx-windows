using Slx.Client.Core;
namespace Slx.Client.Windows;

public static partial class VersionedApplicationPaths
{
    public static bool NeedsRefresh(AppRule rule) => VersionLookup.Match(rule.ExecutablePath, false) is not null;
    public static IReadOnlyList<AppRule> Refresh(IReadOnlyList<AppRule> rules, CancellationToken token = default) =>
        Repair(rules, false, token);
    public static IReadOnlyList<AppRule> RefreshProtected(IReadOnlyList<AppRule> rules, CancellationToken token) =>
        Repair(rules, true, token);

    private static IReadOnlyList<AppRule> Repair(IReadOnlyList<AppRule> rules, bool recovery, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var result = new List<AppRule>();
        var paths = new Dictionary<string, AppRule>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules)
            if (!paths.TryAdd(rule.ExecutablePath.Replace('/', '\\'), rule)) throw new ClientFault("INVALID_APPLICATIONS");
        var emitted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ids = rules.Select(rule => rule.Id).ToHashSet();
        var cache = new Dictionary<VersionLookup, string[]>();
        foreach (var rule in rules)
        {
            token.ThrowIfCancellationRequested();
            var lookup = VersionLookup.Match(rule.ExecutablePath, recovery);
            if (lookup is null || recovery && !rule.Enabled) { result.Add(rule); continue; }
            if (!cache.TryGetValue(lookup, out var candidates))
                cache[lookup] = candidates = Find(lookup, token);
            string original = rule.ExecutablePath.Replace('/', '\\');
            // Keep every explicit sibling's switch and identity. Retire a missing duplicate only
            // when the same role has a validated replacement with the same enabled state.
            var available = candidates.Where(path => !paths.TryGetValue(path, out var saved) || saved.Enabled == rule.Enabled).ToArray();
            if (available.Length == 0 || available.Contains(original, StringComparer.OrdinalIgnoreCase) || Exists(original, token))
                result.Add(rule);
            else if (!available.Any(paths.ContainsKey) && emitted.Add(available[0]))
                result.Add(rule with { ExecutablePath = available[0] });
            foreach (var path in available)
            {
                if (paths.ContainsKey(path) || !emitted.Add(path)) continue;
                var id = ApplicationFamilies.Id(path);
                for (int attempt = 1; !ids.Add(id); attempt++) id = ApplicationFamilies.Id(path + "|" + attempt);
                result.Add(rule with { Id = id, ExecutablePath = path });
            }
        }
        token.ThrowIfCancellationRequested();
        return result;
    }
}
