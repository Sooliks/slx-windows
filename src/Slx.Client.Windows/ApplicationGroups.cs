using System.Security.Cryptography;
using System.Text;
using Slx.Client.Core;
using Windows.Win32;
using Windows.Win32.Foundation;
namespace Slx.Client.Windows;
/// <summary>Known application families in the current user's context; expansion uses exact executable paths.</summary>
public static partial class ApplicationGroups
{
    private const string Family="OpenAI.Codex_2p2nqsd0c76g0";
    private static string Bin=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenAI","Codex","bin");
    public static IReadOnlyList<AppRule> Discover(CancellationToken cancellationToken = default)
    {
        var primary=PackageExecutables(cancellationToken).FirstOrDefault(File.Exists);
        var families=ApplicationFamilies.Discover(cancellationToken);
        var claude=ClaudeApplicationGroup.Current.Discover(cancellationToken)
            .Select(path=>new AppRule(ApplicationFamilies.Id(path),ClaudeApplicationGroup.Name,path));
        return primary is null?[..claude,..families]:[AppDiscovery.FromExecutable(primary) with{Name="Codex / ChatGPT"},..claude,..families];
    }
    public static AppRule Normalize(AppRule rule)=>Normalize(rule,CancellationToken.None);
    public static AppRule Normalize(AppRule rule,CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if(IsClaude(rule))return rule with{Name=ClaudeApplicationGroup.Name};
        if(!IsGroup(rule.ExecutablePath))return rule;
        var primary=PackageExecutables(cancellationToken).FirstOrDefault(File.Exists);
        return rule with{Name="Codex / ChatGPT",ExecutablePath=primary??rule.ExecutablePath};
    }
    public static List<AppRule> Expand(IEnumerable<AppRule> applications)
    {
        var expanded=new List<AppRule>();
        foreach(var original in ClaudeApplicationGroup.Current.Refresh(applications.ToArray()))
        {
            var rule=original with{ExecutablePath=ApplicationFamilies.ResolveLink(original.ExecutablePath)};
            expanded.Add(rule);
            foreach(var member in ApplicationFamilies.Members(rule.ExecutablePath))
                expanded.Add(new(ApplicationFamilies.Id(member),rule.Name,member,rule.Enabled));
            if(!IsGroup(rule.ExecutablePath))continue;
            foreach(var path in PackageExecutables().SelectMany(PackageMembers).Concat(Helpers()).Where(File.Exists))
            {
                var id=new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())).AsSpan(0,16));
                expanded.Add(new(id,rule.Name,path,rule.Enabled));
            }
        }
        var result=expanded.GroupBy(x=>x.ExecutablePath,StringComparer.OrdinalIgnoreCase)
            .Select(group=>group.First() with{Enabled=group.Any(x=>x.Enabled)}).ToList();
        if(result.Count>128)throw new ClientFault("INVALID_APPLICATIONS");
        return result;
    }
    private static readonly string PackagedCli = Path.Combine("resources", "codex.exe");
    internal static IEnumerable<string> PackageMembers(string launcher)
    {
        yield return launcher;
        var cli = Path.Combine(Path.GetDirectoryName(launcher)!, PackagedCli);
        if (File.Exists(cli)) yield return cli;
    }
    private static bool IsGroup(string path)
    {
        var packages = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps") + Path.DirectorySeparatorChar;
        if (path.StartsWith(packages + "OpenAI.Codex_", StringComparison.OrdinalIgnoreCase))
        {
            var split = path.IndexOf(Path.DirectorySeparatorChar, packages.Length);
            if (split < 0) return false;
            var member = path[(split + 1)..];
            return member.Equals(Path.Combine("app", "ChatGPT.exe"), StringComparison.OrdinalIgnoreCase)
                || member.Equals(Path.Combine("app", PackagedCli), StringComparison.OrdinalIgnoreCase);
        }
        return path.StartsWith(Bin+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
        &&(Path.GetFileName(path).Equals("codex.exe",StringComparison.OrdinalIgnoreCase)
            ||Path.GetFileName(path).Equals("codex-code-mode-host.exe",StringComparison.OrdinalIgnoreCase));
    }
    private static IEnumerable<string> Helpers()
    {
        if(!Directory.Exists(Bin))return [];
        return Directory.EnumerateDirectories(Bin).Where(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0)
            .OrderByDescending(Directory.GetLastWriteTimeUtc).Take(20)
            .SelectMany(p=>new[]{Path.Combine(p,"codex.exe"),Path.Combine(p,"codex-code-mode-host.exe")}).ToArray();
    }
    private static unsafe IReadOnlyList<string> PackageExecutables(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if(!OperatingSystem.IsWindowsVersionAtLeast(10))return [];
        uint count=0,length=0;
        var status=PInvoke.GetPackagesByPackageFamily(Family,ref count,default,ref length,default);
        if(status!=WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER||count is 0 or >32||length>262144)return [];
        var names=new PWSTR[count];var buffer=new char[length];
        fixed(char* pinned=buffer)
        {
            if(PInvoke.GetPackagesByPackageFamily(Family,ref count,names,ref length,buffer)!=WIN32_ERROR.ERROR_SUCCESS)return [];
            var paths=new List<string>();
            foreach(var name in names.Take((int)count))
            {
                cancellationToken.ThrowIfCancellationRequested();
                uint size=0;
                string full=name.ToString();
                if(PInvoke.GetPackagePathByFullName(full,ref size,default)!=WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER||size>32768)continue;
                var path=new char[size];
                if(PInvoke.GetPackagePathByFullName(full,ref size,path)==WIN32_ERROR.ERROR_SUCCESS)
                    paths.Add(Path.Combine(new string(path).TrimEnd('\0'),"app","ChatGPT.exe"));
            }
            return paths;
        }
    }
}
