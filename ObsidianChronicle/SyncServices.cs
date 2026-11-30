using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;

namespace ObsidianChronicle;

public static class SyncServices
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static string BuildLatestRoundJson(RoundSnapshot round)
    {
        var sb = new StringBuilder(1024);
        bool anon = round.AnonymizeUserIds;

        sb.AppendLine("{");
        AppendProp(sb, "roundId", round.RoundId, 2);
        AppendProp(sb, "serverName", round.ServerName, 2);
        AppendProp(sb, "startedAt", round.StartedAt.ToString("o", CultureInfo.InvariantCulture), 2);
        AppendProp(sb, "endedAt", round.EndedAt.ToString("o", CultureInfo.InvariantCulture), 2);
        AppendNum(sb, "durationSeconds", round.DurationSeconds, 2);
        AppendProp(sb, "winner", round.Winner, 2);
        AppendNum(sb, "totalKills", round.TotalKills, 2);
        AppendNum(sb, "scpKills", round.ScpKills, 2);
        AppendNum(sb, "escapes", round.Escapes, 2);
        AppendNum(sb, "generatorsActivated", round.GeneratorsActivated, 2);
        AppendBool(sb, "warheadDetonated", round.WarheadDetonated, 2);
        AppendBool(sb, "decontaminationStarted", round.DecontaminationStarted, 2);

        sb.AppendLine("  \"mvps\": {");
        AppendProp(sb, "topDamage", round.Mvps?.TopDamage?.Nickname, 4);
        AppendNum(sb, "topDamageValue", (int)Math.Round(round.Mvps?.TopDamage?.TotalDamage ?? 0f), 4);
        AppendProp(sb, "topScpDamage", round.Mvps?.TopScpDamage?.Nickname, 4);
        AppendNum(sb, "topScpDamageValue", (int)Math.Round(round.Mvps?.TopScpDamage?.ScpDamage ?? 0f), 4);
        AppendProp(sb, "topKiller", round.Mvps?.TopKiller?.Nickname, 4);
        AppendNum(sb, "topKillerValue", round.Mvps?.TopKiller?.Kills ?? 0, 4);
        AppendProp(sb, "firstEscape", round.Mvps?.FirstEscapeeName, 4);
        AppendProp(sb, "firstBlood", round.Mvps?.FirstBloodKillerName, 4, trailingComma: false);
        sb.AppendLine("  },");

        sb.AppendLine("  \"players\": [");
        var ordered = round.Players.OrderByDescending(p => p.Kills).ThenByDescending(p => p.TotalDamage).ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            PlayerRoundStat p = ordered[i];
            sb.AppendLine("    {");
            AppendProp(sb, "userId", VaultFormatting.MaskUserId(p.UserId, anon), 6);
            AppendProp(sb, "nickname", p.Nickname, 6);
            AppendProp(sb, "lastRole", p.LastRole.ToString(), 6);
            AppendNum(sb, "kills", p.Kills, 6);
            AppendNum(sb, "scpKills", p.ScpKills, 6);
            AppendNum(sb, "deaths", p.Deaths, 6);
            AppendNum(sb, "escapes", p.Escapes, 6);
            AppendNum(sb, "totalDamage", (int)Math.Round(p.TotalDamage), 6);
            AppendNum(sb, "scpDamage", (int)Math.Round(p.ScpDamage), 6, trailingComma: false);
            sb.Append("    }");
            sb.AppendLine(i + 1 < ordered.Count ? "," : string.Empty);
        }
        sb.AppendLine("  ]");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string BuildRoundWebhookPayload(RoundSnapshot round)
    {
        string duration = VaultFormatting.FormatElapsed(round.DurationSeconds);
        string topDamage = round.Mvps?.TopDamage != null && round.Mvps.TopDamage.TotalDamage > 0f
            ? $"{round.Mvps.TopDamage.Nickname} ({(int)Math.Round(round.Mvps.TopDamage.TotalDamage)} dmg)"
            : "None";
        string topScp = round.Mvps?.TopScpDamage != null && round.Mvps.TopScpDamage.ScpDamage > 0f
            ? $"{round.Mvps.TopScpDamage.Nickname} ({(int)Math.Round(round.Mvps.TopScpDamage.ScpDamage)} dmg)"
            : "None";
        string topKiller = round.Mvps?.TopKiller != null && round.Mvps.TopKiller.Kills > 0
            ? $"{round.Mvps.TopKiller.Nickname} ({round.Mvps.TopKiller.Kills})"
            : "None";
        string firstEscape = !string.IsNullOrWhiteSpace(round.Mvps?.FirstEscapeeName)
            ? $"{round.Mvps.FirstEscapeeName} ({round.Mvps.FirstEscapeeRole})"
            : "None";
        string firstBlood = !string.IsNullOrWhiteSpace(round.Mvps?.FirstBloodKillerName)
            ? $"{round.Mvps.FirstBloodKillerName} -> {round.Mvps.FirstBloodVictimName} ({round.Mvps.FirstBloodCause})"
            : "None";

        int color = round.Winner switch
        {
            "FacilityForces" => 3447003,
            "ChaosInsurgency" => 3066993,
            "SCPs" => 15158332,
            _ => 9807270
        };

        var sb = new StringBuilder(512);
        sb.Append("{\"embeds\":[{");
        sb.Append($"\"title\":\"{EscapeJson(round.RoundId)} — {EscapeJson(round.Winner)}\",");
        sb.Append($"\"color\":{color},");
        sb.Append("\"fields\":[");
        AppendField(sb, "Duration", duration, true);
        AppendField(sb, "Kills (SCP)", $"{round.TotalKills} ({round.ScpKills})", true);
        AppendField(sb, "Escapes", round.Escapes.ToString(CultureInfo.InvariantCulture), true);
        AppendField(sb, "Generators", round.GeneratorsActivated.ToString(CultureInfo.InvariantCulture), true);
        AppendField(sb, "Warhead", round.WarheadDetonated ? "Detonated" : "No", true);
        AppendField(sb, "Decontamination", round.DecontaminationStarted ? "Started" : "No", true);
        AppendField(sb, "Top Damage", topDamage, true);
        AppendField(sb, "Top SCP Damage", topScp, true);
        AppendField(sb, "Top Killer", topKiller, true);
        AppendField(sb, "First Escape", firstEscape, true);
        AppendField(sb, "First Blood", firstBlood, false, trailingComma: false);
        sb.Append("],");
        sb.Append($"\"footer\":{{\"text\":\"{EscapeJson(round.ServerName)}\"}},");
        sb.Append($"\"timestamp\":\"{round.EndedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\"");
        sb.Append("}]}");
        return sb.ToString();
    }

    public static string BuildModerationWebhookPayload(DateTime timestamp, string category, string actor, string message, string serverName)
    {
        int color = category switch
        {
            "BAN" => 15158332,
            "KICK" => 15105570,
            _ => 3447003
        };

        var sb = new StringBuilder(256);
        sb.Append("{\"embeds\":[{");
        sb.Append($"\"title\":\"[{EscapeJson(category)}] {EscapeJson(actor)}\",");
        sb.Append($"\"description\":\"{EscapeJson(message)}\",");
        sb.Append($"\"color\":{color},");
        sb.Append($"\"footer\":{{\"text\":\"{EscapeJson(serverName)}\"}},");
        sb.Append($"\"timestamp\":\"{timestamp.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\"");
        sb.Append("}]}");
        return sb.ToString();
    }

    public static void PostWebhook(string webhookUrl, string jsonPayload)
    {
        if (string.IsNullOrWhiteSpace(webhookUrl) || string.IsNullOrWhiteSpace(jsonPayload))
            return;

        using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = Http.PostAsync(webhookUrl.Trim(), content).GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Discord webhook returned {(int)response.StatusCode} ({response.ReasonPhrase}).");
    }

    public static bool TrySyncGitVault(string vaultPath, string pushTarget, string commitMessage, out string result)
    {
        if (string.IsNullOrWhiteSpace(vaultPath) || !Directory.Exists(Path.Combine(vaultPath, ".git")))
        {
            result = "VaultPath is not a Git repository (.git folder not found).";
            return false;
        }

        if (!RunGit(vaultPath, "add -A", out string addOut))
        {
            result = $"git add failed: {addOut}";
            return false;
        }

        if (!RunGit(vaultPath, "status --porcelain", out string statusOut))
        {
            result = $"git status failed: {statusOut}";
            return false;
        }

        if (string.IsNullOrWhiteSpace(statusOut))
        {
            result = "No vault changes to commit.";
            return true;
        }

        string safeMsg = (commitMessage ?? "chore: update vault").Replace("\"", "'");
        if (!RunGit(vaultPath, $"commit -m \"{safeMsg}\"", out string commitOut))
        {
            result = $"git commit failed: {commitOut}";
            return false;
        }

        string pushArgs = string.IsNullOrWhiteSpace(pushTarget) ? "push" : $"push {pushTarget.Trim()}";
        if (!RunGit(vaultPath, pushArgs, out string pushOut))
        {
            result = $"git push failed: {pushOut}";
            return false;
        }

        result = "Vault committed and pushed.";
        return true;
    }

    private static bool RunGit(string workingDir, string arguments, out string output)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = arguments,
            WorkingDirectory = workingDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";

        using var proc = Process.Start(psi);
        if (proc == null)
        {
            output = "Failed to start git process.";
            return false;
        }

        string stdout = proc.StandardOutput.ReadToEnd();
        string stderr = proc.StandardError.ReadToEnd();
        if (!proc.WaitForExit(15000))
        {
            try { proc.Kill(); } catch { }
            output = "git command timed out.";
            return false;
        }

        output = string.IsNullOrWhiteSpace(stderr) ? stdout.Trim() : stderr.Trim();
        return proc.ExitCode == 0;
    }

    private static void AppendProp(StringBuilder sb, string key, string value, int indent, bool trailingComma = true)
    {
        sb.Append(' ', indent).Append($"\"{key}\": ");
        sb.Append(value == null ? "null" : $"\"{EscapeJson(value)}\"");
        sb.AppendLine(trailingComma ? "," : string.Empty);
    }

    private static void AppendNum(StringBuilder sb, string key, int value, int indent, bool trailingComma = true)
    {
        sb.Append(' ', indent).Append($"\"{key}\": {value.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(trailingComma ? "," : string.Empty);
    }

    private static void AppendBool(StringBuilder sb, string key, bool value, int indent, bool trailingComma = true)
    {
        sb.Append(' ', indent).Append($"\"{key}\": {(value ? "true" : "false")}");
        sb.AppendLine(trailingComma ? "," : string.Empty);
    }

    private static void AppendField(StringBuilder sb, string name, string value, bool inline, bool trailingComma = true)
    {
        sb.Append($"{{\"name\":\"{EscapeJson(name)}\",\"value\":\"{EscapeJson(value)}\",\"inline\":{(inline ? "true" : "false")}}}");
        if (trailingComma)
            sb.Append(',');
    }

    private static string EscapeJson(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\r': sb.Append("\\r"); break;
                case '\n': sb.Append("\\n"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ')
                        sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else
                        sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
}
