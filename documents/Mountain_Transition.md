# Forest → Mountain Transition and Summit DJ

Wires the Mountain chapter into the island route and finishes its final
challenge on top of the Mountain content delivery.

## How it works

- **Gate:** `ForestToMountain` (`SceneTransicioner`, under the stone arch where
  the Forest Monk stands) has `areaRecordsGate` set to its own `BoxCollider2D`
  and `requiredArea = Forest`. While fewer than three Forest records are
  collected the collider is solid and blocks the arch. When the third Forest
  record is granted, `RecordProgress.Changed` makes it a trigger again.
- **Arch geometry:** `Forest_Guardian_3` stands at `(-35.5, 32.5)`, one cell
  east of the opening, so the arch walkway stays free. The trigger box is
  `1.4 × 1.4` at `(-36.5, 33.5)`, covering the doorway and its front edge.
- **Load:** walking into the open trigger loads `Mountain` at the `FromForest`
  spawn (`Spawn_FromForest` at `(21.5, 4.5)`), with the usual fade and the
  load-once guard. `Mountain.unity` is now enabled in Build Settings.
- **Old Spin (Forest):** `Forest_Guide` has `beachExit` assigned to
  `ForestToMountain`. With three Forest records and the arch open, his last line
  is "The arch is open. Rest, then we'll see what's left up there."
  (`Mountain_Dialogue_Script.md` and `Forest_Dialogue_Script.md` hold the text).
- **Summit DJ:** `Summit_DJ` at `(21.5, 66.5)` uses `BeachRhythmChallenge` with
  `recordId = ""`, `challengeIdOverride = mountain_boss`, and `BeachDialogue`
  with `requiresAllRecords = true`. It stays locked until all nine records are
  collected. A pass clears `FinalBossDefeated` once, shows the success dialogue
  for the current total-star tier (9-14 low, 15-21 medium, 22-27 high), awards
  no tenth record and leaves record/star totals unchanged; later interactions
  use the replay invitation. The player remains at the summit (no credits or
  return-to-start ending yet).
- **Build tools:** `Tools > Vinyl Shores > Build Mountain Content` (re)builds
  the Mountain scene content; `Tools > Vinyl Shores > Build Forest Mountain
  Transition` (re)wires the Forest arch/guide/build settings. Batch validation
  is `MountainContentChecks.RunBatchChecks`, `MountainRouteChecks.RunBatchChecks`
  and `RecordProgressChecks.Run`.

## Files

| File | Change |
| --- | --- |
| `Assets/Scripts/Progress/RecordProgressData.cs`, `RecordProgress.cs` | `AllRecordsCollected`, `FinalBossDefeated`, `MarkFinalBossDefeated()`. |
| `Assets/Scripts/Dialogue/BeachDialogue.cs` | `requiresAllRecords` gate and final-boss replay check. |
| `Assets/Scripts/Rhythm/BeachRhythmChallenge.cs` | `ChallengeId`/`IsFinalBossChallenge`, `mountain_boss` success path with no reward, Mountain return label. |
| `Assets/Scripts/Rhythm/RhythmPrototypeController.cs` | `mountainSong1..3`, `mountainBossSong`, `mountain_boss` mapping and onboarding. |
| `Assets/Scripts/ScenesTransition/SceneTransicioner.cs` | `areaRecordsGate`/`requiredArea` gate and progress subscription. |
| `Assets/Scenes/Forest_Level/Forest.unity` | `ForestToMountain`, `Forest_Guide` arch-open lines + exit, Monk beside the arch. |
| `Assets/Scenes/Mountain_Level/Mountain.unity` | Old Spin, three guardians, `Summit_DJ`, dialogue/record UI. |
| `Assets/Scenes/Prototypes/RhythmPrototype.unity` | Mountain song references. |
| `ProjectSettings/EditorBuildSettings.asset` | `Mountain.unity` enabled. |
| `Assets/Editor/MountainContentBuilder.cs`, `ForestMountainTransitionBuilder.cs` | Scene wiring tools. |
| `Assets/Editor/MountainContentChecks.cs`, `RecordProgressChecks.cs` | Automated validation. |

## Manual test (Unity 6000.3.12f1)

| # | Steps | Expected |
| --- | --- | --- |
| 1 | Play `Forest.unity` with 0 Forest records. Walk north to the stone arch past the Monk. | Solid blocker at the arch; no scene load. |
| 2 | Collect 1 then 2 Forest records, return to the arch. | Still blocked; Old Spin keeps the "We climb when you are ready" line. |
| 3 | Fail a challenge, then replay a won one. Try the arch. | Still blocked; nothing changes. |
| 4 | Beat the Monk and collect `forest_3` (1 star is enough). | Arch collider becomes a trigger; Old Spin's last line becomes "The arch is open. Rest, then we'll see what's left up there." |
| 5 | Walk north into the arch. | `Mountain` loads once with the fade; player starts at `(21.5, 4.5)` beside Old Spin. Console: `[Scene transition] Loading Mountain at 'FromForest'. Records kept in session: 6/9.` |
| 6 | In `Mountain.unity`, collect all three Mountain records. | `9/9` records and `9/27` stars; Mountain complete. |
| 7 | Talk to the Summit DJ before all nine records (test on a fresh Play session). | Locked lines; the `mountain_boss` challenge does not start. |
| 8 | Talk to the Summit DJ with all nine records. | First invitation plays, then the four-lane `Summit_Boss` challenge opens. |
| 9 | Fail the boss challenge. | Failure lines; no record or star changes. |
| 10 | Pass the boss challenge. | Success lines for the matching 9-14 / 15-21 / 22-27 star tier play; records and stars stay unchanged; DJ now uses replay lines on interaction. |
| 11 | Replay the boss challenge. | Replay works with no additional record/star rewards. |
| 12 | Confirm Console has no errors. | Clean run. |
