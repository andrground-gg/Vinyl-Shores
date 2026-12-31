# Mountain Dialogue Script

Approved dialogue content for Old Spin, the three Mountain guardians and the
Summit DJ of the Mountain chapter (`Assets/Scenes/Mountain_Level/Mountain.unity`).
This document is the source of truth for the text; it does not describe code.

## Status

`Mountain.unity` now contains Old Spin, the three sequential record guardians
(`Mountain_Guardian_1..3`) and the Summit DJ (`Summit_DJ` at the `Summit_DJ`
marker `(21.5, 66.5)`), each wired to `BeachDialogue`, the shared dialogue/record
UI with the Mountains theme and their temporary four-lane song
(`MountainSong1..3`, `MountainBossSong`). The automated route, content and
record-progress checks pass. Manual Play Mode walk-throughs of the full
guide/guardian and DJ loops are still pending.

The Forest → Mountain transition is wired under the Forest stone arch
(`ForestToMountain`): it unlocks with all three Forest records, targets the
`FromForest` spawn and `Mountain` is now in Build Settings. See
`documents/Mountain_Transition.md`. The Summit DJ's post-victory dialogue now
uses three total-star tiers (9-14 low, 15-21 medium, 22-27 high). Credits and a
return-to-start ending remain follow-up decisions; the post-boss state is the
tier-specific success dialogue followed by the replay invitation on the
summit.

## Scope

- Content only. No new map, tilemap, collision, input or dialogue-framework
  changes. Mountain reuses `BeachDialogue`, `BeachRhythmChallenge` and
  `DialogueAppearance` with `area = Mountain`.
- The five stationary NPCs are Old Spin, three guardians and the Summit DJ.
  There are no separate vinyl objects in the route.
- The three Mountain records belong to the three guardians in order:
  `mountain_1` (Cavegirl), `mountain_2` (Caveman), `mountain_3` (Mountain Monk).
- The Summit DJ is a separate tenth challenge (`mountain_boss`). It never
  awards a tenth record and is excluded from the record and star totals.
- Every line is English, one or two short sentences, and fits the existing
  `DialogueUI` panel.
- Temporary songs until dedicated Mountain tracks exist:
  - `MountainSong1` = `23 - Road`
  - `MountainSong2` = `30 - Ruins`
  - `MountainSong3` = `19 - Ascension`
  - Summit DJ (`MountainBossSong`) = `24 - Final Area`

## Speakers

| Speaker field | Character | Scene object | Sprite | Portrait |
| --- | --- | --- | --- | --- |
| `Old Spin` | Old Spin | `Old-Spin` | `BeachCharacters/OldMan2_0` | `OldMan2Portrait` |
| `Boy` | Player | `Player` | existing | `BoyPortrait` (presentation automatic) |
| `Cavegirl` | Record guardian 1 | `Mountain_Guardian_1` | `MountainCharacters/Cavegirl_0` | `CavegirlPortrait` |
| `Caveman` | Record guardian 2 | `Mountain_Guardian_2` | `MountainCharacters/Caveman_0` | `CavemanPortrait` |
| `Mountain Monk` | Record guardian 3 | `Mountain_Guardian_3` | `MountainCharacters/Monk2_0` | `Monk2Portrait` |
| `Summit DJ` | Final boss | `Summit_DJ` | `MountainCharacters/Inspector_0` | `InspectorPortrait` |

## Voices

| Character | Tone | Vocabulary |
| --- | --- | --- |
| Old Spin | Old, warm, tired, poetic. Short sentences. Moved by the records. | "child", "the mountain", "the summit", "long ago" |
| Boy | Young, polite, curious. | "It's colder up here.", "One more?" |
| Cavegirl | Direct, playful, steady. | "steady pulse", "four lanes", "the cave walls" |
| Caveman | Slow, blunt, encouraging. | "heavy", "stone", "the cliff" |
| Mountain Monk | Quiet, calm, deliberate. | "breathe", "the wind", "the summit" |
| Summit DJ | Warm, confident, theatrical. | "the summit", "the mix", "the final set", "Old Spin's album" |

## Story rules

- Old Spin counts only the records that are back: Seven, Eight, Nine. He never
  says how many are left, and never reveals a total before the album is whole.
- Old Spin remembers fragments one record at a time. Each hint names the guardian
  and one route with real Mountain landmarks.
- Hints use the Mountain route from the entrance:
  - Record 1 (`mountain_1`): north from the entrance, first clearing on the left
    (Cavegirl at `(15.5, 17.5)`).
  - Record 2 (`mountain_2`): east from the first clearing, then climb the right
    side to the wide clearing on the right (Caveman at `(29.5, 31.5)`).
  - Record 3 (`mountain_3`): west across the middle corridor, then climb the left
    side to the high clearing on the left (Mountain Monk at `(12.5, 47.5)`).
- Guardians are strictly sequential: Cavegirl is open from the start, Caveman
  requires `mountain_1`, Mountain Monk requires `mountain_2`.
- Ordinary dialogue never grants a record and never fakes a success. Success
  lines play only after a real rhythm success.
- Stars never change hints or gate access. Stars only vary the final Summit DJ
  dialogue after the boss is beaten.
- The Summit DJ only opens the final challenge with all nine records. The
  post-victory line is selected from `TotalBestStars` out of 27:
  - Low: 9-14 stars.
  - Medium: 15-21 stars.
  - High: 22-27 stars.
  The boss itself never adds stars or changes the tier.
- The final boss awards no tenth record. Beating it does not change
  `RecordProgress` record or star totals.

### Landmark reference

| Record | Landmark in the scene | Guardian |
| --- | --- | --- |
| 1 | First clearing on the left after the entrance corridor | `Mountain_Guardian_1` `(Cavegirl)` at `(15.5, 17.5)` |
| 2 | Wide clearing on the right, up the east/right corridor | `Mountain_Guardian_2` `(Caveman)` at `(29.5, 31.5)` |
| 3 | High clearing on the left, up the west/left corridor | `Mountain_Guardian_3` `(Mountain Monk)` at `(12.5, 47.5)` |
| Final | Snowy summit arena | `Summit_DJ` at `(21.5, 66.5)` |

Old Spin stands at the entrance beside `Spawn_FromForest`, at cell `(23, 4)` →
`(23.5, 4.5)`, two cells east of the player's start `(21.5, 4.5)`.

## Old Spin

### First conversation (0 Mountain records)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | We made it, child. Look how far the path climbs. |
| 2 | Boy | It's colder up here. But the air is clear. |
| 3 | Old Spin | One of the last songs came back to me on the climb. A cavegirl drummed it on the stone. |
| 4 | Old Spin | Take the path up from here and look for the first clearing on the left. |

Subsequent interactions use the repeat hint until another record is collected.

### Repeat hint 1 (0 Mountain records, introduction already seen)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The first mountain song was with the cavegirl. |
| 2 | Old Spin | Up the path, first clearing on the left. |

### After record 1 (1 Mountain record)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | Seven. Seven songs back, and the mountain is answering. |
| 2 | Old Spin | The next one I wrote with a caveman. He beat it out on the cliff face. |
| 3 | Old Spin | Follow the path east from the first clearing, then climb to the wide clearing on the right. |

### Repeat hint 2 (1 Mountain record)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The next song was with the caveman. |
| 2 | Old Spin | East from the first clearing, then climb to the wide clearing on the right. |

### After record 2 (2 Mountain records)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | Eight. Eight songs, home again. |
| 2 | Boy | One more? |
| 3 | Old Spin | One more. I wrote it with a quiet monk, high on the mountain. |
| 4 | Old Spin | Follow the path west, then climb to the high clearing on the left. |

### Repeat hint 3 (2 Mountain records)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The last mountain record is with the monk. |
| 2 | Old Spin | Follow the path west, then climb to the high clearing on the left. |

### Mountain complete (3 Mountain records)

Field `beachComplete` on the guide.

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | Nine. Nine songs, back in the album. |
| 2 | Boy | Then the record is complete. |
| 3 | Old Spin | Not quite. Listen... someone is still playing at the summit. |
| 4 | Old Spin | Rest first, child. Then climb to the top. |

## Cavegirl (record 1, `mountain_1`)

### First greeting and challenge invitation

| # | Line |
| --- | --- |
| 1 | You climbed all this way for an old song? Good. |
| 2 | Old Spin and I beat this one out on the cave walls. |
| 3 | Keep four lanes moving and the record is yours. |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | Back for another round? Good. The mountain likes a steady pulse. |
| 2 | Four lanes, no slipping. Ready? |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | Not yet. The beat rolled away down the slope. |
| 2 | Shake out your hands and try again. |

### Success

| # | Line |
| --- | --- |
| 1 | There it is. Strong and steady. |
| 2 | Take the first mountain record. Tell Old Spin the peaks still sing. |

### Replay (record 1 already collected)

| # | Line |
| --- | --- |
| 1 | You already carry that song. |
| 2 | Play it again if you want a cleaner run. |

### Locked by sequence

None. Cavegirl is open from the start.

## Caveman (record 2, `mountain_2`)

### Locked by sequence (record 1 not collected)

| # | Line |
| --- | --- |
| 1 | The cavegirl's song comes first. Her clearing is below. |
| 2 | The mountain only opens one door at a time. |

### First greeting and challenge invitation

| # | Line |
| --- | --- |
| 1 | You have the first song. I can feel its echo. |
| 2 | Old Spin and I pounded this one out beneath the cliff. |
| 3 | Keep your pace through the holds and it is yours. |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | The rhythm is still warm. Ready to carry it higher? |
| 2 | Hold the long notes. Do not let go too soon. |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | You let go too early, or not early enough. |
| 2 | Breathe. The cliff is not going anywhere. |

### Success

| # | Line |
| --- | --- |
| 1 | Heavy and sure. Like stone. |
| 2 | Take the second mountain record. One more waits above. |

### Replay (record 2 already collected)

| # | Line |
| --- | --- |
| 1 | You already earned this one. |
| 2 | Another round? Let us see a cleaner climb. |

## Mountain Monk (record 3, `mountain_3`)

### Locked by sequence (record 2 not collected)

| # | Line |
| --- | --- |
| 1 | The caveman's song must be returned first. |
| 2 | Climb back down. The order matters. |

### First greeting and challenge invitation

| # | Line |
| --- | --- |
| 1 | You carry two mountain songs. The air is thin here. |
| 2 | Old Spin and I wrote this one with nothing but wind and a slow drum. |
| 3 | Use every lane you have learned. The record will follow. |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | You return to the high clearing. Good. |
| 2 | Steady breath, steady hands. |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | The wind took your rhythm. Listen for it again. |
| 2 | Rest. Then climb the pattern once more. |

### Success

| # | Line |
| --- | --- |
| 1 | All three mountain songs are awake. |
| 2 | Take the last record to Old Spin. Then go to the summit. |

### Replay (record 3 already collected)

| # | Line |
| --- | --- |
| 1 | The mountain record is already yours. |
| 2 | Climb it again, if you wish. The summit is waiting. |

## Summit DJ (final challenge, `mountain_boss`)

Wired in `Mountain.unity` as `Summit_DJ` with `BeachRhythmChallenge` set to
`challengeIdOverride = mountain_boss` and an empty `recordId`, plus
`BeachDialogue` with `requiresAllRecords = true`. After the first victory, the
success dialogue is selected from `TotalBestStars` out of 27: 9-14 (low),
15-21 (medium) or 22-27 (high). Replays after clearing use the replay lines.

### Locked by progress (fewer than 9 records)

| # | Line |
| --- | --- |
| 1 | Not yet. Nine songs have to come home before the final set. |
| 2 | Bring the whole album to the summit, then we'll talk. |

### First greeting and final invitation (all 9 records)

| # | Line |
| --- | --- |
| 1 | You brought all nine records to the top of the mountain. |
| 2 | Old Spin's album, whole again. I've been waiting to hear it finished. |
| 3 | One last set, no record on the line. Just the summit, the speakers, and you. |
| 4 | Think you can keep up with the final mix? |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | The summit is still warm. Ready for another set? |
| 2 | Same rules: all four lanes, no record on the line. |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | The mix slipped away. Shake it off and climb back to the decks. |
| 2 | One more try. The summit isn't going anywhere. |

### Success: low tier (9-14 total best stars)

| # | Line |
| --- | --- |
| 1 | That's it! Every record, every beat, all the way to the top. |
| 2 | Old Spin's album is whole again. Listen to the mountain sing. |

### Success: medium tier (15-21 total best stars)

| # | Line |
| --- | --- |
| 1 | That's it! Every record is home, and the summit is glowing. |
| 2 | Old Spin's album is whole again, and its songs carry across the peaks. |

### Success: high tier (22-27 total best stars)

| # | Line |
| --- | --- |
| 1 | You didn't just finish the album. You made it shine. |
| 2 | Every record, every star, all the way to the top. The summit will remember this set. |

### Replay (final challenge already beaten)

| # | Line |
| --- | --- |
| 1 | The summit already knows your name. |
| 2 | One more set? The crowd up here never gets tired. |

## Notes for reviewers

Intentional decisions and open follow-up items:

- **Temporary Mountain music.** The four songs use existing Ninja Adventure
  tracks (`23 - Road`, `30 - Ruins`, `19 - Ascension`, `24 - Final Area`) and
  four-lane charts. Each song is a standalone `RhythmSong` asset so dedicated
  tracks can replace the `track` reference later without touching scenes or
  code.
- **Temp art copies.** `Cavegirl`, `Caveman`, `Monk2` and `Inspector` sprite
  sheets and facesets are copied under `Assets/Sprites/MountainCharacters/` and
  `Assets/Art/Dialogue/*Portrait.png` so they have stable assets for NPC prefab
  overrides and dialogue portraits.
- **All three guardian loops and the Summit DJ are wired now.** Although the
  first delivery only required the Cavegirl vertical, the same builder/config
  also wires Caveman, Mountain Monk, the Summit DJ, their songs and the three
  HUD slots. The Forest → Mountain transition is also wired
  (`ForestToMountain` under the Forest stone arch).
- **No count of records left.** Old Spin says "Seven", "Eight" and "Nine" only
  when those records are actually back; the completion lines confirm the album
  is whole only after the third Mountain record.
- **DJ star tiers.** Nine collected records always imply at least nine total
  stars, so the low tier starts at 9/27. The tiers are 9-14 (low), 15-21
  (medium) and 22-27 (high); higher best-star totals are never required to
  unlock the boss.
- **Final boss outcome.** Beating `mountain_boss` marks `FinalBossDefeated`
  once, shows the success dialogue for the current total-star tier and awards
  no record or stars. The player stays at the summit and the DJ switches to the
  replay invitation. Credits or a return-to-start ending are not implemented
  yet; this is the follow-up ending decision.

## Checklist

- Check line wrapping and movement lock when dialogue opens and closes.
- Check Old Spin's three hints, repeat hints and completion lines.
- Check sequence locks on Caveman and Mountain Monk.
- Check failure/retry, first success with record reward, replay and HUD for all
  three guardians.
- Check four-lane onboarding, holds and paired notes in the temporary songs.
- Follow the three hints with the map only and reach each guardian in order.
- Check the Summit DJ stays locked before all nine records, opens the
  `Summit_Boss` challenge at nine, shows the matching 9-14 / 15-21 / 22-27
  success lines on a first pass, switches to the replay lines afterwards and
  never changes record or star totals.
- Check the Forest stone arch stays closed before all three Forest records,
  opens on the third one, shows Old Spin's arch-open line and loads Mountain at
  `FromForest`.
- Follow-up: credits and the return-to-start ending decision.
