# Beach Exit

Finishes the Beach chapter on top of PR #17 (Beach -> Forest transition) and
`63c73ad` (exit locked by Beach records). Owner: Aitor.

## How it works

- **Gate:** `BeachToForest` (`SceneTransicioner`, under the stone arch) has
  `beachRecordsGate` set to its own `BoxCollider2D`. While
  `RecordProgress.IsAreaComplete(IslandArea.Beach)` is false the collider is
  solid and blocks the arch. When the third Beach record is granted,
  `RecordProgress.Changed` makes it a trigger again, so walking into it loads
  `Forest` at the `FromBeach` spawn. Failures and replays never grant a record,
  so they never change the gate.
- **Load once:** `SceneTransicioner` ignores further trigger contacts after the
  first load request and logs
  `[Scene transition] Loading Forest at 'FromBeach'. Records kept in session: N/9.`
- **Records kept:** `RecordProgress` is a static session object (no GameObject),
  so the collected records survive loading `Forest` and coming back.
- **Old Spin:** `BeachDialogue` has `beachCompleteGateOpen` and a `beachExit`
  reference (Old-Spin -> `BeachToForest`). With three records and the exit open,
  his last line is "The gate is open. Rest, then we'll see what else is out
  there." (Beach_Dialogue_Script.md, "Beach complete, gate open"). If the exit is
  not open or not assigned he keeps the "Rest first..." variant.
  `SceneTransicioner.IsOpen` exposes the exit state.

## Files

| File | Change |
| --- | --- |
| `Assets/Scripts/ScenesTransition/SceneTransicioner.cs` | `IsOpen`, load-once guard, transition log. |
| `Assets/Scripts/Dialogue/BeachDialogue.cs` | `beachCompleteGateOpen` + `beachExit`; gate-open lines when the exit is open. |
| `Assets/Scenes/Beach_Level/Beach.unity` | Old Spin: gate-open lines and `beachExit` = `BeachToForest`. |
| `Assets/Editor/BeachExitDebug.cs` | Play Mode menu to grant the next Beach record with 1 star. |

## Manual test (Unity 6000.3.12f1)

Debug shortcut (Play Mode only): **Tools > Vinyl Shores > Debug > Grant Next
Beach Record (1 star)**. It uses the same `RecordProgress.ReportChallengeResult`
call as the rhythm challenges.

| # | Steps | Expected |
| --- | --- | --- |
| 1 | Play `Beach.unity`. Walk north through the arch above `Gate_Guardian`. | Blocked at 0 records. No scene load. |
| 2 | Grant 1, then 2 records. Try the arch after each. | Still blocked. |
| 3 | Fail a challenge, then replay a won one. Try the arch. | Still blocked; nothing changes. |
| 4 | Talk to Old Spin. | Hint for the next record. |
| 5 | Grant the third record (or win the third challenge, 1 star is enough). | Arch passable. |
| 6 | Talk to Old Spin. | Last line: "The gate is open. Rest, then we'll see what else is out there." |
| 7 | Walk through the arch. | `Forest` loads once, player at the `FromBeach` spawn. Console: one `[Scene transition] Loading Forest at 'FromBeach'. Records kept in session: 3/9.` HUD still shows the records. |
| 8 | Go back to the Beach (Forest -> Beach exit). | Records still 3/3, arch still open, Old Spin keeps the gate-open line. |
| 9 | Full run without the debug menu (three real challenges). | Same as 5-8. No Console errors. |
