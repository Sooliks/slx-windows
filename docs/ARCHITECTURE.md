# Boundaries

Alpha.40: ActivityRing owns a WPF transform clock while its operation is visible. The window and system
motion policy stop and resume the clock. Unloading detaches all policy subscriptions. White terminal
uses the existing optional palette and a shared XAML dictionary. Help reads the service snapshot only.

Alpha.34: TransportRotation changes its selected index only after a successful HTTPS probe through
the pinned candidate and a failed recheck on the live path. AlternateTransportProbe runs a transient,
job-contained copy of the trusted core with an authenticated loopback listener. Its only allowed
outbound requests are TCP 443 to the two health origins through that candidate. TunnelFallback owns
the decision to keep the healthy local resources, repair the current core or use the verified alternate.
Local resource failures still follow the existing scoped recovery policy.

Alpha.33: EstablishedProbe owns one pooled HTTPS connection at a time through the VPN core's existing
authenticated local probe inbound. HealthConfirmation confirms reuse on both sides of the fresh-connection
retry and treats a reopened socket as fresh. TunnelUpstreamHold owns the recovery decision: existing-only
traffic keeps the service in Checking while the core, front, adapter and owned IPv4 routes are ready.
UpstreamStallHold gives these checks a 45-second monotonic budget, with a 5-second delay between retries.
A fresh success clears the hold. Loss of the established stream or expiry resumes the normal recovery path.
Core stop and explicit disconnect discard the pooled stream. Only a successful fresh check updates LastHealthyAt.

Alpha.32: Windows LibraryApplicationOrder also owns the first-run suggestion rank (Discord, Telegram, browsers)
and the game/launcher test; both are presentation only and never create a routing match. Desktop
MainViewModel.QuickStart owns the Quick start card state, its single bounded discovery request and the clipboard
offer. Suggestions reuse AddLibraryCommand, so path validation, exact-file identity, the 128-rule limit and live
update-applications stay with their existing owners. The clipboard is read only inside an explicit import action
and only a value accepted by SubscriptionClient.ValidateUrl is kept; non-persistent models read it only through
a test override. No Core/Service/IPC/storage change.

Alpha.31: ClaudeApplicationGroup recognizes both the flat embedded Code executable and a single 12-hex build
directory below its version. Both layouts share the existing exact-path validation, Code path limit and live watcher.

Alpha.30: ClaudeApplicationGroup owns exact current-user Anthropic locations, stable selection migration and
bounded existing-file discovery. ApplicationGroups integrates it with the existing package/version resolvers.
MainViewModel.LivePaths uses confirmed status polls plus Claude file notifications, rejects a stale snapshot after
an intervening routing edit, and submits only changed paths through the normal live application transaction.
The UI/tray is the discovery owner; the service independently validates the resulting exact paths and applies
the protected revision. This introduces no wildcard, recursive process routing, new IPC operation, or service privilege.

Alpha.29: StartupReadiness returns after a successful strict origin and drains the cancelled peer; caller cancellation
still wins. Per-origin and recovery budgets are unchanged. PhysicalEgress uses read-only Windows route/interface
APIs, excluding the exact owned TUN GUID. TunnelPhysicalPath owns detection of missing/changed bindings, records
observation time, preserves the front on physical loss and requests a protected full rebuild on confirmed change.
The separate local-control observation uses authenticated RoutingService/ListRule; two failures require full recovery.
Every core retry checks this local control, including repeated remote failures. It is not a direct-egress packet test.

TransportExecution snapshots what was actually started rather than relabelling an old attempt after rotation. The
immutable lifecycle attempt keeps its own transport; current, last failed and next remain separate. LastHealthyAt
is updated by successful VPN checks, not by DNS or status reads. Optional active-only fields are omitted while off;
strict old updater replies and settings remain compatible. ApplicationLabels changes presentation/search only;
existing exact-file validation/expansion still owns actual routing. Group overlap is desired selection, not applied
revision. A read-only display expansion cannot authorize a connection plan.

Alpha.28: recovery has an explicit scope and full-rebuild reason. Isolated VPN-core start/exit/containment/stop
errors retain an otherwise healthy shared TUN; they no longer make the local link suspect by error-code inference.
The scope is selected before core verification/start work. Full recovery is reserved for missing/unready front,
adapter or local link state and for independently recorded route/protection-baseline failures. Native application
protection recovery must not be satisfied by restarting only the VPN core. Core-only success observes ordinary
route ownership before Connected, with cancellation respected throughout. Existing per-attempt budgets and transport
rotation remain authoritative; keeping TUN alive never converts failed VPN readiness into a healthy status.
Core-only recovery also preserves an unacknowledged pending application's unknown routing revision and
ROUTING_UPDATE_UNCONFIRMED; it cannot claim that restarting the core confirmed front routing mutations.

Service lifecycle observations retain at most 16 events with explicit origin/scope/reason/outcome and process-start
generations. Core owns the typed contract; Service records transitions; Desktop formats bounded safe values. The
period and sequence distinguish accumulated history from the last connection. No credentials, addresses, paths,
PIDs or raw exception messages enter the record. Request origin does not identify a human actor. Optional Lifecycle,
like Attempt, is active-only and omitted from off-state JSON for strict older staged-updater compatibility. New
UI/service install together; no new mutation action, persistent store or network privilege is introduced.

The shared TUN is still in the path of unselected direct traffic. A genuine front/adapter failure and the necessary
full rebuild can interrupt it. These changes correct recovery escalation and evidence gaps, not every possible
network outage. The friend's exact 6 November trigger remains unconfirmed without a lifecycle/packet trace.

Alpha.27: two Xray processes. The long-lived TUN process keeps the adapter, split routes, DNS, probe/API inbound and
per-application rules; its `vpn` outbound is an authenticated loopback VLESS link (UDP carried inside TCP) to a separate VPN core that has
no TUN, routes or DNS. The TUN process routes the core's own traffic direct by executable path and by every pinned
transport endpoint. The intended ordinary recovery replaces only the core; alpha.28 corrects exceptional paths
that previously escalated isolated core errors to shared-TUN replacement. Loss of the TUN process, adapter or routes
still rebuilds both. TransportRotation switches to another
transport of the same server/location after two consecutive failed cycles; alternates come only from the user's
subscription with the same endpoint host or transport-free location name. New IPC members are omitted when null.

Alpha.26: TrafficProtectionPolicy supplies the mode-scoped rule construction consumed by the existing atomic WFP
transaction. Only whole-PC receives global port53/all-IP denies; selected mode retains exact enabled AppID denies.
XrayRouting separates VPN-only probe inbound from shared resolver: selected direct, whole-PC VPN, same HTTPS peers.
This intentionally changes selected shared-DNS privacy/availability, not system DNS settings or app identity rules.
Selected remote-health failure can retain the owned healthy core/TUN/routes for90 monotonic seconds, Checking/false,
with five-second retry gaps; healthy confirmation preserves ConnectedAt, resource failure bypasses grace. No new IPC
fields/enums are added: the alpha.25 staged updater must read the new service's reply with its strict decoder.

Alpha.25: IntegratedUpdateClient verifies and stages a separately published unprivileged WPF Updater using the
protected installed manifest. GUID/PID/start-time ready plus committed handoff precede original UI shutdown. Typed
DPAPI job/result state never supplies executable commands. Fixed native Inno arguments perform silent/no-reboot
installation with an open verified package/MOTW handle through UAC and exit. Service-owned prepare/claim/release
maintenance atomically excludes tunnel start across replacement; installed admin-only --claim-update CLI runs before
Stop. Claimed expiry stays blocked; corrupt storage leaves status/off available and rejects starts. Fresh same-version
service/off evidence, matching native versions and release precede success. Consume results before one same-plan
connect-if-idle resume. Separate auto-install opt-in/countdown cannot disconnect active VPN. See UPDATES.md.

Alpha.24: Windows LibraryApplicationOrder owns presentation priority: browsers, Telegram, Discord, games/launchers,
then other applications. Exact executable metadata, bounded known catalogue categories and known game directories
classify cards only; they never create a routing match. Discovered/cached local cards precede catalogue recommendations.
Ordinal name/path tie-breaks keep equivalent results stable across source completion order and RU/EN switches. Running,
installed and shortcut results are ranked before their 300-path cap; DiscoveryScanner applies the same bounded order
before source publication, and Desktop applies it before its merged cap and twelve-card pagination. Progressive/cache
refresh reuses card instances and preserves explicit selection. Search, icons and discovery do not change live rules.

RecoveredApplicationPlan prepares a complete proposed selected-app plan before TunnelEngine adopts it. Windows
VersionedApplicationPaths.RefreshProtected reads recognized Discord/Roblox version siblings through held local
directory/executable handles without following reparse points, bounds candidates and preserves explicit disabled
siblings. ExactApplicationPlan then canonicalizes/validates the complete proposal. Cancellation or preparation failure
cannot partially replace the current/pinned application lists. Restore and recovery use one prepared list for WFP,
Xray, revision and durable intent; whole-PC mode does not gain selected-file dependencies. No generic name rule,
remote lookup, forced process termination or discovery-driven live update is introduced.

ApplicationUpdateTransaction marks ProtectionRecoveryRequired after any failed native application-filter stage:
initial union, rollback to Before after desired-intent save failure, final After, or final Before after the core's old
revision is confirmed. That flag invalidates the incremental baseline and stops further delta reconciliation/replay.
TunnelEngine clears the pending update, withdraws confirmed connection success and schedules full protected recovery.
Before remains authoritative when replacement was never attempted or the old core revision was confirmed; After is
the recovery intent after an attempted unknown/applied replacement. A lost core acknowledgement alone retains the
existing union and revision-read reconciliation; it does not force this native-baseline recovery path. Ordinary
application edits with a valid baseline continue to preserve the running core/TUN and unaffected sessions.

UserSettingsStore validates bounded preference structure and decrypted subscription snapshots with existing typed
contracts before Desktop consumes them, without checking installed files, resolving addresses or making requests.
A failed preference read latches writes off for that store instance; original bytes are preserved until the owner
restores the file/access and restarts. Desktop reads preferences and subscription independently, keeps a persistent
session-only Settings warning, and skips startup-registration reconciliation while preferences are unreadable.
An invalid cached subscription does not reset a valid InstallationId; explicit replacement can preserve that identity.
No reset, automatic repair or stored-data migration is introduced. Startup refresh labels retained cached profiles
after its own timeout or an active/busy replacement skip; explicit cancellation is distinct from a failed refresh.

Desktop separates subscription HTTP activity from a pending tunnel command: a refresh cannot relabel confirmed Off
as Disconnect or issue an off request merely because IsBusy is true. Explicit off during an active/uncertain tunnel
can supersede and cancel subscription HTTP, and generation fencing rejects its late result. Update-install admission
captures mutation generation and observation revision; its delayed read/error cannot replace a newer observation.
Only a current confirmed unprotected Off status grants the mutation lease; deadlines and cancellation remain bounded.
These contracts introduce no dependency, IPC, server or database change and do not prove installed packet continuity,
the friend's connection outcome, every destination, physical DNS behaviour or CS2 acceptance.

Alpha.23: Core XraySystemRoutes owns the four split-default prefixes and the existing two DNS host routes. Windows
TunnelRouteLookup shares unrestricted GetBestRoute2/GUID observation between TunnelDnsRoute and TunnelDataRoute;
it neither binds a probe socket nor edits routes. PublicIpv6Source limits the extra IPv6 read to a usable preferred
public source on an up interface. Service TrafficRouteProbe owns six-snapshot/three-second launch settling and typed
failure; TunnelHealth rechecks representative ordinary routes before retaining connection success. Owned Xray still
creates/removes routes, and initial rollback/established protection rules remain authoritative. Optional TrafficRoutes
is additive to IPC v2 and contains only bounded enums/numbers/time. DNS, proxy and traffic-route evidence are distinct.

Desktop MainViewModel.Status owns one concurrent bounded status read, last accepted read time and pending-action
diagnostics. Mutation generation plus observationRevision fence obsolete read success/failure without wall-clock
ordering or unknown mutation replay. All accepted status paths share AcceptStatus, including update-install admission
and retained live-routing failures.
When a read/unknown marker advances revision during a mutation, command Success/Code remains distinct from its obsolete
snapshot. Status owner fences old polls and performs one fresh bounded read linked to the operation deadline;
failure stays unknown and a superseding off cancels reconciliation. The completed command clears its pending label
before that read; periodic reads are gated until reconciliation ends. It never replays the mutation.
Presentation UiSingleInstance owns a user/session-scoped Local mutex and one show-only AutoResetEvent; App acquires
before model creation and releases on its dispatcher at Exit. Activation waits register after the window is ready,
cancel on disposal, and never carry service commands or arbitrary payloads.

Windows DisplayIconPath owns quoted-path/index parsing. ApplicationGroups.Refresh resolves only the existing known
package family in the current user's context; Desktop refreshes recognized versioned/package rules before a new
connection plan. Missing resolutions preserve exact intent for fail-closed validation. Discovery and icon lookup do
not alter an active route set by themselves. Dependency, driver, server and database ownership is unchanged.
Windows ExactExecutablePath owns the bounded local relative-handle walk with OBJ_DONT_REPARSE and no delete
sharing; it reads attributes only and holds ancestors/file through native ID comparison. ExactApplicationPlan prepares
enabled SelectedApplications paths only, permitting case/slash changes and requiring equal original/canonical WFP
IDs. Unsupported aliases/reparses and identity mismatch fail closed. Service prepares one canonical list before
start/update/restore/recovery policy or core replacement; current/pinned plans, Xray, WFP, revision and durable intent
use that same list. Whole-PC and disabled rows do not perform native path resolution. No arbitrary name matching.

Alpha.22: Core appends Checking to TunnelPhase while retaining all prior enum values. Service distinguishes the
periodic confirmation stage from actual Reconnecting: unconfirmed health clears ProbePassed but retains the owned
core/TUN, WFP policy and connection start; successful confirmation restores Connected without relaunch. Recovery
continues through the existing Reconnecting/StopChild/Launch path. Desktop treats Checking as active but unconfirmed,
keeps explicit off available, and provides distinct RU/EN copy. Help renders existing HealthCheck observations as
bounded target/result/time/HTTP metadata only. No additional network requests, raw logs, routes, timeouts, privileges
or stored-data fields are introduced. The new phase requires upgrading service and UI together through the installer.

Alpha.21: Core's typed TUN configuration adds host routes only for its two existing DNS addresses alongside the
defaults. The pinned Xray owns their lifecycle on its TUN; no independent route mutator or foreign-interface cleanup
is introduced. Windows TunnelDnsRoute still reads the unrestricted native route and now returns bounded numeric
prefix/route-metric evidence. Service waits for that owned route with bounded samples inside the existing per-attempt
and total DNS budgets, then performs the same unbound UDP exchange and after-answer route check. Final route failure
has its own VPN_DNS_ROUTE_FAILED code; a direct physical DNS response cannot establish readiness. Existing initial
rollback, established-session protection and explicit cancellation semantics remain authoritative. Desktop maps only
whitelisted copy and numeric diagnostic fields. Optional DnsCheck fields are additive to IPC v2; UI/service update
together, with no new action, stored-data shape, dependency, WFP or driver change.

Alpha.20: Core owns the exact HTTPS-only parallel DNS resolver policy and optional bounded DnsCheck observations.
Windows TunnelDnsRoute observes ordinary GetBestRoute2/LUID/GUID selection without changing routes or binding sockets.
Service TunnelDnsProbe owns unbound UDP, the existing deadlines, before/after owned-route checks and typed outcomes;
DnsProbePacket owns bounded query/answer validation. TunnelEngine retains the last check through rollback and resets it
at the next launch. Desktop formats only enums/numbers in safe diagnostics and maps VPN_DNS_FAILED to DNS-specific
localized copy. IPC v2 gains only an optional status field; no new action, stored-data shape, WFP or driver change.

Alpha.19: Windows UpdateTransport negotiates gzip only for the fixed release catalog and bounds both transferred and
decoded bytes. Release assets retain their exact byte/length/hash policy. ReleaseUpdateClient owns one 30-second
check deadline and returns UPDATE_TIMEOUT only for its own expired budget; caller cancellation still propagates.
Desktop maps only whitelisted update fault codes to localized copy, preserving existing offers and explicit install
consent. Core release selection, service/IPC, proxy choice and source/release trust boundaries are unchanged.

Alpha.18: ControlWorker keeps a bounded four-instance pipe pool with one first-instance anchor. ControlDispatcher
owns a short observation/ownership lock and a separate mutation gate. Authorized explicit-off admission interrupts
active readiness and prevents a start from slipping between validation and off admission; receipts remain bounded,
fingerprinted and SID-scoped. Status reads do not wait for network work. TunnelWork cancels health/launch readiness
without permitting concurrent lifecycle mutation. PendingOffCleanup retries durable-off, owned child/adapter shutdown,
WFP release and DNS-cache refresh until confirmed; IsConfirmedOff alone releases a controller after background cleanup.
InitialConnectionAttempt separates a definite failure from cancellation/unknown outcome. Only confirmed previously
unprotected attempts may roll back. The original failure code survives successful rollback; cleanup failure stays visible.
Windows OutboundInterface reads GetBestRoute2 before TUN creation and passes an exact current alias into typed Xray
configuration. The helper cannot change routes and rejects the SLX deterministic TUN identity, including renames.
StartupReadiness checks both existing authenticated HTTPS origins; owned TUN and protected DNS checks remain required.
Desktop unknown state offers explicit off without inferring an active tunnel or authorizing update installation.
The recovery script is an explicit administrative operation, outside UI IPC, with fixed installation/provider scope.
No stored-plan/IPC schema, server, subscription binding, driver or dependency version change.

Alpha.15: Desktop/Presentation owns Motion (one-shot attached animations and the motion policy), Chrome
(per-style hover fills), ScrollMemory (in-memory page offsets per view model) and the route-scene AmbientBackdrop.
MotionLifetime owns active clocks and their temporary lifecycle/policy subscriptions; completion and cancellation
remove clocks and handlers. ThemeManager adds/removes one owned system-color layer on High Contrast changes and
unsubscribes on application exit. Themes own all tokens; views never branch on the theme.
No Core/Windows/Service, IPC or stored-data format change.

Alpha.14: app edits use typed update-applications, distinct from explicit reconnect. Service compares the current
effective route set after full validation; metadata-only changes touch neither WFP nor core. ApplicationUpdateTransaction
owns union protection → durable desired intent → one Xray replacement → final app-only WFP delta. Response loss is
reconciled by reading a route revision; no blind mutation retry or global-restart fallback. Pending durable desired state
feeds normal recovery after a genuine health failure. A failed final native transaction invalidates the delta baseline;
the union stays protected until ordinary recovery or an explicit reconnect, rather than claiming applied success.
XrayRouteControl reaches the internal commander through authenticated HTTP CONNECT on the existing probe. API config
has no listen endpoint and exposes only RoutingService. Shared typed XrayRouteRule generates both JSON and pinned
protobuf. The optional ApplicationRevision on IPC v2 is confirmed only after routing/protection agree. Desktop matches
the final submitted revision and local intent generation; generic Connected cannot clear uncertain application state.

Alpha.12 application library: UserSettingsStore owns a separate bounded DPAPI discovery cache; DiscoveryScanner owns
independent source work with three workers and progressive batches. Desktop retains saved/partial results without
claiming freshness, reuses recent successful scans and validates explicit additions off UI. Scanning never mutates
selected routes. Shared asynchronous frozen icons use two workers and stable card instances. See APPLICATION_LIBRARY.md.

Alpha.11 resume: RestoredTunnelPlan prepares/validates bounded exact application siblings from existing encrypted intent;
it changes no endpoint, SID, storage or network policy. TunnelEngine uses one repaired list for WFP and core launch and
persists changed intent after committed protection. Desktop startup coordinates one connect-if-idle intent only for
configured --tray login. Dispatcher checks idle under its mutation gate and records active-state no-ops against replay.
Successfully loaded empty startup intent can retry only owned off-cleanup with pacing. Its distinct pending code keeps
the UI waiting without a connection request; only successful removal publishes Disconnected. Unreadable intent does
not arm cleanup, and explicit Stop cancels that startup retry even if it fails. New protection supersedes pending cleanup.
Desktop owns presentation and localization; Core owns typed contracts, subscription parsing and pure configuration.
Windows owns protected user storage, discovery and pipe transport. Service owns privileged core/network lifecycle.
Desktop cannot select a binary, command, shell, arbitrary core config, system file or service account.
The service validates plans and caller SID and serializes mutations. Server entitlement and HWID remain authoritative.
A second Windows user must not read/control another user's profile. Machine-wide TUN has explicit multi-session limitations.
SLX does not change production servers or publish private web repository content.
Credentials go through authenticated local IPC to memory-only Xray stdin. No plaintext config or raw core logs.
Xray and driver must have pinned provenance. Authenticated localhost proxy is only an internal readiness probe.
Connected means owned core + tunnel readiness + real proxy probe, not process start alone.

Alpha.5: Windows owns native WFP and protected resume storage; Service owns intent/lifecycle and retry. UI expands known application groups locally into ordinary validated exact-path AppRules. Persistent policy survives host/core stop; only explicit off/uninstall releases it. See NETWORK.md.

Alpha.9: desktop initialization reconciles the stored startup preference through the Windows registration owner. Service recovery observations are independent of connection success; the optional IPC field contains only a counter, enum and timestamp. It remains available after recovery, without storing core logs or changing routing/recovery behavior.

Alpha.10: LocalProbe owns authenticated proxy requests; ProbeRequest maps bounded HTTPS results to secret-free observations. HealthConfirmation owns the periodic confirmation policy, independently testable without network mutations. TunnelEngine retains lifecycle/WFP/core ownership and publishes no fresh success during an unresolved probe. Optional HealthCheck is additive to IPC v2; it does not grant any new command or pipe access.

Alpha.11: Windows `TrafficApplicationIds` resolves the complete native identity set before `TrafficGuard` starts filter replacement. Missing or denied selected paths have actionable codes; `TrafficProtectionError` exposes only an operation enum and numeric native result. Provider-scoped enumeration includes disabled owned filters and still checks the SLX sublayer. Service restore contains expected storage/native failures so control remains available; a loaded desired-on plan retains paced recovery. Failed WFP sessions close without removing persistent policy and can be reopened on the next attempt. No foreign-filter/adapter cleanup, provider migration or new network privilege is introduced.

`VersionedApplicationPaths` owns bounded local sibling lookup for recognized Discord/Roblox executable layouts. Desktop applies refreshed exact-path rules before building the next connect/reconnect plan. Existing paths remain selected; unresolved paths remain subject to service rejection. There is no executable-name wildcard or service-side arbitrary path remapping. The dispatcher preserves receipt fingerprint checks, keeps explicit idempotent off available when the bounded receipt cache is full, and releases its owner only after confirmed successful unprotected stop. The engine clears its owner after that completed stop; uncertain outcomes retain ownership. IPC remains v2 and UI/service are upgraded together.

Core owns SemVer comparison, same-repository release/asset policy and checksum parsing. Windows ReleaseUpdateClient
owns bounded HTTPS, redirects, streamed downloads and verified reuse; IntegratedUpdateClient/Session own alpha.25
handoff and installation observation. Desktop owns consent, reminders, optional checking and separate off-only automatic
installation. Service maintenance is fixed typed GUID state, not arbitrary updater execution. UAC elevates only native
Inno. HTTPS and the authorized GitHub repository remain the trust source, without independent publisher signing.
The app/installer remain intentionally unsigned. See UPDATES.md.

Desktop graphics use native WPF geometry with theme tokens. The route scene restates saved mode/app count only,
with a bounded 650 ms redraw after a choice changes and no settled rendering timer, animated connection claim or
fabricated traffic graph. High contrast omits the ambient drawing. The sidebar switches to an icon rail below
1080 WPF device-independent pixels while retaining tooltips and automation names; status/detail/code, application
controls and update states remain native WPF views. Olive/lime and Terminal themes preserve the SLX brand.
