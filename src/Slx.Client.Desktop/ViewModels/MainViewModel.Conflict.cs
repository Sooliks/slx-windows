using CommunityToolkit.Mvvm.Input;
using Slx.Client.Desktop.Localization;
using Slx.Client.Windows;
namespace Slx.Client.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private bool serviceScanFailed;
    private string? toolNotice;
    private string? toolName;
    public ToolService[] ToolServices { get; private set; } = [];
    public bool ToolBusy { get; private set; }
    public bool HasToolNotice => toolNotice != null;
    public bool HasToolServices => ToolServices.Length > 0;
    public bool ShowToolHelp => serviceScanFailed || HasToolServices || networkTools.Length > 0;
    public string ToolNotice => toolNotice is null ? "" : $"{toolName} · {Text.Catalog[toolNotice]}";
    public string ToolAdvice
    {
        get
        {
            var lines = new List<string>();
            if (networkTools.Contains("ExitLag")) lines.Add(Text.Catalog["ToolGame"]);
            if (networkTools.Any(n => n is not ("Winws" or "GoodbyeDPI" or "ExitLag"))) lines.Add(Text.Catalog["ToolVpn"]);
            if (networkTools.Any(n => n is "Winws" or "GoodbyeDPI")) lines.Add(Text.Catalog["ToolFilter"]);
            if (HasToolServices) lines.Add(Text.Catalog["ToolNote"]);
            if (serviceScanFailed) lines.Add(Text.Catalog["ToolUnsupported"]);
            else if (!HasToolServices && networkTools.Length > 0) lines.Add(Text.Catalog["ToolManual"]);
            return string.Join(Environment.NewLine, lines);
        }
    }
    public AsyncRelayCommand<ToolService> ToolActionCommand { get; private set; } = null!;
    public RelayCommand ToolSettingsCommand { get; private set; } = null!;

    internal void ApplyToolScan(string[]? tools, ToolService[]? services)
    {
        toolsAt = tools is null ? null : DateTimeOffset.UtcNow;
        networkTools = tools ?? [];
        serviceScanFailed = services is null;
        ToolServices = services ?? [];
        foreach (var key in new[] { nameof(ToolServices), nameof(HasToolServices), nameof(ToolAdvice), nameof(ShowToolHelp),
            nameof(ToolsSummary), nameof(ConflictHint), nameof(ShowConflict) }) OnPropertyChanged(key);
    }

    private void SetToolNotice(string key, bool busy)
    {
        ToolBusy = busy;
        toolNotice = key;
        OnPropertyChanged(nameof(ToolBusy)); OnPropertyChanged(nameof(ToolNotice)); OnPropertyChanged(nameof(HasToolNotice));
        CheckToolsCommand.NotifyCanExecuteChanged();
        ToolActionCommand.NotifyCanExecuteChanged();
        Updates.RefreshInstallAvailability();
    }

    private async Task RunToolActionAsync(ToolService? target)
    {
        if (target is null || !persistPreferences || disposed || ToolBusy || checkingTools || UpdateInProgress ||
            HasUpdateMaintenance || !ToolServices.Contains(target)) return;
        toolName = target.Name;
        SetToolNotice("ToolBusy", true);
        var language = Language;
        var result = await Task.Run(() => ToolService.RequestAsync(target, !target.Running, language));
        if (disposed) return;
        SetToolNotice(result switch
        {
            0 when target.Running => "ToolStopped", 2 => "ToolCancelled", 3 when !target.Running => "ToolRemoving",
            4 when target.Running => "ToolStopping", _ => "ToolFailed"
        }, false);
        await CheckToolsAsync(true);
    }
}
