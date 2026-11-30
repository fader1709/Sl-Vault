# ObsidianChronicle

EXILED 9.15+ plugin for SCP: Secret Laboratory by `fade`. Writes round logs, player career stats, and moderation events as Markdown files for Obsidian.

## What it writes

- `04-Rounds/` — Round summary (winner, duration, kills, escapes, generator count, warhead/decontamination state, MVPs, cause breakdown, player K/D table, and timeline).
- `05-Players/` — Per-player career pages updated after each round, backed by `_data/players.tsv`.
- `06-Moderation/` — Monthly logs for bans, kicks, and manual `obsidian note` entries.
- `Server Status.md` — Latest round pointer and totals (embedded by `Dashboard.md`).

All disk writes run on a background queue and flush on `OnDisabled()`. If `vault_path` points to an empty folder and `auto_scaffold_vault` is enabled, the plugin creates the folder structure and default reference notes on startup.

## Install

1. Download `ObsidianChronicle.dll` from [Releases](../../releases).
2. Drop it into `%AppData%\EXILED\Plugins\` (Windows) or `~/.config/EXILED/Plugins/` (Linux).
3. Start the server once, set `vault_path` under `obsidian_chronicle` in your EXILED config, and restart.
4. Open that folder in Obsidian (**Open folder as vault**). You can also use the starter `ObsidianVault/` folder in this repo.

## Commands

RemoteAdmin and server console (alias: `obs`):

- `obsidian status` — Prints the vault path, active round counters, and tracked player count.
- `obsidian export` — Exports the current round right away.
- `obsidian stats <player>` — Shows a player's career stats in the console.
- `obsidian note <text>` — Adds a timestamped note to the current monthly moderation file.
- `obsidian scaffold` — Recreates missing vault folders and reference pages.

## Config

```yaml
obsidian_chronicle:
  is_enabled: true
  debug: false
  vault_path: ''
  server_name: 'SCP-SL Community Server'
  auto_scaffold_vault: true
  track_damage: true
  track_kills: true
  track_escapes: true
  track_waves: true
  track_warhead: true
  track_generators: true
  track_moderation: true
  update_player_profiles: true
  update_server_status: true
  anonymize_user_ids: false
  max_timeline_entries: 150
  minimum_round_seconds_to_export: 30
```

## Build

Copy the server/EXILED assemblies listed in `ObsidianChronicle/References/README.md` into `ObsidianChronicle/References/`, or pass `-p:EXILED_REFERENCES`:

```powershell
dotnet build .\ObsidianChronicle.sln -c Release
```
