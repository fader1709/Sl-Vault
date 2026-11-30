using System;
using System.IO;
using Exiled.API.Features;
using MapHandler = Exiled.Events.Handlers.Map;
using PlayerHandler = Exiled.Events.Handlers.Player;
using ServerHandler = Exiled.Events.Handlers.Server;
using WarheadHandler = Exiled.Events.Handlers.Warhead;

namespace ObsidianChronicle;

public sealed class Plugin : Plugin<Config>
{
    public static Plugin Instance { get; private set; }

    public override string Name => "ObsidianChronicle";
    public override string Prefix => "obsidian_chronicle";
    public override string Author => "fade";
    public override Version Version { get; } = typeof(Plugin).Assembly.GetName().Version;
    public override Version RequiredExiledVersion => new(9, 0, 0);

    public string ResolvedVaultPath { get; private set; }
    public RoundTracker Tracker { get; private set; }
    public VaultExporter Exporter { get; private set; }
    public EventHandlers Handlers { get; private set; }

    public override void OnEnabled()
    {
        Instance = this;

        ResolvedVaultPath = string.IsNullOrWhiteSpace(Config.VaultPath)
            ? Path.Combine(Paths.Configs, "ObsidianChronicleVault")
            : Config.VaultPath.Trim();

        Tracker = new RoundTracker();
        Tracker.StartNewRound(DateTime.Now, Config.MaxTimelineEntries, Config.AnonymizeUserIds);

        Exporter = new VaultExporter(ResolvedVaultPath);
        Exporter.Initialize(Config.AutoScaffoldVault);

        Handlers = new EventHandlers(this);

        ServerHandler.WaitingForPlayers += Handlers.OnWaitingForPlayers;
        ServerHandler.RoundStarted += Handlers.OnRoundStarted;
        ServerHandler.RoundEnded += Handlers.OnRoundEnded;

        PlayerHandler.Verified += Handlers.OnVerified;
        PlayerHandler.ChangingRole += Handlers.OnChangingRole;
        MapHandler.Decontaminating += Handlers.OnDecontaminating;

        if (Config.TrackWaves)
            ServerHandler.RespawnedTeam += Handlers.OnRespawnedTeam;

        if (Config.TrackDamage)
            PlayerHandler.Hurt += Handlers.OnHurt;

        if (Config.TrackKills)
            PlayerHandler.Died += Handlers.OnDied;

        if (Config.TrackEscapes)
            PlayerHandler.Escaped += Handlers.OnEscaped;

        if (Config.TrackGenerators)
            PlayerHandler.ActivatingGenerator += Handlers.OnActivatingGenerator;

        if (Config.TrackModeration)
        {
            PlayerHandler.Banned += Handlers.OnBanned;
            PlayerHandler.Kicked += Handlers.OnKicked;
        }

        if (Config.TrackWarhead)
        {
            WarheadHandler.Starting += Handlers.OnWarheadStarting;
            WarheadHandler.Stopping += Handlers.OnWarheadStopping;
            WarheadHandler.Detonated += Handlers.OnWarheadDetonated;
        }

        Log.Info($"v{Version} by {Author} enabled. Vault: {ResolvedVaultPath}");
        base.OnEnabled();
    }

    public ExportOptions CreateExportOptions() => new()
    {
        UpdatePlayerProfiles = Config.UpdatePlayerProfiles,
        UpdateServerStatus = Config.UpdateServerStatus,
        ExportLatestRoundJson = Config.ExportLatestRoundJson,
        DiscordWebhookUrl = Config.DiscordWebhookUrl,
        AutoGitSync = Config.AutoGitSync,
        GitPushTarget = Config.GitPushTarget
    };

    public override void OnDisabled()
    {
        if (Handlers != null)
        {
            ServerHandler.WaitingForPlayers -= Handlers.OnWaitingForPlayers;
            ServerHandler.RoundStarted -= Handlers.OnRoundStarted;
            ServerHandler.RoundEnded -= Handlers.OnRoundEnded;
            ServerHandler.RespawnedTeam -= Handlers.OnRespawnedTeam;

            PlayerHandler.Verified -= Handlers.OnVerified;
            PlayerHandler.ChangingRole -= Handlers.OnChangingRole;
            PlayerHandler.Hurt -= Handlers.OnHurt;
            PlayerHandler.Died -= Handlers.OnDied;
            PlayerHandler.Escaped -= Handlers.OnEscaped;
            PlayerHandler.ActivatingGenerator -= Handlers.OnActivatingGenerator;
            PlayerHandler.Banned -= Handlers.OnBanned;
            PlayerHandler.Kicked -= Handlers.OnKicked;

            MapHandler.Decontaminating -= Handlers.OnDecontaminating;

            WarheadHandler.Starting -= Handlers.OnWarheadStarting;
            WarheadHandler.Stopping -= Handlers.OnWarheadStopping;
            WarheadHandler.Detonated -= Handlers.OnWarheadDetonated;
        }

        Exporter?.Dispose();

        Handlers = null;
        Exporter = null;
        Tracker = null;
        Instance = null;

        base.OnDisabled();
    }
}
