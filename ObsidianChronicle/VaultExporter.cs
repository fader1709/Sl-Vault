using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using PlayerRoles;

namespace ObsidianChronicle;

public static class VaultFormatting
{
    private static readonly HashSet<char> InvalidChars = new(Path.GetInvalidFileNameChars());

    public static bool IsScpRole(RoleTypeId role) => role is
        RoleTypeId.Scp049 or RoleTypeId.Scp0492 or RoleTypeId.Scp079 or
        RoleTypeId.Scp096 or RoleTypeId.Scp106 or RoleTypeId.Scp173 or
        RoleTypeId.Scp939 or RoleTypeId.Scp3114;

    public static string SanitizeFileName(string raw, string fallback = "Unknown")
    {
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        var sb = new StringBuilder(raw.Length);
        foreach (char c in raw.Trim())
        {
            if (InvalidChars.Contains(c) || c is '[' or ']' or '|' or '#' or '^' or ':')
                sb.Append('_');
            else
                sb.Append(c);
        }

        string cleaned = sb.ToString().Trim().Trim('.', '_');
        return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
    }

    public static string EscapeYaml(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        return value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", " ")
            .Replace("\n", " ");
    }

    public static string EscapeLinkAlias(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Unknown";

        return value
            .Replace("|", "/")
            .Replace("[", "(")
            .Replace("]", ")")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();
    }

    public static string MaskUserId(string userId, bool anonymize)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return "unknown";

        if (!anonymize)
            return userId;

        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(userId));
        var sb = new StringBuilder(15);
        sb.Append("anon-");
        for (int i = 0; i < 5; i++)
            sb.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
        return sb.ToString();
    }

    public static string GetShortUserId(string userId, bool anonymize = false)
    {
        string effective = MaskUserId(userId, anonymize);
        int at = effective.IndexOf('@');
        string core = at > 0 ? effective.Substring(0, at) : effective;
        return SanitizeFileName(core, "unknown");
    }

    public static string GetPlayerNoteName(string nickname, string userId, bool anonymize = false)
    {
        string safeNick = SanitizeFileName(nickname, "Player");
        if (safeNick.Length > 24)
            safeNick = safeNick.Substring(0, 24).TrimEnd('_');

        return $"{safeNick}_{GetShortUserId(userId, anonymize)}";
    }

    public static string FormatPlayerLink(string nickname, string userId, bool anonymize = false)
    {
        string noteName = GetPlayerNoteName(nickname, userId, anonymize);
        string alias = EscapeLinkAlias(nickname);
        return $"[[05-Players/{noteName}|{alias}]]";
    }

    public static string FormatRoleLink(RoleTypeId role) => role switch
    {
        RoleTypeId.None => "`None`",
        RoleTypeId.ClassD => "[[03-Reference/Roles/Class-D|Class D]]",
        RoleTypeId.Scientist => "[[03-Reference/Roles/Scientist|Scientist]]",
        RoleTypeId.FacilityGuard => "[[03-Reference/Roles/Facility-Guard|Facility Guard]]",
        RoleTypeId.NtfPrivate or RoleTypeId.NtfSergeant or RoleTypeId.NtfSpecialist or RoleTypeId.NtfCaptain
            => "[[03-Reference/Roles/MTF|MTF]]",
        RoleTypeId.ChaosConscript or RoleTypeId.ChaosRifleman or RoleTypeId.ChaosRepressor or RoleTypeId.ChaosMarauder
            => "[[03-Reference/Roles/Chaos-Insurgency|Chaos Insurgency]]",
        RoleTypeId.Scp049 or RoleTypeId.Scp0492 => "[[03-Reference/Roles/SCP-049|SCP-049]]",
        RoleTypeId.Scp079 => "[[03-Reference/Roles/SCP-079|SCP-079]]",
        RoleTypeId.Scp096 => "[[03-Reference/Roles/SCP-096|SCP-096]]",
        RoleTypeId.Scp106 => "[[03-Reference/Roles/SCP-106|SCP-106]]",
        RoleTypeId.Scp173 => "[[03-Reference/Roles/SCP-173|SCP-173]]",
        RoleTypeId.Scp939 => "[[03-Reference/Roles/SCP-939|SCP-939]]",
        RoleTypeId.Scp3114 => "[[03-Reference/Roles/SCP-3114|SCP-3114]]",
        _ => $"`{role}`"
    };

    public static string FormatRoleLink(string roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return "`Unknown`";

        return Enum.TryParse(roleName.Trim(), out RoleTypeId parsed)
            ? FormatRoleLink(parsed)
            : $"`{roleName.Trim()}`";
    }

    public static string NormalizeCauseName(string rawCause)
    {
        if (string.IsNullOrWhiteSpace(rawCause))
            return "Unknown";

        string trimmed = rawCause.Trim();
        if (trimmed.EndsWith("DamageHandler", StringComparison.Ordinal))
            trimmed = trimmed.Substring(0, trimmed.Length - "DamageHandler".Length);

        if (string.IsNullOrWhiteSpace(trimmed))
            return "Unknown";

        if (trimmed.Length > 48)
            trimmed = trimmed.Substring(0, 48).Trim();

        return trimmed.Replace("|", "/").Replace("\r", " ").Replace("\n", " ");
    }

    public static string FormatKd(int kills, int deaths)
    {
        double kd = deaths <= 0 ? kills : (double)kills / deaths;
        return kd.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public static string FormatElapsed(int totalSeconds)
    {
        if (totalSeconds < 0) totalSeconds = 0;
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    public static string FormatRoundNote(RoundSnapshot round)
    {
        var sb = new StringBuilder(1024);
        string dateStr = round.EndedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        string durationFormatted = FormatElapsed(round.DurationSeconds);
        bool anon = round.AnonymizeUserIds;

        sb.AppendLine("---");
        sb.AppendLine($"round_id: \"{EscapeYaml(round.RoundId)}\"");
        sb.AppendLine($"date: \"{dateStr}\"");
        sb.AppendLine($"server_name: \"{EscapeYaml(round.ServerName)}\"");
        sb.AppendLine($"duration_seconds: {round.DurationSeconds}");
        sb.AppendLine($"winner: \"{EscapeYaml(round.Winner)}\"");
        sb.AppendLine($"total_kills: {round.TotalKills}");
        sb.AppendLine($"scp_kills: {round.ScpKills}");
        sb.AppendLine($"escapes: {round.Escapes}");
        sb.AppendLine($"generators_activated: {round.GeneratorsActivated}");
        sb.AppendLine($"warhead_detonated: {(round.WarheadDetonated ? "true" : "false")}");
        sb.AppendLine($"decontamination_started: {(round.DecontaminationStarted ? "true" : "false")}");
        sb.AppendLine("tags:");
        sb.AppendLine("  - round");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine($"# {round.RoundId}");
        sb.AppendLine();
        sb.AppendLine($"**Winner:** `{round.Winner}` | **Duration:** `{durationFormatted}` | **Kills:** `{round.TotalKills}` | **Escapes:** `{round.Escapes}`");
        sb.AppendLine();
        sb.AppendLine("## Summary");
        sb.AppendLine("| Metric | Value |");
        sb.AppendLine("| :--- | :--- |");
        sb.AppendLine($"| Server | `{round.ServerName}` |");
        sb.AppendLine($"| Winner | `{round.Winner}` |");
        sb.AppendLine($"| Duration | `{durationFormatted}` (`{round.DurationSeconds}s`) |");
        sb.AppendLine($"| Total Kills | `{round.TotalKills}` (`{round.ScpKills}` SCP kills) |");
        sb.AppendLine($"| Escapes | `{round.Escapes}` |");
        sb.AppendLine($"| [[03-Reference/Items/Generators|Generators Activated]] | `{round.GeneratorsActivated}` |");
        sb.AppendLine($"| [[03-Reference/Mechanics/Alpha-Warhead|Alpha Warhead]] | {(round.WarheadDetonated ? "Detonated" : "No")} |");
        sb.AppendLine($"| [[03-Reference/Mechanics/LCZ-Decontamination|LCZ Decontamination]] | {(round.DecontaminationStarted ? "Started" : "No")} |");
        sb.AppendLine();

        sb.AppendLine("## Highlights");
        sb.AppendLine($"- **Top Damage:** {FormatMvpDamage(round.Mvps?.TopDamage, false, anon)}");
        sb.AppendLine($"- **Top SCP Damage:** {FormatMvpDamage(round.Mvps?.TopScpDamage, true, anon)}");
        sb.AppendLine($"- **Top Killer:** {FormatMvpKiller(round.Mvps?.TopKiller, anon)}");
        sb.AppendLine($"- **First Escape:** {FormatFirstEscape(round.Mvps, anon)}");
        sb.AppendLine($"- **First Blood:** {FormatFirstBlood(round.Mvps, anon)}");
        sb.AppendLine();

        if (round.Causes != null && round.Causes.Count > 0)
        {
            sb.AppendLine("## Cause Breakdown");
            sb.AppendLine("| Cause / Weapon | Kills |");
            sb.AppendLine("| :--- | :---: |");
            foreach (CauseCount c in round.Causes.Take(12))
                sb.AppendLine($"| `{c.Cause}` | {c.Count} |");
            sb.AppendLine();
        }

        if (round.Players.Count > 0)
        {
            sb.AppendLine("## Player Breakdown");
            sb.AppendLine("| Player | Role | Kills | SCP Kills | Deaths | K/D | Damage | SCP Damage | Escapes |");
            sb.AppendLine("| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |");
            foreach (PlayerRoundStat p in round.Players
                .OrderByDescending(x => x.Kills)
                .ThenByDescending(x => x.TotalDamage)
                .Take(30))
            {
                string link = FormatPlayerLink(p.Nickname, p.UserId, anon);
                string roleLink = p.LastRole == RoleTypeId.None ? "`-`" : FormatRoleLink(p.LastRole);
                string kd = FormatKd(p.Kills, p.Deaths);
                sb.AppendLine($"| {link} | {roleLink} | {p.Kills} | {p.ScpKills} | {p.Deaths} | {kd} | {(int)Math.Round(p.TotalDamage)} | {(int)Math.Round(p.ScpDamage)} | {p.Escapes} |");
            }
            sb.AppendLine();
        }

        sb.AppendLine("## Timeline");
        if (round.Timeline.Count == 0)
        {
            sb.AppendLine("- `00:00` - No timeline events recorded.");
        }
        else
        {
            foreach (RoundTimelineEntry entry in round.Timeline)
                sb.AppendLine($"- `{entry.Elapsed}` - {entry.Description}");
        }

        return sb.ToString();
    }

    public static string FormatPlayerNote(PlayerCareerProfile profile)
    {
        var sb = new StringBuilder(512);
        string safeNick = string.IsNullOrWhiteSpace(profile.Nickname) ? "Player" : profile.Nickname;
        string kd = FormatKd(profile.Kills, profile.Deaths);

        sb.AppendLine("---");
        sb.AppendLine($"user_id: \"{EscapeYaml(profile.UserId)}\"");
        sb.AppendLine($"nickname: \"{EscapeYaml(safeNick)}\"");
        if (!string.IsNullOrWhiteSpace(profile.LastRole))
            sb.AppendLine($"last_role: \"{EscapeYaml(profile.LastRole)}\"");
        sb.AppendLine($"rounds_played: {profile.RoundsPlayed}");
        sb.AppendLine($"kills: {profile.Kills}");
        sb.AppendLine($"scp_kills: {profile.ScpKills}");
        sb.AppendLine($"deaths: {profile.Deaths}");
        sb.AppendLine($"kd_ratio: {kd}");
        sb.AppendLine($"escapes: {profile.Escapes}");
        sb.AppendLine($"mvp_count: {profile.MvpCount}");
        sb.AppendLine($"total_damage: {(int)Math.Round(profile.TotalDamage)}");
        sb.AppendLine($"scp_damage: {(int)Math.Round(profile.ScpDamage)}");
        sb.AppendLine($"last_seen: \"{EscapeYaml(profile.LastSeen)}\"");
        sb.AppendLine("tags:");
        sb.AppendLine("  - player");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine($"# {safeNick}");
        sb.AppendLine();
        sb.AppendLine($"- **UserId:** `{profile.UserId}`");
        sb.AppendLine($"- **Last Seen:** `{profile.LastSeen}`");
        if (!string.IsNullOrWhiteSpace(profile.LastRole))
            sb.AppendLine($"- **Last Role:** {FormatRoleLink(profile.LastRole)}");
        sb.AppendLine();
        sb.AppendLine("## Career Stats");
        sb.AppendLine("| Metric | Value |");
        sb.AppendLine("| :--- | :--- |");
        sb.AppendLine($"| Rounds Played | `{profile.RoundsPlayed}` |");
        sb.AppendLine($"| Kills / Deaths | `{profile.Kills}` / `{profile.Deaths}` (`{kd}` K/D) |");
        sb.AppendLine($"| SCP Kills | `{profile.ScpKills}` |");
        sb.AppendLine($"| Escapes | `{profile.Escapes}` |");
        sb.AppendLine($"| Round MVPs | `{profile.MvpCount}` |");
        sb.AppendLine($"| Total Damage | `{(int)Math.Round(profile.TotalDamage)}` |");
        sb.AppendLine($"| Damage to SCPs | `{(int)Math.Round(profile.ScpDamage)}` |");
        sb.AppendLine();
        sb.AppendLine("## Recent Rounds");
        if (profile.RecentRounds.Count == 0)
        {
            sb.AppendLine("- None recorded yet.");
        }
        else
        {
            foreach (string roundId in profile.RecentRounds)
                sb.AppendLine($"- [[04-Rounds/{roundId}|{roundId}]]");
        }

        return sb.ToString();
    }

    public static string FormatServerStatus(string serverName, int roundsLogged, int playersTracked, RoundSnapshot latestRound, DateTime updatedAt)
    {
        var sb = new StringBuilder(256);
        string stamp = updatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        sb.AppendLine("---");
        sb.AppendLine($"updated: \"{stamp}\"");
        sb.AppendLine($"server_name: \"{EscapeYaml(serverName)}\"");
        sb.AppendLine($"total_rounds_logged: {roundsLogged}");
        sb.AppendLine($"total_players_tracked: {playersTracked}");
        sb.AppendLine("tags:");
        sb.AppendLine("  - index");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine($"- **Server:** `{serverName}`");
        sb.AppendLine($"- **Rounds Logged:** `{roundsLogged}`");
        sb.AppendLine($"- **Tracked Players:** `{playersTracked}`");
        sb.AppendLine($"- **Last Updated:** `{stamp}`");
        if (latestRound != null)
        {
            string dur = FormatElapsed(latestRound.DurationSeconds);
            sb.AppendLine($"- **Latest Round:** [[04-Rounds/{latestRound.RoundId}|{latestRound.RoundId}]] (`{latestRound.Winner}` — `{dur}`)");
        }

        return sb.ToString();
    }

    public static string FormatModerationLine(DateTime timestamp, string category, string actor, string message)
    {
        string stamp = timestamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        string safeActor = string.IsNullOrWhiteSpace(actor) ? "Console" : actor.Replace("`", "'");
        string safeMsg = (message ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
        return $"- `{stamp}` **[{category}]** (`{safeActor}`): {safeMsg}";
    }

    private static string FormatMvpDamage(PlayerRoundStat stat, bool useScpDamage, bool anon)
    {
        if (stat == null) return "None";
        float val = useScpDamage ? stat.ScpDamage : stat.TotalDamage;
        return val <= 0f ? "None" : $"{FormatPlayerLink(stat.Nickname, stat.UserId, anon)} (`{(int)Math.Round(val)} dmg`)";
    }

    private static string FormatMvpKiller(PlayerRoundStat stat, bool anon) =>
        stat == null || stat.Kills <= 0 ? "None" : $"{FormatPlayerLink(stat.Nickname, stat.UserId, anon)} (`{stat.Kills} kills`)";

    private static string FormatFirstEscape(RoundMvpSummary mvps, bool anon)
    {
        if (mvps == null || string.IsNullOrWhiteSpace(mvps.FirstEscapeeName))
            return "None";
        return $"{FormatPlayerLink(mvps.FirstEscapeeName, mvps.FirstEscapeeUserId, anon)} ({FormatRoleLink(mvps.FirstEscapeeRole)})";
    }

    private static string FormatFirstBlood(RoundMvpSummary mvps, bool anon)
    {
        if (mvps == null || string.IsNullOrWhiteSpace(mvps.FirstBloodKillerName))
            return "None";
        return $"{FormatPlayerLink(mvps.FirstBloodKillerName, mvps.FirstBloodKillerId, anon)} -> `{mvps.FirstBloodVictimName}` (`{mvps.FirstBloodCause}`)";
    }
}

public sealed class ExportOptions
{
    public bool UpdatePlayerProfiles { get; set; } = true;
    public bool UpdateServerStatus { get; set; } = true;
    public bool ExportLatestRoundJson { get; set; } = true;
    public string DiscordWebhookUrl { get; set; }
    public bool AutoGitSync { get; set; }
    public string GitPushTarget { get; set; }
}

public sealed class VaultExporter : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(false);
    private readonly object _writeLock = new();
    private readonly BlockingCollection<Action> _queue = new();
    private readonly Task _workerTask;
    private bool _disposed;

    public string VaultPath { get; }
    public PlayerStore Players { get; }

    public VaultExporter(string vaultPath)
    {
        VaultPath = vaultPath;
        Players = new PlayerStore();
        _workerTask = Task.Factory.StartNew(ProcessQueue, TaskCreationOptions.LongRunning);
    }

    public string PlayersStorePath => Path.Combine(VaultPath, "_data", "players.tsv");

    public void Initialize(bool autoScaffold)
    {
        lock (_writeLock)
        {
            if (autoScaffold)
                EnsureVaultStructure(VaultPath);
            else
                Directory.CreateDirectory(VaultPath);

            Players.Load(PlayersStorePath);
        }
    }

    public void EnqueueRoundExport(
        RoundSnapshot snapshot,
        ExportOptions options,
        Action<string> onCompleted = null,
        Action<Exception> onError = null,
        Action<string> onSyncWarning = null)
    {
        if (snapshot == null || _queue.IsAddingCompleted)
            return;

        _queue.Add(() =>
        {
            try
            {
                string path = ExportRound(snapshot, options, onSyncWarning);
                onCompleted?.Invoke(path);
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
            }
        });
    }

    public void EnqueueModerationEntry(
        DateTime timestamp,
        string category,
        string actor,
        string message,
        string serverName,
        string moderationWebhookUrl,
        bool autoGitSync,
        string gitPushTarget,
        Action<Exception> onError = null,
        Action<string> onSyncWarning = null)
    {
        if (_queue.IsAddingCompleted)
            return;

        _queue.Add(() =>
        {
            try
            {
                AppendModerationEntry(timestamp, category, actor, message);

                if (!string.IsNullOrWhiteSpace(moderationWebhookUrl))
                {
                    try
                    {
                        string payload = SyncServices.BuildModerationWebhookPayload(timestamp, category, actor, message, serverName);
                        SyncServices.PostWebhook(moderationWebhookUrl, payload);
                    }
                    catch (Exception ex)
                    {
                        onSyncWarning?.Invoke($"Moderation webhook failed: {ex.Message}");
                    }
                }

                if (autoGitSync)
                {
                    if (!SyncServices.TrySyncGitVault(VaultPath, gitPushTarget, $"chore(mod): {category} by {actor}", out string gitRes))
                        onSyncWarning?.Invoke(gitRes);
                }
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
            }
        });
    }

    public void EnqueueDeletePlayerProfile(string userId, bool anonymize, Action<Exception> onError = null)
    {
        if (string.IsNullOrWhiteSpace(userId) || _queue.IsAddingCompleted)
            return;

        _queue.Add(() =>
        {
            try
            {
                DeletePlayerProfile(userId, anonymize);
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
            }
        });
    }

    public void DeletePlayerProfile(string userId, bool anonymize)
    {
        lock (_writeLock)
        {
            if (!Players.Remove(userId, anonymize, out PlayerCareerProfile removed))
                return;

            Players.Save(PlayersStorePath);

            string playersDir = Path.Combine(VaultPath, "05-Players");
            if (Directory.Exists(playersDir))
            {
                string noteName = VaultFormatting.GetPlayerNoteName(removed.Nickname, removed.UserId, anonymize: false);
                string notePath = Path.Combine(playersDir, noteName + ".md");
                if (File.Exists(notePath))
                    File.Delete(notePath);

                string shortId = VaultFormatting.GetShortUserId(removed.UserId, anonymize: false);
                foreach (string extra in Directory.GetFiles(playersDir, $"*_{shortId}.md"))
                    File.Delete(extra);

                RebuildPlayerIndex(Path.Combine(playersDir, "Player-Profiles.md"), Players.GetAllOrdered());
            }
        }
    }

    public void FlushAndStop(int timeoutMs = 5000)
    {
        if (_disposed)
            return;

        _disposed = true;
        _queue.CompleteAdding();
        try { _workerTask.Wait(timeoutMs); }
        catch { }
    }

    public void Dispose()
    {
        FlushAndStop();
        _queue.Dispose();
    }

    public string ExportRound(RoundSnapshot snapshot, ExportOptions options = null, Action<string> onSyncWarning = null)
    {
        if (snapshot == null)
            return null;

        options ??= new ExportOptions();

        string roundPath;
        lock (_writeLock)
        {
            string roundsDir = Path.Combine(VaultPath, "04-Rounds");
            Directory.CreateDirectory(roundsDir);

            string roundFileName = ResolveUniqueRoundId(roundsDir, snapshot.RoundId);
            snapshot.RoundId = roundFileName;

            roundPath = Path.Combine(roundsDir, roundFileName + ".md");
            WriteAtomic(roundPath, VaultFormatting.FormatRoundNote(snapshot));

            AppendLinkToArchive(
                Path.Combine(roundsDir, "Round-Archive.md"),
                "---\ntitle: \"Round Archive\"\ntags:\n  - round\n  - index\n---\n\n# Round Archive\n\n## Recent Rounds\n",
                $"- [[04-Rounds/{roundFileName}|{roundFileName}]] — Winner: `{snapshot.Winner}` (`{VaultFormatting.FormatElapsed(snapshot.DurationSeconds)}`, Warhead: {(snapshot.WarheadDetonated ? "Yes" : "No")})");

            List<PlayerCareerProfile> updatedProfiles = Players.ApplyRound(snapshot);
            Players.Save(PlayersStorePath);

            if (options.UpdatePlayerProfiles)
            {
                string playersDir = Path.Combine(VaultPath, "05-Players");
                Directory.CreateDirectory(playersDir);
                foreach (PlayerCareerProfile profile in updatedProfiles)
                {
                    string noteName = VaultFormatting.GetPlayerNoteName(profile.Nickname, profile.UserId, anonymize: false);
                    WriteAtomic(Path.Combine(playersDir, noteName + ".md"), VaultFormatting.FormatPlayerNote(profile));
                }

                RebuildPlayerIndex(Path.Combine(playersDir, "Player-Profiles.md"), Players.GetAllOrdered());
            }

            if (options.UpdateServerStatus)
            {
                int roundCount = Directory.GetFiles(roundsDir, "Round-*.md").Length;
                WriteAtomic(
                    Path.Combine(VaultPath, "Server Status.md"),
                    VaultFormatting.FormatServerStatus(snapshot.ServerName, roundCount, Players.Count, snapshot, snapshot.EndedAt));
            }

            if (options.ExportLatestRoundJson)
            {
                WriteAtomic(
                    Path.Combine(VaultPath, "_data", "latest_round.json"),
                    SyncServices.BuildLatestRoundJson(snapshot));
            }
        }

        if (!string.IsNullOrWhiteSpace(options.DiscordWebhookUrl))
        {
            try
            {
                SyncServices.PostWebhook(options.DiscordWebhookUrl, SyncServices.BuildRoundWebhookPayload(snapshot));
            }
            catch (Exception ex)
            {
                onSyncWarning?.Invoke($"Discord webhook failed: {ex.Message}");
            }
        }

        if (options.AutoGitSync)
        {
            if (!SyncServices.TrySyncGitVault(VaultPath, options.GitPushTarget, $"chore(round): {snapshot.RoundId}", out string gitRes))
                onSyncWarning?.Invoke(gitRes);
        }

        return roundPath;
    }

    public string AppendModerationEntry(DateTime timestamp, string category, string actor, string message)
    {
        lock (_writeLock)
        {
            string modDir = Path.Combine(VaultPath, "06-Moderation");
            Directory.CreateDirectory(modDir);

            string monthKey = timestamp.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            string filePath = Path.Combine(modDir, $"Moderation-{monthKey}.md");

            if (!File.Exists(filePath))
                WriteAtomic(filePath, $"---\nmonth: \"{monthKey}\"\ntags:\n  - moderation\n---\n\n# Moderation Log - {monthKey}\n\n");

            File.AppendAllText(filePath, VaultFormatting.FormatModerationLine(timestamp, category, actor, message) + "\n", Utf8NoBom);

            AppendLinkToArchive(
                Path.Combine(modDir, "Moderation-Index.md"),
                "---\ntitle: \"Moderation & Admin Notes\"\ntags:\n  - moderation\n  - index\n---\n\n# Moderation & Admin Notes\n\n",
                $"- [[06-Moderation/Moderation-{monthKey}|Moderation-{monthKey}]]");

            return filePath;
        }
    }

    private void ProcessQueue()
    {
        foreach (Action work in _queue.GetConsumingEnumerable())
            work();
    }

    private static void EnsureVaultStructure(string vaultPath)
    {
        if (string.IsNullOrWhiteSpace(vaultPath))
            return;

        string[] dirs =
        {
            vaultPath,
            Path.Combine(vaultPath, ".obsidian"),
            Path.Combine(vaultPath, "03-Reference", "Roles"),
            Path.Combine(vaultPath, "03-Reference", "Mechanics"),
            Path.Combine(vaultPath, "03-Reference", "Items"),
            Path.Combine(vaultPath, "04-Rounds"),
            Path.Combine(vaultPath, "05-Players"),
            Path.Combine(vaultPath, "06-Moderation"),
            Path.Combine(vaultPath, "_data")
        };

        foreach (string dir in dirs)
            Directory.CreateDirectory(dir);

        WriteIfMissing(Path.Combine(vaultPath, ".obsidian", "app.json"),
            "{\n  \"useMarkdownLinks\": false,\n  \"newFileLocation\": \"current\",\n  \"attachmentFolderPath\": \"_data/attachments\",\n  \"showFrontmatter\": true,\n  \"readableLineLength\": true\n}\n");

        WriteIfMissing(Path.Combine(vaultPath, "Dashboard.md"),
            "---\ntitle: \"SCP:SL Server Vault\"\nauthor: fade\ntags:\n  - index\n---\n\n# SCP:SL Server Vault\n\n![[Server Status]]\n\n- [[04-Rounds/Round-Archive|Round Archive]]\n- [[05-Players/Player-Profiles|Player Profiles]]\n- [[06-Moderation/Moderation-Index|Moderation & Admin Notes]]\n");

        WriteIfMissing(Path.Combine(vaultPath, "03-Reference", "Mechanics", "Alpha-Warhead.md"),
            "---\ntitle: \"Alpha Warhead\"\ntags:\n  - mechanic\n---\n# Alpha Warhead\n");
        WriteIfMissing(Path.Combine(vaultPath, "03-Reference", "Mechanics", "LCZ-Decontamination.md"),
            "---\ntitle: \"LCZ Decontamination\"\ntags:\n  - mechanic\n---\n# LCZ Decontamination\n");
        WriteIfMissing(Path.Combine(vaultPath, "03-Reference", "Mechanics", "Wave-Respawn.md"),
            "---\ntitle: \"Wave Respawn\"\ntags:\n  - mechanic\n---\n# Wave Respawn\n");
        WriteIfMissing(Path.Combine(vaultPath, "03-Reference", "Items", "Generators.md"),
            "---\ntitle: \"Generators\"\ntags:\n  - item\n---\n# Generators\n");

        string[] roles = { "Class-D", "Scientist", "Facility-Guard", "MTF", "Chaos-Insurgency", "SCP-049", "SCP-079", "SCP-096", "SCP-106", "SCP-173", "SCP-939", "SCP-3114" };
        foreach (string r in roles)
        {
            string title = r.StartsWith("SCP-", StringComparison.Ordinal) ? r : r.Replace('-', ' ');
            WriteIfMissing(Path.Combine(vaultPath, "03-Reference", "Roles", $"{r}.md"),
                $"---\ntitle: \"{title}\"\ntags:\n  - role\n---\n# {title}\n");
        }
    }

    private static string ResolveUniqueRoundId(string roundsDir, string baseId)
    {
        string candidate = VaultFormatting.SanitizeFileName(baseId, "Round");
        if (!File.Exists(Path.Combine(roundsDir, candidate + ".md")))
            return candidate;

        for (int i = 2; i < 100; i++)
        {
            string next = $"{candidate}_{i}";
            if (!File.Exists(Path.Combine(roundsDir, next + ".md")))
                return next;
        }

        return $"{candidate}_{Guid.NewGuid().ToString("N").Substring(0, 6)}";
    }

    private static void RebuildPlayerIndex(string indexPath, List<PlayerCareerProfile> profiles)
    {
        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.AppendLine("title: \"Player Profiles\"");
        sb.AppendLine("tags:");
        sb.AppendLine("  - player");
        sb.AppendLine("  - index");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("# Player Profiles");
        sb.AppendLine();
        sb.AppendLine("| Player | Rounds | Kills | SCP Kills | Deaths | K/D | Escapes | Damage |");
        sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |");

        foreach (PlayerCareerProfile p in profiles)
        {
            string link = VaultFormatting.FormatPlayerLink(p.Nickname, p.UserId, anonymize: false);
            string kd = VaultFormatting.FormatKd(p.Kills, p.Deaths);
            sb.AppendLine($"| {link} | {p.RoundsPlayed} | {p.Kills} | {p.ScpKills} | {p.Deaths} | {kd} | {p.Escapes} | {(int)Math.Round(p.TotalDamage)} |");
        }

        WriteAtomic(indexPath, sb.ToString());
    }

    private static void AppendLinkToArchive(string indexPath, string defaultHeader, string line)
    {
        if (!File.Exists(indexPath))
            WriteAtomic(indexPath, defaultHeader);

        string existing = File.ReadAllText(indexPath, Utf8NoBom);
        if (existing.Contains(line))
            return;

        var sb = new StringBuilder(existing.TrimEnd());
        sb.AppendLine();
        sb.AppendLine(line);
        WriteAtomic(indexPath, sb.ToString());
    }

    private static void WriteIfMissing(string path, string content)
    {
        if (!File.Exists(path))
            WriteAtomic(path, content);
    }

    private static void WriteAtomic(string path, string content)
    {
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        string tempPath = path + ".tmp";
        File.WriteAllText(tempPath, content, Utf8NoBom);
        if (File.Exists(path))
            File.Delete(path);
        File.Move(tempPath, path);
    }
}
