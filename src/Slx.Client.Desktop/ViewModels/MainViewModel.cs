using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slx.Client.Core;
using Slx.Client.Desktop.Localization;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Windows;
namespace Slx.Client.Desktop.ViewModels;
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly UserSettingsStore store = new();
    private readonly bool persistPreferences;
    private readonly SubscriptionClient subscriptions = new();
    private readonly ServiceClient service = new();
    private ClientPreferences preferences = new();
    private StoredSubscription? saved;
    private TunnelStatus? status;
    private string? lastServiceCode;
    private string page = "connection", search = "", importLink = "", messageKey = "";
    private bool busy, importVisible, discoveryVisible, removeVisible, rulesPending, statusFresh;
    public MainViewModel(bool loadStoredData = true, StoredSubscription? initialSubscription = null, ClientPreferences? initialPreferences = null)
    {
        persistPreferences = loadStoredData;
        if (!loadStoredData) { saved = initialSubscription; preferences = initialPreferences ?? new(); }
        if (loadStoredData)
        {
            var loaded = ReadStoredData(store);
            preferences = loaded.Preferences; saved = loaded.Subscription;
            HasPreferencesFault = loaded.PreferencesFailed;
            if (loaded.PreferencesFailed || loaded.SubscriptionFailed) messageKey = "FaultStorage";
        }
        Text.Catalog.SetLanguage(preferences.Language);
        ThemeManager.Apply(Theme);
        var restored = ApplicationGroups.Restore(preferences.Applications ?? []);
        foreach (var group in restored.GroupBy(ApplicationGroups.GroupKey, StringComparer.CurrentCultureIgnoreCase)) Attach(group);
        Profiles = new(saved?.Snapshot.Profiles ?? []);
        selectedProfile = Profiles.FirstOrDefault(x => x.Id == preferences.SelectedProfileId)
            ?? Profiles.FirstOrDefault(x => x.Kind == "hysteria2") ?? Profiles.FirstOrDefault();
        NavigateCommand = new RelayCommand<string>(value => { Page = value ?? "connection"; ClearMessage(); });
        OpenImportCommand = new RelayCommand(OpenImport, () => CanEditImport);
        CancelOverlayCommand = new RelayCommand(CloseOverlay);
        ImportCommand = new AsyncRelayCommand(ImportAsync, () => !IsBusy);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => saved != null && CanEditImport);
        ToggleConnectionCommand = new AsyncRelayCommand(ToggleAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
        ReconnectCommand = new AsyncRelayCommand(() => ChangeTunnelAsync("reconnect"), () => CanReconnect);
        AddExecutableCommand = new RelayCommand(AddExecutable);
        DiscoverCommand = new RelayCommand(() => _ = DiscoverApplicationsAsync(), () => !Discovering);
        AddDiscoveredCommand = new AsyncRelayCommand<AppRule>(AddDiscoveredAsync);
        AddLibraryCommand = new AsyncRelayCommand<LibraryEntry>(AddLibraryAsync);
        ShowMoreApplicationsCommand = new RelayCommand(ShowMoreApplications);
        RemoveAppCommand = new RelayCommand<AppItemViewModel>(RemoveApp);
        OpenAccountCommand = new RelayCommand(() => OpenLink("https://slxvpn.com/account"));
        OpenSupportCommand = new RelayCommand(() => OpenLink("https://t.me/slxvpn?direct"));
        OpenSourceCommand = new RelayCommand(() => OpenLink("https://github.com/Sooliks/slx-windows"));
        OpenWebsiteCommand = new RelayCommand(() => OpenLink("https://slxvpn.com"));
        AskRemoveCommand = new RelayCommand(() => { CancelStartupConnection(); RemoveBlocked = false; RemoveVisible = true; }, () => saved != null && CanEditImport);
        ConfirmRemoveCommand = new AsyncRelayCommand(RemoveSubscriptionAsync);
        InitializeUpdates();
        InitializeDiagnostics(); InitializeSupport();
        Discovered.CollectionChanged += (_,_)=>{if(!changingDiscovery)RefreshDiscoveryProperties();};
        RefreshDiscoveryProperties();
        RefreshApplicationComposition();
        Text.Catalog.PropertyChanged += LanguageChanged;
    }
    public ObservableCollection<AppItemViewModel> Applications { get; } = [];
    public ObservableCollection<VpnProfile> Profiles { get; }
    public ObservableCollection<AppRule> Discovered { get; } = [];
    public IEnumerable<AppItemViewModel> FilteredApplications => Applications.Where(x =>
        x.ToRules().Any(rule => ApplicationLabels.Matches(rule, Search)));
    public IEnumerable<AppItemViewModel> SelectedApplications => Applications;
    public bool HasApplications => Applications.Count > 0;
    public bool HasSelectedApplications => Applications.Any(x => x.Enabled);
    public bool HasSearchResults => FilteredApplications.Any();
    public bool HasDiscovered => Discovered.Count > 0;
    public string Page { get => page; set { if (SetProperty(ref page, value) && persistPreferences) { if (value == "applications") _ = RefreshLibraryIfNeededAsync(); if (value == "help") _ = CheckToolsAsync(false); } } }
    public string Search { get => search; set { if (SetProperty(ref search, value)) { OnPropertyChanged(nameof(FilteredApplications)); OnPropertyChanged(nameof(HasSearchResults)); } } }
    public string ImportLink { get => importLink; set { if (SetProperty(ref importLink, value)) { OnPropertyChanged(nameof(ImportFootnoteText)); if (ImportVisible && ShowMessage && !IsBusy) ClearMessage(); } } }
    public bool ImportVisible { get => importVisible; set { if (SetProperty(ref importVisible, value)) OnPropertyChanged(nameof(IsOverlayVisible)); } }
    public bool DiscoveryVisible { get => discoveryVisible; set { if (SetProperty(ref discoveryVisible, value)) OnPropertyChanged(nameof(IsOverlayVisible)); } }
    public bool RemoveVisible { get => removeVisible; set { if (SetProperty(ref removeVisible, value)) OnPropertyChanged(nameof(IsOverlayVisible)); } }
    public bool IsOverlayVisible => ImportVisible || DiscoveryVisible || RemoveVisible;
    public bool IsBusy { get => busy; private set { if (SetProperty(ref busy, value)) NotifyState(); } }
    public bool RulesPending { get => rulesPending; private set { if (SetProperty(ref rulesPending, value)) NotifyActivity(); } }
    public bool HasSubscription => saved != null;
    public bool NoSubscription => !HasSubscription;
    public bool ShowMessage => messageKey.Length > 0;
    public string Message => Text.Catalog[messageKey];
    public string SubscriptionTitle => saved?.Snapshot.Title ?? Text.Catalog["Subscription"];
    public string SubscriptionUpdated => saved?.Snapshot.FetchedAt.ToLocalTime().ToString("g") ?? "—";
    public string SubscriptionExpiry => saved?.Snapshot.ExpiresAt?.ToLocalTime().ToString("d") ?? Text.Catalog["ExpiryUnknown"];
    public bool IsConnected => statusFresh && status is { Phase: TunnelPhase.Connected, ProbePassed: true }
        && !AwaitingTransition && !OldProbe;
    public bool IsTunnelActive => status?.ProtectionActive == true || status?.Phase is TunnelPhase.Connected or TunnelPhase.Connecting or TunnelPhase.Reconnecting or TunnelPhase.Stopping or TunnelPhase.Checking;
    // A lost connect reply may leave protection installed even when the last snapshot was Disconnected.
    // Offer idempotent explicit off without turning an unknown observation into a claimed active tunnel.
    private bool ShouldRequestDisconnect => IsTunnelActive || operation is not null || !statusFresh && lastServiceCode is not null;
    public bool ShowConnectionAction => HasSubscription || ShouldRequestDisconnect;
    public bool ShowImportAction => !ShowConnectionAction;
    public bool ShowReconnect => !UpdateInProgress && !HasUpdateMaintenance && !HasServiceVersionMismatch && statusFresh && HasSubscription && IsTunnelActive && (!IsBusy || UpdatingApps);
    public bool CanReconnect => ShowReconnect && !IsBusy;
    public bool CanEditRouting => !UpdateInProgress && !HasUpdateMaintenance && !HasServiceVersionMismatch && (!IsBusy || UpdatingApps);
    private bool IsStartupCleanupWait => statusFresh && status is { Phase: TunnelPhase.Faulted, ProtectionActive: false, Code: "SERVICE_STARTUP_CLEANUP_PENDING" };
    public bool CanConnect => pendingControlAction != "disconnect" && !UpdateInProgress && !IsStartupCleanupWait && (ShouldRequestDisconnect || !HasUpdateMaintenance && !HasServiceVersionMismatch && !IsBusy && HasSubscription && statusFresh);
    public string ConnectionAction => Text.Catalog[ShouldRequestDisconnect ? "Disconnect" : "Connect"];
    public string StatusText => Text.Catalog[IsStartupCleanupWait ? "StatusPreparing" : !statusFresh ? ServiceStateCopy.IsTrafficFault(lastServiceCode) ? "StatusOperationUnconfirmed" : lastServiceCode == null ? PendingCaption : status == null ? "StatusUnavailable" : "StatusStale" : AwaitingTransition ? PendingCaption : status?.Phase switch
    {
        TunnelPhase.Connected when IsConnected => "Connected", TunnelPhase.Connected when OldProbe => "OldProbe", TunnelPhase.Connected => "ConnectionCheckPending", TunnelPhase.Connecting => "Connecting",
        TunnelPhase.Reconnecting => "Reconnecting", TunnelPhase.Checking => "CheckingConnection", TunnelPhase.Stopping => "Stopping",
        TunnelPhase.Faulted => "ConnectionFailed", _ => "NotConnected"
    }];
    public string? LastServiceCode => lastServiceCode ?? (statusFresh && status?.Code != null ? ServiceStateCopy.SafeCode(status.Code)
        : HasServiceVersionMismatch ? "UPDATE_SERVICE_VERSION" : RetainedConnectionFailure);
    public bool HasServiceCode => LastServiceCode != null;
    public string ServiceCodeLabel => LastServiceCode == null ? "" : $"{Text.Catalog["ErrorCode"]}: {LastServiceCode}";
    public string StatusDetail => Text.Catalog[!statusFresh || IsStartupCleanupWait || ServiceStateCopy.IsTrafficFault(LastServiceCode)
        || (status?.Phase is TunnelPhase.Disconnected or TunnelPhase.Faulted) && LastServiceCode != null
        ? ServiceStateCopy.DetailKey(LastServiceCode) : AwaitingTransition ? "WaitingForCommand"
        : OldProbe ? status?.ProtectionActive == true ? "OldProbeProtected" : "OldProbeUnconfirmed"
        : (status?.Phase is TunnelPhase.Checking or TunnelPhase.Connected) && !IsConnected
            ? status.ProtectionActive ? "CheckingConnectionProtected" : "CheckingConnectionUnconfirmed"
            : IsConnected ? status?.ProtectionActive != true ? "LiveUnprotected"
                : status.Mode == RoutingMode.WholeComputer ? "LiveWhole" : "LiveSafe"
            : status?.ProtectionActive == true ? "TrafficProtected" : StatusTone == "off"
                ? HasSubscription ? "LiveReady" : "LiveFirst" : "NoMetrics"];
    public string? StatusHelp => IsConnected && status?.ProtectionActive == true ? Text.Catalog["TrafficProtected"] : null;
    public string VersionLabel => "SLX VPN · " + (System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false).OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion.Split('+')[0] ?? "alpha");
    public RelayCommand<string> NavigateCommand { get; }
    public RelayCommand OpenImportCommand { get; }
    public RelayCommand CancelOverlayCommand { get; }
    public AsyncRelayCommand ImportCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand ToggleConnectionCommand { get; }
    public AsyncRelayCommand ReconnectCommand { get; }
    public RelayCommand AddExecutableCommand { get; }
    public RelayCommand DiscoverCommand { get; }
    public AsyncRelayCommand<AppRule> AddDiscoveredCommand { get; }
    public AsyncRelayCommand<LibraryEntry> AddLibraryCommand { get; }
    public RelayCommand ShowMoreApplicationsCommand { get; }
    public RelayCommand<AppItemViewModel> RemoveAppCommand { get; }
    public RelayCommand OpenAccountCommand { get; }
    public RelayCommand OpenSupportCommand { get; }
    public RelayCommand OpenSourceCommand { get; }
    public RelayCommand OpenWebsiteCommand { get; }
    public RelayCommand AskRemoveCommand { get; }
    public AsyncRelayCommand ConfirmRemoveCommand { get; }
    private void LanguageChanged(object? sender, PropertyChangedEventArgs e) {foreach(var entry in libraryEntries.Values)entry.RefreshLanguage();RefreshApplicationComposition();OnPropertyChanged("");}
    private void ClearMessage() { messageKey = ""; OnPropertyChanged(nameof(Message)); OnPropertyChanged(nameof(ShowMessage)); }
    private void Notice(string key) { messageKey = key; OnPropertyChanged(nameof(Message)); OnPropertyChanged(nameof(ShowMessage)); ScheduleNoticeDismiss(key); }
    private void NotifyState()
    {
        foreach (var name in new[] { nameof(ShowCardHelp), nameof(ShowHelpBelow), nameof(StatusTone), nameof(HasConnectionFacts), nameof(HasActiveProtocol), nameof(ConnectionDuration), nameof(ActiveProtocol), nameof(LastConnectionCheck), nameof(IsConnected), nameof(CanEditRouting), nameof(CanConnect), nameof(CanReconnect), nameof(ConnectionAction), nameof(ShowConnectionAction), nameof(ShowImportAction), nameof(StatusText), nameof(StatusHelp), nameof(StatusDetail), nameof(LastServiceCode), nameof(HasServiceCode), nameof(ServiceCodeLabel), nameof(HasSubscription), nameof(NoSubscription), nameof(ShowQuickStart) }) OnPropertyChanged(name);
        OnPropertyChanged(nameof(ShowHealthSummary)); OnPropertyChanged(nameof(FailedChecks));
        OnPropertyChanged(nameof(RecoveryAttempts)); OnPropertyChanged(nameof(LastRecoveryTime));
        OnPropertyChanged(nameof(IsLastActiveApp)); ObserveSupportState(); NotifyActivity();
        OnPropertyChanged(nameof(CanEditImport)); OnPropertyChanged(nameof(IsImporting)); OnPropertyChanged(nameof(IsRefreshingNow)); OnPropertyChanged(nameof(SubscriptionRefreshHint));
        OpenImportCommand?.NotifyCanExecuteChanged();
        ImportCommand?.NotifyCanExecuteChanged(); RefreshCommand?.NotifyCanExecuteChanged();
        ReconnectCommand?.NotifyCanExecuteChanged(); AskRemoveCommand?.NotifyCanExecuteChanged();
        Updates?.RefreshInstallAvailability();
    }
}
