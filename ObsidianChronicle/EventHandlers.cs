using System;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Map;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Server;
using Exiled.Events.EventArgs.Warhead;
using PlayerRoles;
using PlayerStatsSystem;

namespace ObsidianChronicle;

public sealed class EventHandlers
{
    private readonly Plugin _plugin;

    public EventHandlers(Plugin plugin) => _plugin = plugin;

    private Config Config => _plugin.Config;

    public void OnWaitingForPlayers() =>
        _plugin.Tracker.StartNewRound(DateTime.Now, Config.MaxTimelineEntries, Config.AnonymizeUserIds);

    public void OnRoundStarted()
    {
        _plugin.Tracker.StartNewRound(DateTime.Now, Config.MaxTimelineEntries, Config.AnonymizeUserIds);
        foreach (Player p in Player.List)
        {
            if (p != null && !string.IsNullOrWhiteSpace(p.UserId))
                _plugin.Tracker.RegisterParticipant(p.UserId, p.Nickname, p.Role.Type);
        }
    }

    public void OnVerified(VerifiedEventArgs ev)
    {
        if (ev.Player == null || string.IsNullOrWhiteSpace(ev.Player.UserId))
            return;

        _plugin.Tracker.RegisterParticipant(ev.Player.UserId, ev.Player.Nickname, ev.Player.Role.Type);
    }

    public void OnChangingRole(ChangingRoleEventArgs ev)
    {
        if (!ev.IsAllowed || ev.Player == null || string.IsNullOrWhiteSpace(ev.Player.UserId))
            return;

        _plugin.Tracker.RegisterParticipant(ev.Player.UserId, ev.Player.Nickname, ev.NewRole);
    }

    public void OnHurt(HurtEventArgs ev)
    {
        if (ev.Attacker == null || ev.Player == null || ev.Attacker == ev.Player)
            return;

        _plugin.Tracker.RecordDamage(
            ev.Attacker.UserId,
            ev.Attacker.Nickname,
            ev.Player.IsScp,
            ev.Amount);
    }

    public void OnDied(DiedEventArgs ev)
    {
        if (ev.Player == null)
            return;

        _plugin.Tracker.RecordDeath(
            ev.Player.UserId,
            ev.Player.Nickname,
            ev.TargetOldRole,
            ev.Attacker?.UserId,
            ev.Attacker?.Nickname,
            ev.Attacker != null ? ev.Attacker.Role.Type : RoleTypeId.None,
            ExtractCause(ev.DamageHandler?.Base),
            DateTime.Now);
    }

    public void OnEscaped(EscapedEventArgs ev)
    {
        if (ev.Player == null)
            return;

        _plugin.Tracker.RecordEscape(
            ev.Player.UserId,
            ev.Player.Nickname,
            ev.OldRole,
            ev.Player.Role.Type,
            DateTime.Now);
    }

    public void OnActivatingGenerator(ActivatingGeneratorEventArgs ev)
    {
        if (ev.IsAllowed)
            _plugin.Tracker.RecordGeneratorActivated(ev.Player?.UserId, ev.Player?.Nickname, DateTime.Now);
    }

    public void OnRespawnedTeam(RespawnedTeamEventArgs ev)
    {
        if (ev.Wave == null)
            return;

        int count = 0;
        if (ev.Players != null)
        {
            foreach (Player _ in ev.Players)
                count++;
        }

        _plugin.Tracker.RecordWave(ev.Wave.TargetFaction, count, DateTime.Now);
    }

    public void OnWarheadStarting(StartingEventArgs ev)
    {
        if (!ev.IsAllowed)
            return;

        string who = ev.Player != null ? $"started by `{ev.Player.Nickname}`." : "started automatically.";
        _plugin.Tracker.RecordWarheadEvent(who, false, DateTime.Now);
    }

    public void OnWarheadStopping(StoppingEventArgs ev)
    {
        if (!ev.IsAllowed)
            return;

        string who = ev.Player != null ? $"stopped by `{ev.Player.Nickname}`." : "stopped.";
        _plugin.Tracker.RecordWarheadEvent(who, false, DateTime.Now);
    }

    public void OnWarheadDetonated() =>
        _plugin.Tracker.RecordWarheadEvent("detonated.", true, DateTime.Now);

    public void OnDecontaminating(DecontaminatingEventArgs ev)
    {
        if (ev.IsAllowed)
            _plugin.Tracker.RecordDecontamination(DateTime.Now);
    }

    public void OnBanned(BannedEventArgs ev)
    {
        string actor = ev.Player?.Nickname ?? "Console";
        string target = ev.Target?.Nickname ?? ev.Details?.OriginalName ?? "Unknown";
        string reason = ev.Details?.Reason ?? "No reason";

        _plugin.Exporter.EnqueueModerationEntry(
            DateTime.Now,
            "BAN",
            actor,
            $"Banned `{target}` — Reason: {reason}",
            Config.ServerName,
            Config.ModerationWebhookUrl,
            Config.AutoGitSync,
            Config.GitPushTarget,
            ex => Log.Error($"Failed to write ban log: {ex}"),
            warn => Log.Warn(warn));
    }

    public void OnKicked(KickedEventArgs ev)
    {
        string target = ev.Player?.Nickname ?? "Unknown";

        _plugin.Exporter.EnqueueModerationEntry(
            DateTime.Now,
            "KICK",
            "Staff",
            $"Kicked `{target}` — Reason: {ev.Reason}",
            Config.ServerName,
            Config.ModerationWebhookUrl,
            Config.AutoGitSync,
            Config.GitPushTarget,
            ex => Log.Error($"Failed to write kick log: {ex}"),
            warn => Log.Warn(warn));
    }

    public void OnRoundEnded(RoundEndedEventArgs ev)
    {
        if (_plugin.Tracker.HasExportedCurrentRound)
            return;

        DateTime endedAt = DateTime.Now;
        RoundSnapshot snapshot = _plugin.Tracker.BuildSnapshot(
            Config.ServerName,
            ev.LeadingTeam.ToString(),
            endedAt,
            markExported: false);

        if (snapshot.DurationSeconds < Config.MinimumRoundSecondsToExport)
        {
            Log.Debug($"Skipping auto-export ({snapshot.DurationSeconds}s < {Config.MinimumRoundSecondsToExport}s).");
            return;
        }

        snapshot = _plugin.Tracker.BuildSnapshot(
            Config.ServerName,
            ev.LeadingTeam.ToString(),
            endedAt,
            markExported: true);

        _plugin.Exporter.EnqueueRoundExport(
            snapshot,
            _plugin.CreateExportOptions(),
            path => Log.Info($"Exported round note: {path}"),
            ex => Log.Error($"Failed to export round: {ex}"),
            warn => Log.Warn(warn));
    }

    private static string ExtractCause(DamageHandlerBase handler) => handler switch
    {
        null => "Unknown",
        FirearmDamageHandler firearm => firearm.WeaponType.ToString(),
        _ => !string.IsNullOrWhiteSpace(handler.ServerLogsText) ? handler.ServerLogsText : handler.GetType().Name
    };
}
