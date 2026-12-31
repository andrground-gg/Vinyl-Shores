# Forest Dialogue Script

Approved dialogue content for the four stationary NPCs of the Forest chapter
(`Assets/Scenes/Forest_Level/Forest.unity`). This document is the source of
truth for the text; it does not describe code.

## Status

`ForestNPCTest.unity` uses these lines for the four Forest NPCs and was
checked in Play Mode. `BeachDialogue` selects Old Spin's hints from Forest
record progress (`Area = Forest`) and the guardian invitations from
`requiredRecord` and the guardian's record. A first win or a failed attempt
before collection shows the guardian response on return to the map.

`Forest.unity` now wires the same four NPCs and the arch-open variant. The
stone arch at the end of the path contains `ForestToMountain`, which stays
closed until all three Forest records are collected and then loads `Mountain`
at the `FromForest` spawn. `Forest_Guide` has `beachExit` assigned to it, so
Old Spin uses the arch-open line once the exit is open. See
`documents/Mountain_Transition.md`.

## Scope

- Content only. No new map, tilemap, collision, input or dialogue-framework
  changes. The only code change is the `area` field on `BeachDialogue`
  (default `Beach`, Beach unchanged).
- The four NPCs stay stationary: the guide and three guardians.
- The three records belong to the three guardians. There are no separate vinyl
  objects in the scene.
- Every line is English, one or two short sentences, and must fit the existing
  `DialogueUI` panel. Wrapping was checked in Play Mode in `ForestNPCTest`.

## Speakers

| Speaker field | Character | Scene object (test scene) | Placeholder in `Forest.unity` | Sprite | Portrait |
| --- | --- | --- | --- | --- | --- |
| `Old Spin` | Old Spin | `Forest_Guide` | `Old-Spin` | `BeachCharacters/OldMan2_0` | OldMan2 Faceset |
| `Boy` | Player | `Player` | `Player` | existing | stays empty |
| `Hunter` | Record guardian 1 | `Forest_Guardian_1` | `Tree_Guardian` | `ForestCharacters/ManGreen_0` | ManGreen Faceset |
| `Old Woman` | Record guardian 2 | `Forest_Guardian_2` | none yet | `ForestCharacters/OldWoman_0` | OldWoman Faceset |
| `Monk` | Record guardian 3 | `Forest_Guardian_3` | `Gate_Guardian` | `ForestCharacters/Monk_0` | Monk Faceset |

## Voices

| Character | Tone | Vocabulary |
| --- | --- | --- |
| Old Spin | Old, warm, tired, poetic. Short sentences. Moved by the records. | "child", "the trees", "the woods", "long ago" |
| Boy | Young, polite, curious. | "Did you write songs here too?", "Do you remember any more?" |
| Hunter | Calm outdoorsman, dry, a little proud. | "stranger", "my pace", "the deer", "clean shots" |
| Old Woman | Grumpy, teasing grandmother, fond of Old Spin underneath. | "dear", "Hmph", "that old fool", "my patience" |
| Monk | Quiet, slow, gentle, few words. | "Sit. Breathe.", "a calm heart", "patiently", "return" |

## Story rules

- Old Spin still does **not** know how many records exist. He never announces
  a total or how many are left. He counts only the records that are back.
- Old Spin remembers fragments one record at a time, like on the beach. Each
  hint names the person he wrote the song with and one route with landmarks.
- Hints use the real Forest landmarks, on one linear route from the entrance:
  - Record 1: north into the meadow, the big lone tree inside the loop of the
    path.
  - Record 2: over the wooden bridge, then the winding path west to the mossy
    stone hut.
  - Record 3: north past the hut, to the stone arch at the end of the path.
- Ordinary dialogue never grants a record and never fakes a success. Success
  lines play only after a real rhythm success.
- Stars never change the hint and never unlock access.
- The Old Woman requires `forest_1`. The Monk requires `forest_2`. The Hunter
  is open from the start.

### Landmark reference

Checked against the Forest tilemaps and walked in Play Mode in
`ForestNPCTest`:

| Record | Landmark in the scene | Guardian |
| --- | --- | --- |
| 1 | Big lone tree inside the square loop of the path, right meadow | `Forest_Guardian_1` at `(1.5, 6.5)` |
| 2 | Mossy stone hut on the winding path west of the river (`ForestToShack`), beside the door | `Forest_Guardian_2` at `(-33, 11)` |
| 3 | Stone arch with fences at the north end of the winding path, top left | `Forest_Guardian_3` at `(-35.5, 32.5)`, beside the arch opening |

Old Spin stands at the entrance, beside the right stone pillar next to
`Spawn_From_Beach`, at `(x, y)`.

The Old Woman stands outside the hut, not inside `Shack.unity`, so the whole
route stays in one scene. Her position keeps the door trigger free.

## Old Spin

### First conversation (0 Forest records)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The forest. I haven't walked here in years. |
| 2 | Boy | Did you write songs here too? |
| 3 | Old Spin | More than I'd like to admit. The trees were good listeners. |
| 4 | Old Spin | One of them I wrote with the hunter. He tapped the beat on his bow. |
| 5 | Old Spin | Follow the path north into the meadow. He camps by the big lone tree, where the path loops around. |

Subsequent interactions use the repeat hint until another record is collected.

### Repeat hint 1 (0 Forest records, introduction already seen)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The first forest song was with the hunter. |
| 2 | Old Spin | North into the meadow, by the big tree inside the loop of the path. |

### After record 1 (1 Forest record)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | Four. The album is coming back to me, piece by piece. |
| 2 | Old Spin | There's another... an old woman hummed it to me in her hut. |
| 3 | Old Spin | Cross the wooden bridge over the river, then follow the winding path west to the mossy stone hut. |
| 4 | Old Spin | She's stubborn. Be patient with her. |

### Repeat hint 2 (1 Forest record)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The next one was with the old woman. |
| 2 | Old Spin | Over the wooden bridge, then the winding path to the mossy stone hut. |

### After record 2 (2 Forest records)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | Five. Five of them, home again. |
| 2 | Old Spin | One more... I wrote it with a quiet monk. He sat with me for days. |
| 3 | Old Spin | Keep following the path north, past the hut, to the stone arch at the end of the forest. |

### Repeat hint 3 (2 Forest records)

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | The last one I remember was with the monk. |
| 2 | Old Spin | North past the hut, to the stone arch at the end of the path. |

### Forest complete (3 Forest records)

Field `beachComplete` on the guide.

| # | Speaker | Line |
| --- | --- | --- |
| 1 | Old Spin | Six. Six songs back from the shore and the trees. |
| 2 | Boy | Do you remember any more? |
| 3 | Old Spin | Up the mountain, maybe. I think I left the hardest songs up there. |
| 4 | Old Spin | Rest, child. We climb when you're ready. |

### Forest complete, arch open (3 Forest records, next area unlocked)

Same lines 1-3, with the last line replaced:

| # | Speaker | Line |
| --- | --- | --- |
| 4 | Old Spin | The arch is open. Rest, then we'll see what's left up there. |

## Hunter (record 1)

### First greeting and challenge invitation

| # | Line |
| --- | --- |
| 1 | Easy, stranger. Old Spin sent you? He used to drum on my bow. |
| 2 | His record has hung by my camp for years. |
| 3 | Match my beat and it's yours. |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | Back again? Ready to keep my pace? |
| 2 | Hit the beat and the record is yours. |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | Too slow. The deer would have bolted. |
| 2 | Catch your breath and try again. |

### Success

| # | Line |
| --- | --- |
| 1 | Clean shots, every one. Take the record. |
| 2 | Tell the old man the forest still remembers him. |

### Replay (record 1 already collected)

| # | Line |
| --- | --- |
| 1 | You already have it, stranger. |
| 2 | One more round, for the sport? |

## Old Woman (record 2)

### First greeting and challenge invitation

| # | Line |
| --- | --- |
| 1 | Well, well. Old Spin's little helper, is it? |
| 2 | He hummed this song in my hut, then forgot it here. |
| 3 | Show me you've got the rhythm, and I'll give it back. |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | Back so soon? Good. My patience is short. |
| 2 | Play it right and it's yours. |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | Ha! Not even close, dear. |
| 2 | Again. I've got all day. |

### Success

| # | Line |
| --- | --- |
| 1 | Not bad at all. Here, take it. |
| 2 | Tell that old fool he still owes me a visit. |

### Replay (record 2 already collected)

| # | Line |
| --- | --- |
| 1 | You already took it, dear. |
| 2 | Want to play an old woman's song again? |

### Locked by sequence (record 1 not collected)

| # | Line |
| --- | --- |
| 1 | Hmph. Not yet, dear. The hunter's song comes first. |
| 2 | Old Spin always did things in order. |

## Monk (record 3)

### First greeting and challenge invitation

| # | Line |
| --- | --- |
| 1 | Sit. Breathe. Old Spin wrote here once, under this arch. |
| 2 | His record rests with me. It has waited patiently. |
| 3 | Play with a calm heart and it is yours. |

### Repeat invitation

| # | Line |
| --- | --- |
| 1 | You return. Breathe first. |
| 2 | Then play. |

### Failure and retry

| # | Line |
| --- | --- |
| 1 | Your heart is racing. The rhythm can hear it. |
| 2 | Sit a while, then try again. |

### Success

| # | Line |
| --- | --- |
| 1 | Calm and steady. The last forest record is yours. |
| 2 | Tell Old Spin the woods are singing again. |

### Replay (record 3 already collected)

| # | Line |
| --- | --- |
| 1 | The record is already yours. |
| 2 | We can play again, if your heart wishes. |

### Locked by sequence (record 2 not collected)

| # | Line |
| --- | --- |
| 1 | The old woman's song comes before mine. |
| 2 | Return when you have heard it. |

## Notes for reviewers

Intentional decisions and deviations:

- **Guardian characters.** The team left the choice of Forest NPCs to the task
  owner. Hunter, Old Woman and Monk were picked to match the map (camp in the
  meadow, hut, arch) and exist in the Ninja Adventure pack.
- **Monk instead of the Knight at the arch.** The `Gate_Guardian` placeholder in
  `Forest.unity` is a copy of the Beach Knight. A second knight by a second gate
  would repeat the Beach, so the arch gets the Monk.
- **Guide position.** The `Old-Spin` placeholder stands by the big tree in the
  meadow loop. In this script the Hunter stands there and Old Spin waits at the
  entrance, so the player meets him first.
- **No count from Old Spin.** He counts only the records that are back
  ("Four.", "Five.", "Six."), continuing from the three Beach records. He never
  says how many are left; the mountain is a guess, not a fact.
- **Old Woman outside the hut.** `Shack.unity` is a separate scene. Keeping her
  outside keeps the whole route in one scene and the door trigger free.

Route check: all four NPCs are reachable from the player spawn in
`ForestNPCTest`, and the three hints point at landmarks that exist on the
map. A walk-through by a teammate who follows only the hints is still pending.

## Checklist

- Check line wrapping and movement lock when dialogue opens and closes.
- Check repeat hints, sequence locks, failure and retry, first success, replay,
  and Old Spin's Forest completion.
- Teammate follows the three hints with the map only and finds each guardian.
- Connect and verify the arch-open variant when the next area transition lands.
