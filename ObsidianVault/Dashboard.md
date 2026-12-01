---
title: "Server Vault"
author: fade
cssclasses:
  - scpsl-dashboard
tags:
  - index
---

# ObsidianChronicle Vault

![[Server Status]]

## Sections
- [[04-Rounds/Round-Archive|Round Archive]]
- [[05-Players/Player-Profiles|Player Profiles]]
- [[06-Moderation/Moderation-Index|Moderation & Staff Notes]]
- [[03-Reference/SCP-SL-Reference|SCP:SL Reference]]

## Dataview (Optional)

```dataview
TABLE winner AS "Winner", duration_seconds AS "Duration (s)", total_kills AS "Kills", escapes AS "Escapes", generators_activated AS "Generators"
FROM "04-Rounds"
WHERE file.name != "Round-Archive"
SORT date DESC
LIMIT 15
```

```dataview
TABLE kills AS "Kills", deaths AS "Deaths", kd_ratio AS "K/D", scp_kills AS "SCP Kills", mvp_count AS "MVPs", total_damage AS "Damage"
FROM "05-Players"
WHERE file.name != "Player-Profiles"
SORT kills DESC
LIMIT 15
```
