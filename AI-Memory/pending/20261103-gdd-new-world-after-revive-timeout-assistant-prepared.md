# Assistant reply prepared — New World after revival timeout

- project_id: zimbo-exe
- role: assistant
- event_type: message.prepared
- source: visible current conversation
- date_observed: 2026-11-03
- capture_status: partial (not host-confirmed final)
- related_user_message: AI-Memory/pending/20261103-gdd-new-world-after-revive-timeout-user.md
- gdd_commit: c8e84abf0f772fa7002b05cd162f51986e786d2c
- context_commit: 44797b502ca767d9d0946f3d15cfdd10777a4d36

## Reply content

GDD — Confirmed option A. When five real-time seconds expire without using coins to revive, the previous run ends; the game creates a fully new World, not a reset version of the old map. Player starts again with new-run progression, without carrying level, XP, upgrades, money, inventory, equipment, buildings, crafting, card choices, or old World changes. The World-start rules already approved remain in force: 06:00 on 01/01/2050 and hand-authored chunk prefabs arranged by seed. If paid revival succeeds in time, remain in the existing World at the death location with 50% MaxHP and retained equipment. GDD and Context saved and verified on ai-context via commits listed above. No Unity implementation or main branch change.

## Next unresolved GDD question

When the new World is created automatically after the time limit, what happens to the old World's Save file?
A. Delete or replace that particular World's Save (permadeath for the run).
B. Keep the former World Save but start a new separate World.
C. Other or undecided.

Do not decide this storage behavior without the user's response.
