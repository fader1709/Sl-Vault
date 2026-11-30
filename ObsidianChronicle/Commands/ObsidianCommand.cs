using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using RemoteAdmin;

namespace ObsidianChronicle.Commands;

[CommandHandler(typeof(RemoteAdminCommandHandler))]
[CommandHandler(typeof(GameConsoleCommandHandler))]
public sealed class ObsidianCommand : ICommand
{
    public string Command => "obsidian";
    public string[] Aliases => new[] { "obs" };
    public string Description => "Manage ObsidianChronicle exports and player stats (status | export | stats | note | sync | scaffold).";

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        Plugin plugin = Plugin.Instance;
        if (plugin == null)
        {
            response = "ObsidianChronicle is not enabled.";
            return false;
        }

        string[] args = arguments.ToArray();
        if (args.Length == 0)
        {
            response = "Usage: obsidian <status|export|stats <player>|note <text>|sync|scaffold>";
            return false;
        }

        switch (args[0].ToLowerInvariant())
        {
            case "status":
                response = $"Vault: {plugin.ResolvedVaultPath}\n" +
                           $"Round Players: {plugin.Tracker.PlayerCount} | Kills: {plugin.Tracker.TotalKills} | Escapes: {plugin.Tracker.Escapes} | Generators: {plugin.Tracker.GeneratorsActivated}\n" +
                           $"Career Profiles Tracked: {plugin.Exporter.Players.Count} | AutoGitSync: {plugin.Config.AutoGitSync}";
                return true;

            case "export":
            {
                RoundSnapshot snapshot = plugin.Tracker.BuildSnapshot(
                    plugin.Config.ServerName,
                    "ManualExport",
                    DateTime.Now,
                    markExported: false);

                string warning = null;
                string path = plugin.Exporter.ExportRound(snapshot, plugin.CreateExportOptions(), w => warning = w);
                response = warning == null
                    ? $"Round snapshot exported to: {path}"
                    : $"Round snapshot exported to: {path}\nWarning: {warning}";
                return true;
            }

            case "stats":
            {
                if (args.Length < 2)
                {
                    response = "Usage: obsidian stats <nickname or userId>";
                    return false;
                }

                string query = string.Join(" ", args.Skip(1));
                if (!plugin.Exporter.Players.TryFindByQuery(query, out PlayerCareerProfile p))
                {
                    response = $"No career profile found for '{query}'.";
                    return false;
                }

                string kd = VaultFormatting.FormatKd(p.Kills, p.Deaths);
                response = $"{p.Nickname} ({p.UserId})\n" +
                           $"Rounds: {p.RoundsPlayed} | Kills: {p.Kills} (SCP: {p.ScpKills}) | Deaths: {p.Deaths} | K/D: {kd}\n" +
                           $"Escapes: {p.Escapes} | MVPs: {p.MvpCount} | Damage: {(int)Math.Round(p.TotalDamage)} (SCP: {(int)Math.Round(p.ScpDamage)})";
                return true;
            }

            case "note":
            {
                if (args.Length < 2)
                {
                    response = "Usage: obsidian note <text>";
                    return false;
                }

                string raw = string.Join(" ", args.Skip(1));
                string actor = sender is PlayerCommandSender pcs
                    ? Player.List.FirstOrDefault(p => p.ReferenceHub == pcs.ReferenceHub)?.Nickname ?? "Console"
                    : "Console";

                DateTime now = DateTime.Now;
                plugin.Exporter.EnqueueModerationEntry(
                    now,
                    "NOTE",
                    actor,
                    raw,
                    plugin.Config.ServerName,
                    plugin.Config.ModerationWebhookUrl,
                    plugin.Config.AutoGitSync,
                    plugin.Config.GitPushTarget,
                    ex => Log.Error($"Failed to write note: {ex}"),
                    w => Log.Warn(w));

                response = $"Queued note for 06-Moderation/Moderation-{now:yyyy-MM}.md";
                return true;
            }

            case "sync":
            {
                bool ok = SyncServices.TrySyncGitVault(plugin.ResolvedVaultPath, plugin.Config.GitPushTarget, "chore(vault): manual sync", out string msg);
                response = msg;
                return ok;
            }

            case "scaffold":
                plugin.Exporter.Initialize(autoScaffold: true);
                response = $"Vault structure verified at: {plugin.ResolvedVaultPath}";
                return true;

            default:
                response = "Unknown subcommand. Use: status, export, stats, note, sync, scaffold.";
                return false;
        }
    }
}
