# ObsidianChronicle

EXILED 9.15+ plugin for SCP: Secret Laboratory by `fade`. Exports round logs, player career stats, moderation events, JSON snapshots, and optional Discord webhooks into an Obsidian vault. 

![Obsidian Graph View](assets/graph-view.png)

## What it writes

- `04-Rounds/` — Round summary (winner, duration, kills, escapes, generator count, peak players, avg/min TPS, warhead/decontamination state, MVPs, cause breakdown, player K/D table, and timeline).
- `05-Players/` — Per-player career pages updated after each round, backed by `_data/players.tsv`.
- `06-Moderation/` — Monthly logs for bans, kicks, and manual `obsidian note` entries.
- `_data/latest_round.json` — Machine-readable snapshot of the latest round for bots or web panels.
- `Server Status.md` — Latest round pointer and totals (embedded by `Dashboard.md`).

All disk writes, Discord webhooks, and optional Git pushes run on a background worker queue and flush on `OnDisabled()`. If `vault_path` points to an empty folder and `auto_scaffold_vault` is enabled, the plugin creates the folder structure and default reference notes on startup.

Do Not Track (`DoNotTrack`) is respected by default (`respect_do_not_track: true`, CSG 8.3): players with DNT enabled are omitted from round tables, career profiles, JSON exports, and Discord webhooks, and any prior stored profile is deleted when they join with DNT enabled.

<details>
<summary>Generated Round Note Format (<code>04-Rounds/Round-YYYY-MM-DD_HH-mm.md</code>)</summary>

```markdown
---
round_id: "Round-2026-12-10_22-45"
date: "2026-12-10 22:54"
server_name: "SCP-SL Community Server"
duration_seconds: 540
winner: "FacilityForces"
total_kills: 18
scp_kills: 3
escapes: 2
generators_activated: 2
peak_players: 22
avg_tps: 59.4
min_tps: 49.1
warhead_detonated: false
decontamination_started: true
tags:
  - round
---

## Summary
| Metric | Value |
| :--- | :--- |
| Server | `SCP-SL Community Server` |
| Winner | `FacilityForces` |
| Duration | `09:00` (`540s`) |
| Total Kills | `18` (`3` SCP kills) |
| Escapes | `2` |
| [[03-Reference/Items/Generators|Generators Activated]] | `2` |
| Peak Players | `22` |
| Server TPS (Avg / Min) | `59.4 / 49.1` |
```

</details>

## Install

1. Download `ObsidianChronicle.dll` from [Releases](../../releases).
2. Drop it into `%AppData%\EXILED\Plugins\` (Windows) or `~/.config/EXILED/Plugins/` (Linux).
3. Start the server once, configure `vault_path` (and optional webhook/sync settings) under `obsidian_chronicle`, and restart.
4. Open that folder in Obsidian (**Open folder as vault**). You can also use the starter `ObsidianVault/` folder in this repo.

## Commands

RemoteAdmin and server console (alias: `obs`):

- `obsidian status` — Prints the vault path, active round counters, tracked player count, and `AutoGitSync` status.
- `obsidian export` — Exports the current round right away.
- `obsidian stats <player>` — Shows a player's career stats in the console.
- `obsidian note <text>` — Adds a timestamped note to the current monthly moderation file (and moderation webhook if set).
- `obsidian sync` — Manually runs `git add / commit / push` on `vault_path`.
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
  track_performance: true
  track_moderation: true
  update_player_profiles: true
  update_server_status: true
  export_latest_round_json: true
  discord_webhook_url: ''
  moderation_webhook_url: ''
  auto_git_sync: false
  git_push_target: ''
  respect_do_not_track: true
  anonymize_user_ids: false
  max_timeline_entries: 150
  minimum_round_seconds_to_export: 30
```

## Build

Copy the server/EXILED assemblies listed in `ObsidianChronicle/References/README.md` into `ObsidianChronicle/References/`, or pass `-p:EXILED_REFERENCES`:

```powershell
dotnet build .\ObsidianChronicle.sln -c Release
```
