using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace Slx.Client.Windows;

// One interactive invocation under the user's administrator token. This is never reachable from the SLX pipe.
internal static class ToolServiceControl
{
    private const uint Read = 0x0001 | 0x0004; // QUERY_CONFIG | QUERY_STATUS
    private const uint Stop = 0x0020, Delete = 0x10000;
    internal static ToolService[]? Observe()
    {
        using var manager = OpenSCManagerW(null, null, 1);
        if (manager.IsInvalid) return null;
        var items = new List<ToolService>();
        foreach (var name in ToolService.Names)
        {
            using var service = OpenServiceW(manager, name, Read);
            if (service.IsInvalid)
            {
                if (Marshal.GetLastWin32Error() == 1060) continue;
                return null;
            }
            if (ReadTarget(service, name) is not { } target) return null;
            items.Add(target);
        }
        return items.ToArray();
    }

    private static ToolService? ReadTarget(Handle service, string name)
    {
        if (!QueryServiceStatus(service, out var state)) return null;
        // QUERY_SERVICE_CONFIGW is bounded to 8 KiB by SCM.
        var data = Marshal.AllocHGlobal(8192);
        try
        {
            if (!QueryServiceConfigW(service, data, 8192, out _)) return null;
            var config = Marshal.PtrToStructure<Config>(data);
            if (config.Type != state.Type || config.Command == IntPtr.Zero) return null;
            return ToolService.Match(name, Marshal.PtrToStringUni(config.Command) ?? "", state.Type, state.State);
        }
        finally { Marshal.FreeHGlobal(data); }
    }

    internal static int Confirm(string[] args)
    {
        if (!Environment.UserInteractive || !ToolService.Valid(args)) return 1;
        using var user = WindowsIdentity.GetCurrent();
        if (user.IsSystem || !new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator)) return 1;
        using var manager = OpenSCManagerW(null, null, 1);
        if (manager.IsInvalid) return 1;
        bool remove = args[1] == "remove";
        var name = args[2];
        using var service = OpenServiceW(manager, name, Read | (remove ? Delete : Stop));
        if (service.IsInvalid || ReadTarget(service, name) is not { } selected || selected.Identity != args[3]
            || selected.Running == remove) return 1;
        var question = args[4] == "ru"
            ? remove ? "Удалить остановленную службу из Windows? Для возврата понадобится заново установить службу. Файлы и WinDivert останутся."
                : "Остановить службу? Это может прервать соединения. Автозапуск останется без изменений."
            : remove ? "Remove this stopped service from Windows? Restoring it requires service installation. Files and WinDivert will remain."
                : "Stop this service? Connections may drop. Startup settings will stay unchanged.";
        // Separate native prompt after elevation. The safe default is No. Never run the target or any vendor script.
        if (MessageBoxW(IntPtr.Zero, $"{question}\n\n{selected.Product} ({name})\n{selected.Executable}",
            "SLX VPN", 0x0004 | 0x0030 | 0x0100 | 0x10000) != 6) return 2;
        if (ReadTarget(service, name) != selected) return 1;
        if (remove) return DeleteService(service) ? 3 : 1;
        if (!ControlService(service, 1, out _)) return 1;
        for (int i = 0; i < 40; i++)
        {
            if (!QueryServiceStatus(service, out var status)) return 1;
            if (status.State == 1) return 0;
            Thread.Sleep(150);
        }
        return 4;
    }

    private sealed class Handle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public Handle() : base(true) { }
        protected override bool ReleaseHandle() => CloseServiceHandle(handle);
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Config { public uint Type, Start, Error; public IntPtr Command; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Status { public uint Type, State, Accepted, Exit, SpecificExit, Checkpoint, Hint; }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern Handle OpenSCManagerW(string? machine, string? db, uint access);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern Handle OpenServiceW(Handle manager, string name, uint access);
    [DllImport("advapi32.dll", ExactSpelling = true)]
    private static extern bool QueryServiceConfigW(Handle service, IntPtr data, uint length, out uint size);
    [DllImport("advapi32.dll")]
    private static extern bool QueryServiceStatus(Handle service, out Status status);
    [DllImport("advapi32.dll")]
    private static extern bool ControlService(Handle service, uint command, out Status status);
    [DllImport("advapi32.dll")]
    private static extern bool DeleteService(Handle service);
    [DllImport("advapi32.dll")]
    private static extern bool CloseServiceHandle(IntPtr handle);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(IntPtr hwnd, string message, string title, uint flags);
}
