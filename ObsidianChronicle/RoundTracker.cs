using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PlayerRoles;

namespace ObsidianChronicle;

public sealed class PlayerRoundStat
{
    public string UserId { get; set; }
    public string Nickname { get; set; }
    public RoleTypeId LastRole { get; set; } = RoleTypeId.None;
    public int Kills { get; set; }
    public int ScpKills { get; set; }
    public int Deaths { get; set; }
    public int Escapes { get; set; }
    public float TotalDamage { get; set; }
    public float ScpDamage { get; set; }

    public PlayerRoundStat Clone() => new()
    {
        UserId = UserId,
        Nickname = Nickname,
        LastRole = LastRole,
        Kills = Kills,
        ScpKills = ScpKills,
        Deaths = Deaths,
        Escapes = Escapes,
        TotalDamage = TotalDamage,
        ScpDamage = ScpDamage
    };
}

public sealed class CauseCount
{
    public string Cause { get; set; }
    public int Count { get; set; }
}

public sealed class RoundTimelineEntry
{
    public string Elapsed { get; set; }
    public string Description { get; set; }
}

public sealed class RoundMvpSummary
{
    public PlayerRoundStat TopDamage { get; set; }
    public PlayerRoundStat TopScpDamage { get; set; }
    public PlayerRoundStat TopKiller { get; set; }
    public string FirstEscapeeUserId { get; set; }
    public string FirstEscapeeName { get; set; }
    public RoleTypeId FirstEscapeeRole { get; set; } = RoleTypeId.None;
    public string FirstBloodKillerId { get; set; }
    public string FirstBloodKillerName { get; set; }
    public string FirstBloodVictimName { get; set; }
    public string FirstBloodCause { get; set; }
}

public sealed class RoundSnapshot
{
    public string RoundId { get; set; }
    public string ServerName { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime EndedAt { get; set; }
    public int DurationSeconds { get; set; }
    public string Winner { get; set; }
    public int TotalKills { get; set; }
    public int ScpKills { get; set; }
    public int Escapes { get; set; }
    public int GeneratorsActivated { get; set; }
    public bool WarheadDetonated { get; set; }
    public bool DecontaminationStarted { get; set; }
    public bool AnonymizeUserIds { get; set; }
    public RoundMvpSummary Mvps { get; set; } = new();
    public List<PlayerRoundStat> Players { get; set; } = new();
    public List<CauseCount> Causes { get; set; } = new();
    public List<RoundTimelineEntry> Timeline { get; set; } = new();
}

public sealed class RoundTracker
{
    private readonly Dictionary<string, PlayerRoundStat> _players = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _causes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<RoundTimelineEntry> _timeline = new();
    private readonly object _lock = new();

    private DateTime _startedAt = DateTime.Now;
    private int _maxTimelineEntries = 150;
    private bool _anonymizeUserIds;
    private string _firstEscapeeUserId;
    private string _firstEscapeeName;
    private RoleTypeId _firstEscapeeRole = RoleTypeId.None;
    private string _firstBloodKillerId;
    private string _firstBloodKillerName;
    private string _firstBloodVictimName;
    private string _firstBloodCause;
    private int _totalKills;
    private int _scpKills;
    private int _escapes;
    private int _generatorsActivated;
    private bool _warheadDetonated;
    private bool _decontaminationStarted;
    private bool _hasExportedCurrentRound;

    public int PlayerCount { get { lock (_lock) return _players.Count; } }
    public int TotalKills { get { lock (_lock) return _totalKills; } }
    public int Escapes { get { lock (_lock) return _escapes; } }
    public int GeneratorsActivated { get { lock (_lock) return _generatorsActivated; } }
    public bool HasExportedCurrentRound { get { lock (_lock) return _hasExportedCurrentRound; } }

    public void StartNewRound(DateTime startedAt, int maxTimelineEntries = 150, bool anonymizeUserIds = false)
    {
        lock (_lock)
        {
            _players.Clear();
            _causes.Clear();
            _timeline.Clear();
            _startedAt = startedAt;
            _maxTimelineEntries = Math.Max(10, maxTimelineEntries);
            _anonymizeUserIds = anonymizeUserIds;
            _firstEscapeeUserId = null;
            _firstEscapeeName = null;
            _firstEscapeeRole = RoleTypeId.None;
            _firstBloodKillerId = null;
            _firstBloodKillerName = null;
            _firstBloodVictimName = null;
            _firstBloodCause = null;
            _totalKills = 0;
            _scpKills = 0;
            _escapes = 0;
            _generatorsActivated = 0;
            _warheadDetonated = false;
            _decontaminationStarted = false;
            _hasExportedCurrentRound = false;

            _timeline.Add(new RoundTimelineEntry
            {
                Elapsed = "00:00",
                Description = "Round started."
            });
        }
    }

    public void RegisterParticipant(string userId, string nickname, RoleTypeId role = RoleTypeId.None)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return;

        lock (_lock)
        {
            PlayerRoundStat stat = GetOrCreateLocked(userId, nickname);
            if (role is not RoleTypeId.None and not RoleTypeId.Spectator)
                stat.LastRole = role;
        }
    }

    public void RecordDamage(string attackerId, string attackerName, bool victimIsScp, float amount)
    {
        if (string.IsNullOrWhiteSpace(attackerId) || amount <= 0f)
            return;

        lock (_lock)
        {
            PlayerRoundStat attacker = GetOrCreateLocked(attackerId, attackerName);
            attacker.TotalDamage += amount;
            if (victimIsScp)
                attacker.ScpDamage += amount;
        }
    }

    public void RecordDeath(
        string victimId,
        string victimName,
        RoleTypeId victimRole,
        string attackerId,
        string attackerName,
        RoleTypeId attackerRole,
        string cause,
        DateTime timestamp)
    {
        bool victimIsScp = VaultFormatting.IsScpRole(victimRole);
        string normalizedCause = VaultFormatting.NormalizeCauseName(cause);

        lock (_lock)
        {
            if (!string.IsNullOrWhiteSpace(victimId))
            {
                PlayerRoundStat victim = GetOrCreateLocked(victimId, victimName);
                victim.Deaths++;
                if (victimRole != RoleTypeId.None)
                    victim.LastRole = victimRole;
            }

            _totalKills++;
            if (victimIsScp)
                _scpKills++;

            _causes[normalizedCause] = _causes.TryGetValue(normalizedCause, out int prev) ? prev + 1 : 1;

            bool hasKiller = !string.IsNullOrWhiteSpace(attackerId) && !string.Equals(attackerId, victimId, StringComparison.Ordinal);
            if (hasKiller)
            {
                PlayerRoundStat attacker = GetOrCreateLocked(attackerId, attackerName);
                attacker.Kills++;
                if (victimIsScp)
                    attacker.ScpKills++;
                if (attackerRole is not RoleTypeId.None and not RoleTypeId.Spectator)
                    attacker.LastRole = attackerRole;

                if (_firstBloodKillerName == null && !string.IsNullOrWhiteSpace(victimName))
                {
                    _firstBloodKillerId = attackerId;
                    _firstBloodKillerName = attackerName;
                    _firstBloodVictimName = victimName;
                    _firstBloodCause = normalizedCause;
                }
            }

            if (victimIsScp)
            {
                string victimRoleLink = VaultFormatting.FormatRoleLink(victimRole);
                string actorText = hasKiller
                    ? $"{VaultFormatting.FormatPlayerLink(attackerName, attackerId, _anonymizeUserIds)} ({VaultFormatting.FormatRoleLink(attackerRole)}) terminated {victimRoleLink} (`{normalizedCause}`)."
                    : $"{victimRoleLink} was terminated (`{normalizedCause}`).";
                AddTimelineLocked(timestamp, actorText);
            }
        }
    }

    public void RecordEscape(string userId, string nickname, RoleTypeId oldRole, RoleTypeId newRole, DateTime timestamp)
    {
        lock (_lock)
        {
            _escapes++;

            if (string.IsNullOrWhiteSpace(userId))
            {
                AddTimelineLocked(timestamp, $"An anonymous player ({VaultFormatting.FormatRoleLink(oldRole)}) escaped -> {VaultFormatting.FormatRoleLink(newRole)}.");
                return;
            }

            PlayerRoundStat stat = GetOrCreateLocked(userId, nickname);
            stat.Escapes++;
            if (newRole != RoleTypeId.None)
                stat.LastRole = newRole;

            if (_firstEscapeeName == null)
            {
                _firstEscapeeUserId = userId;
                _firstEscapeeName = nickname;
                _firstEscapeeRole = oldRole;
            }

            string playerLink = VaultFormatting.FormatPlayerLink(nickname, userId, _anonymizeUserIds);
            AddTimelineLocked(timestamp, $"{playerLink} ({VaultFormatting.FormatRoleLink(oldRole)}) escaped -> {VaultFormatting.FormatRoleLink(newRole)}.");
        }
    }

    public void RecordWave(Faction faction, int playerCount, DateTime timestamp)
    {
        lock (_lock)
            AddTimelineLocked(timestamp, $"[[03-Reference/Mechanics/Wave-Respawn|Wave Respawn]]: `{faction}` (`{playerCount}` players).");
    }

    public void RecordGeneratorActivated(string playerId, string playerName, DateTime timestamp)
    {
        lock (_lock)
        {
            _generatorsActivated++;
            string text = !string.IsNullOrWhiteSpace(playerId)
                ? $"[[03-Reference/Items/Generators|Generator]] #{_generatorsActivated} activated by {VaultFormatting.FormatPlayerLink(playerName, playerId, _anonymizeUserIds)}."
                : $"[[03-Reference/Items/Generators|Generator]] #{_generatorsActivated} activated.";
            AddTimelineLocked(timestamp, text);
        }
    }

    public void RecordWarheadEvent(string actionText, bool detonated, DateTime timestamp)
    {
        lock (_lock)
        {
            if (detonated)
                _warheadDetonated = true;

            AddTimelineLocked(timestamp, $"[[03-Reference/Mechanics/Alpha-Warhead|Alpha Warhead]] {actionText}");
        }
    }

    public void RecordDecontamination(DateTime timestamp)
    {
        lock (_lock)
        {
            _decontaminationStarted = true;
            AddTimelineLocked(timestamp, "[[03-Reference/Mechanics/LCZ-Decontamination|LCZ Decontamination]] started.");
        }
    }

    public RoundSnapshot BuildSnapshot(string serverName, string winner, DateTime endedAt, bool markExported)
    {
        lock (_lock)
        {
            if (markExported)
                _hasExportedCurrentRound = true;

            int durationSeconds = Math.Max(0, (int)Math.Round((endedAt - _startedAt).TotalSeconds));
            string roundId = $"Round-{_startedAt.ToString("yyyy-MM-dd_HH-mm", CultureInfo.InvariantCulture)}";

            var clonedPlayers = _players.Values.Select(p => p.Clone()).ToList();
            var causeCounts = _causes
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kv => new CauseCount { Cause = kv.Key, Count = kv.Value })
                .ToList();

            var timelineCopy = _timeline
                .Select(t => new RoundTimelineEntry { Elapsed = t.Elapsed, Description = t.Description })
                .ToList();

            timelineCopy.Add(new RoundTimelineEntry
            {
                Elapsed = VaultFormatting.FormatElapsed(durationSeconds),
                Description = $"Round snapshot recorded. Winner: `{winner}`."
            });

            var mvps = new RoundMvpSummary
            {
                TopDamage = clonedPlayers.Where(p => p.TotalDamage > 0f).OrderByDescending(p => p.TotalDamage).FirstOrDefault(),
                TopScpDamage = clonedPlayers.Where(p => p.ScpDamage > 0f).OrderByDescending(p => p.ScpDamage).FirstOrDefault(),
                TopKiller = clonedPlayers.Where(p => p.Kills > 0).OrderByDescending(p => p.Kills).ThenByDescending(p => p.TotalDamage).FirstOrDefault(),
                FirstEscapeeUserId = _firstEscapeeUserId,
                FirstEscapeeName = _firstEscapeeName,
                FirstEscapeeRole = _firstEscapeeRole,
                FirstBloodKillerId = _firstBloodKillerId,
                FirstBloodKillerName = _firstBloodKillerName,
                FirstBloodVictimName = _firstBloodVictimName,
                FirstBloodCause = _firstBloodCause
            };

            return new RoundSnapshot
            {
                RoundId = roundId,
                ServerName = string.IsNullOrWhiteSpace(serverName) ? "SCP-SL Server" : serverName,
                StartedAt = _startedAt,
                EndedAt = endedAt,
                DurationSeconds = durationSeconds,
                Winner = string.IsNullOrWhiteSpace(winner) ? "Unknown" : winner,
                TotalKills = _totalKills,
                ScpKills = _scpKills,
                Escapes = _escapes,
                GeneratorsActivated = _generatorsActivated,
                WarheadDetonated = _warheadDetonated,
                DecontaminationStarted = _decontaminationStarted,
                AnonymizeUserIds = _anonymizeUserIds,
                Mvps = mvps,
                Players = clonedPlayers,
                Causes = causeCounts,
                Timeline = timelineCopy
            };
        }
    }

    private PlayerRoundStat GetOrCreateLocked(string userId, string nickname)
    {
        if (!_players.TryGetValue(userId, out PlayerRoundStat stat))
        {
            stat = new PlayerRoundStat
            {
                UserId = userId,
                Nickname = string.IsNullOrWhiteSpace(nickname) ? userId : nickname
            };
            _players[userId] = stat;
        }
        else if (!string.IsNullOrWhiteSpace(nickname))
        {
            stat.Nickname = nickname;
        }

        return stat;
    }

    private void AddTimelineLocked(DateTime timestamp, string description)
    {
        if (_timeline.Count >= _maxTimelineEntries)
            return;

        int elapsedSec = Math.Max(0, (int)Math.Round((timestamp - _startedAt).TotalSeconds));
        _timeline.Add(new RoundTimelineEntry
        {
            Elapsed = VaultFormatting.FormatElapsed(elapsedSec),
            Description = description
        });
    }
}
