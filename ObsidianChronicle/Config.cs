using System.ComponentModel;
using Exiled.API.Interfaces;

namespace ObsidianChronicle;

public sealed class Config : IConfig
{
    [Description("Enable or disable the plugin.")]
    public bool IsEnabled { get; set; } = true;

    [Description("Enable EXILED debug logging.")]
    public bool Debug { get; set; } = false;

    [Description("Target Obsidian vault directory. Leave empty to use EXILED/Configs/ObsidianChronicleVault.")]
    public string VaultPath { get; set; } = string.Empty;

    [Description("Server display name used in round notes and Server Status.")]
    public string ServerName { get; set; } = "SCP-SL Community Server";

    [Description("Create missing vault folders, .obsidian settings, and reference pages on startup.")]
    public bool AutoScaffoldVault { get; set; } = true;

    [Description("Track damage and SCP damage per player.")]
    public bool TrackDamage { get; set; } = true;

    [Description("Track kills, deaths, SCP kills, and cause breakdown.")]
    public bool TrackKills { get; set; } = true;

    [Description("Track Class-D and Scientist escapes.")]
    public bool TrackEscapes { get; set; } = true;

    [Description("Track MTF and Chaos Insurgency respawn waves.")]
    public bool TrackWaves { get; set; } = true;

    [Description("Track Alpha Warhead start, stop, and detonation events.")]
    public bool TrackWarhead { get; set; } = true;

    [Description("Track Heavy Containment generator activations.")]
    public bool TrackGenerators { get; set; } = true;

    [Description("Log bans and kicks to monthly moderation notes.")]
    public bool TrackModeration { get; set; } = true;

    [Description("Write and update cumulative player notes under 05-Players.")]
    public bool UpdatePlayerProfiles { get; set; } = true;

    [Description("Update Server Status.md after each export.")]
    public bool UpdateServerStatus { get; set; } = true;

    [Description("Write _data/latest_round.json after each round export for bots or web panels.")]
    public bool ExportLatestRoundJson { get; set; } = true;

    [Description("Optional Discord webhook URL for round summaries.")]
    public string DiscordWebhookUrl { get; set; } = string.Empty;

    [Description("Optional Discord webhook URL for bans, kicks, and obsidian note entries.")]
    public string ModerationWebhookUrl { get; set; } = string.Empty;

    [Description("Commit and push vault changes automatically when VaultPath is a Git repository.")]
    public bool AutoGitSync { get; set; } = false;

    [Description("Optional Git push target (e.g. 'origin main'). Leave empty to push to the configured upstream.")]
    public string GitPushTarget { get; set; } = string.Empty;

    [Description("Respect SCP:SL Do Not Track (DNT) opt-out per Northwood CSG 8.3.")]
    public bool RespectDoNotTrack { get; set; } = true;

    [Description("Hash player IDs in exported notes for public vault sharing.")]
    public bool AnonymizeUserIds { get; set; } = false;

    [Description("Maximum timeline events recorded per round.")]
    public int MaxTimelineEntries { get; set; } = 150;

    [Description("Minimum round duration in seconds before auto-exporting on round end.")]
    public int MinimumRoundSecondsToExport { get; set; } = 30;
}
