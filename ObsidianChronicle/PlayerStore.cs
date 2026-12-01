using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PlayerRoles;

namespace ObsidianChronicle;

public sealed class PlayerCareerProfile
{
    public string UserId { get; set; }
    public string Nickname { get; set; }
    public string LastRole { get; set; }
    public int RoundsPlayed { get; set; }
    public int Kills { get; set; }
    public int ScpKills { get; set; }
    public int Deaths { get; set; }
    public int Escapes { get; set; }
    public int MvpCount { get; set; }
    public float TotalDamage { get; set; }
    public float ScpDamage { get; set; }
    public string LastSeen { get; set; }
    public List<string> RecentRounds { get; set; } = new();
}

public sealed class PlayerStore
{
    private const int MaxRecentRounds = 10;
    private readonly Dictionary<string, PlayerCareerProfile> _profiles = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    public int Count
    {
        get { lock (_lock) return _profiles.Count; }
    }

    public bool Contains(string userId, bool anonymize = false)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        string key = VaultFormatting.MaskUserId(userId, anonymize);
        lock (_lock)
            return _profiles.ContainsKey(key);
    }

    public bool Remove(string userId, bool anonymize, out PlayerCareerProfile removed)
    {
        removed = null;
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        string key = VaultFormatting.MaskUserId(userId, anonymize);
        lock (_lock)
        {
            if (!_profiles.TryGetValue(key, out removed))
                return false;

            return _profiles.Remove(key);
        }
    }

    public void Load(string tsvPath)
    {
        if (string.IsNullOrWhiteSpace(tsvPath) || !File.Exists(tsvPath))
            return;

        lock (_lock)
        {
            _profiles.Clear();
            foreach (string line in File.ReadAllLines(tsvPath, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string[] parts = line.Split('\t');
                if (parts.Length < 11)
                    continue;

                string userId = parts[0].Trim();
                if (string.IsNullOrEmpty(userId))
                    continue;

                _profiles[userId] = new PlayerCareerProfile
                {
                    UserId = userId,
                    Nickname = parts[1],
                    RoundsPlayed = ParseInt(parts[2]),
                    Kills = ParseInt(parts[3]),
                    ScpKills = ParseInt(parts[4]),
                    Deaths = ParseInt(parts[5]),
                    Escapes = ParseInt(parts[6]),
                    MvpCount = ParseInt(parts[7]),
                    TotalDamage = ParseFloat(parts[8]),
                    ScpDamage = ParseFloat(parts[9]),
                    LastSeen = parts[10],
                    RecentRounds = parts.Length > 11 && !string.IsNullOrWhiteSpace(parts[11])
                        ? parts[11].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList()
                        : new List<string>(),
                    LastRole = parts.Length > 12 ? parts[12] : string.Empty
                };
            }
        }
    }

    public List<PlayerCareerProfile> ApplyRound(RoundSnapshot snapshot)
    {
        if (snapshot == null)
            return new List<PlayerCareerProfile>();

        var mvpUserIds = new HashSet<string>(StringComparer.Ordinal);
        if (snapshot.Mvps?.TopDamage != null) mvpUserIds.Add(snapshot.Mvps.TopDamage.UserId);
        if (snapshot.Mvps?.TopScpDamage != null) mvpUserIds.Add(snapshot.Mvps.TopScpDamage.UserId);
        if (snapshot.Mvps?.TopKiller != null) mvpUserIds.Add(snapshot.Mvps.TopKiller.UserId);

        string timestamp = snapshot.EndedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        var updated = new List<PlayerCareerProfile>();

        lock (_lock)
        {
            foreach (PlayerRoundStat stat in snapshot.Players)
            {
                if (string.IsNullOrWhiteSpace(stat.UserId))
                    continue;

                string key = VaultFormatting.MaskUserId(stat.UserId, snapshot.AnonymizeUserIds);
                if (!_profiles.TryGetValue(key, out PlayerCareerProfile profile))
                {
                    profile = new PlayerCareerProfile { UserId = key };
                    _profiles[key] = profile;
                }

                if (!string.IsNullOrWhiteSpace(stat.Nickname))
                    profile.Nickname = stat.Nickname;
                if (stat.LastRole != RoleTypeId.None)
                    profile.LastRole = stat.LastRole.ToString();

                profile.RoundsPlayed++;
                profile.Kills += stat.Kills;
                profile.ScpKills += stat.ScpKills;
                profile.Deaths += stat.Deaths;
                profile.Escapes += stat.Escapes;
                profile.TotalDamage += stat.TotalDamage;
                profile.ScpDamage += stat.ScpDamage;
                if (mvpUserIds.Contains(stat.UserId))
                    profile.MvpCount++;

                profile.LastSeen = timestamp;
                profile.RecentRounds.Remove(snapshot.RoundId);
                profile.RecentRounds.Insert(0, snapshot.RoundId);
                if (profile.RecentRounds.Count > MaxRecentRounds)
                    profile.RecentRounds.RemoveRange(MaxRecentRounds, profile.RecentRounds.Count - MaxRecentRounds);

                updated.Add(profile);
            }
        }

        return updated;
    }

    public bool TryFindByQuery(string query, out PlayerCareerProfile match)
    {
        match = null;
        if (string.IsNullOrWhiteSpace(query))
            return false;

        string trimmed = query.Trim();
        lock (_lock)
        {
            if (_profiles.TryGetValue(trimmed, out match))
                return true;

            match = _profiles.Values.FirstOrDefault(p =>
                string.Equals(p.Nickname, trimmed, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(p.UserId) && p.UserId.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (!string.IsNullOrEmpty(p.Nickname) && p.Nickname.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0));

            return match != null;
        }
    }

    public List<PlayerCareerProfile> GetAllOrdered()
    {
        lock (_lock)
        {
            return _profiles.Values
                .OrderByDescending(p => p.Kills)
                .ThenByDescending(p => p.TotalDamage)
                .ToList();
        }
    }

    public void Save(string tsvPath)
    {
        if (string.IsNullOrWhiteSpace(tsvPath))
            return;

        string dir = Path.GetDirectoryName(tsvPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var sb = new StringBuilder();
        lock (_lock)
        {
            foreach (PlayerCareerProfile p in _profiles.Values.OrderBy(x => x.UserId, StringComparer.Ordinal))
            {
                string safeNick = CleanTabField(p.Nickname ?? "Player");
                string safeRole = CleanTabField(p.LastRole ?? string.Empty);
                string rounds = string.Join(",", p.RecentRounds);

                sb.Append(p.UserId).Append('\t')
                  .Append(safeNick).Append('\t')
                  .Append(p.RoundsPlayed).Append('\t')
                  .Append(p.Kills).Append('\t')
                  .Append(p.ScpKills).Append('\t')
                  .Append(p.Deaths).Append('\t')
                  .Append(p.Escapes).Append('\t')
                  .Append(p.MvpCount).Append('\t')
                  .Append(((int)Math.Round(p.TotalDamage)).ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(((int)Math.Round(p.ScpDamage)).ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(p.LastSeen ?? string.Empty).Append('\t')
                  .Append(rounds).Append('\t')
                  .Append(safeRole).Append('\n');
            }
        }

        string tempPath = tsvPath + ".tmp";
        File.WriteAllText(tempPath, sb.ToString(), new UTF8Encoding(false));
        if (File.Exists(tsvPath))
            File.Delete(tsvPath);
        File.Move(tempPath, tsvPath);
    }

    private static string CleanTabField(string value) => value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    private static int ParseInt(string s) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;
    private static float ParseFloat(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
}
