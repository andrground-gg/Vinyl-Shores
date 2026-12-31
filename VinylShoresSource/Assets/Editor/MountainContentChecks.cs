using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VinylShores.Dialogue;
using VinylShores.Progress;
using VinylShores.Rhythm;
using VinylShores.UI;

namespace VinylShores.EditorTools
{
    /// <summary>
    /// Validation for the Mountain chapter content: temporary songs, NPC
    /// wiring, dialogue branches, shared UI theme, HUD entries and rhythm
    /// scene mapping.
    /// </summary>
    public static class MountainContentChecks
    {
        private const string RhythmScenePath = "Assets/Scenes/Prototypes/RhythmPrototype.unity";
        private static int failures;

        [MenuItem("Tools/Vinyl Shores/Check Mountain Content")]
        public static void CheckMountainContent()
        {
            failures = 0;
            CheckSongs();
            CheckCatalog();
            CheckMountainScene();
            CheckForestTransition();
            CheckRhythmScene();
            if (failures == 0)
                Debug.Log("[Mountain content] All checks passed.");
            else
                Debug.LogError("[Mountain content] " + failures + " check(s) failed.");
        }

        public static void RunBatchChecks()
        {
            CheckMountainContent();
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        private static void Check(VinylShores.Rhythm.RhythmSong song, string path, string clipName,
            string recordSpriteName)
        {
            Check(song != null, "Song asset exists at " + path + ".", ref failures);
            if (song == null) return;
            Check(song.Location == RhythmLocation.Mountains, path + " uses the Mountains location.", ref failures);
            Check(song.LaneCount == 4, path + " uses four lanes.", ref failures);
            Check(song.TryCreateChart(out var chart, out string error),
                path + " creates a valid chart" + (string.IsNullOrEmpty(error) ? "." : " (" + error + ")."), ref failures);
            if (chart == null) return;
            Check(chart.Track != null && chart.Track.name == clipName,
                path + " uses temporary track '" + clipName + "'.", ref failures);
            Check(chart.Location == RhythmLocation.Mountains, path + " chart reports Mountains.", ref failures);
            Check(chart.LaneCount == 4, path + " chart reports four lanes.", ref failures);
            Check(chart.NoteCount > 0, path + " chart has notes (" + chart.NoteCount + ").", ref failures);
            var lanes = new bool[4];
            for (int i = 0; i < chart.NoteCount; i++) lanes[chart.GetNote(i).Lane] = true;
            bool allLanes = lanes[0] && lanes[1] && lanes[2] && lanes[3];
            Check(allLanes, path + " chart uses all four lanes.", ref failures);
            if (recordSpriteName != null)
            {
                Sprite expected = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Records/" + recordSpriteName + ".png");
                Check(expected != null && song.RecordSprite == expected,
                    path + " uses " + recordSpriteName + " record artwork.", ref failures);
            }
            else
            {
                Check(song.RecordSprite == null, path + " has no record artwork.", ref failures);
            }
        }

        private static void CheckSongs()
        {
            Check(AssetDatabase.LoadAssetAtPath<RhythmSong>(MountainContentBuilder.Song1Path),
                MountainContentBuilder.Song1Path, "23 - Road", "mountain_1");
            Check(AssetDatabase.LoadAssetAtPath<RhythmSong>(MountainContentBuilder.Song2Path),
                MountainContentBuilder.Song2Path, "30 - Ruins", "mountain_2");
            Check(AssetDatabase.LoadAssetAtPath<RhythmSong>(MountainContentBuilder.Song3Path),
                MountainContentBuilder.Song3Path, "19 - Ascension", "mountain_3");
            Check(AssetDatabase.LoadAssetAtPath<RhythmSong>(MountainContentBuilder.BossSongPath),
                MountainContentBuilder.BossSongPath, "24 - Final Area", null);
        }

        private static void CheckCatalog()
        {
            string[] expected = { "mountain_1", "mountain_2", "mountain_3" };
            for (int i = 0; i < expected.Length; i++)
            {
                Check(RecordCatalog.TryGet(expected[i], out var definition) &&
                      definition.Area == IslandArea.Mountain && definition.Order == i + 1,
                    "Catalog defines " + expected[i] + " as Mountain record " + (i + 1) + ".", ref failures);
            }
            Check(!RecordCatalog.IsRecord(RecordCatalog.FinalBossChallengeId),
                "Final boss challenge '" + RecordCatalog.FinalBossChallengeId + "' is not a collectable record.", ref failures);

            bool inBuild = false;
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i].path == MountainRouteLayout.ScenePath && scenes[i].enabled) inBuild = true;
            Check(inBuild, "Mountain scene is enabled in Build Settings for the Forest transition.", ref failures);
        }

        private static void CheckForestTransition()
        {
            string path = ForestMountainTransitionBuilder.ForestScenePath;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                Check(false, "Forest scene exists at " + path + ".", ref failures);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject transitionObject = null;
            GameObject guideObject = null;
            GameObject guardian3 = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == ForestMountainTransitionBuilder.TransitionObjectName) transitionObject = root;
                else if (root.name == ForestMountainTransitionBuilder.GuideObjectName) guideObject = root;
                else if (root.name == ForestMountainTransitionBuilder.Guardian3ObjectName) guardian3 = root;
            }

            Check(transitionObject != null,
                "Forest scene has " + ForestMountainTransitionBuilder.TransitionObjectName + ".", ref failures);
            SceneTransicioner transition = null;
            if (transitionObject != null)
            {
                transition = transitionObject.GetComponent<SceneTransicioner>();
                BoxCollider2D gate = transitionObject.GetComponent<BoxCollider2D>();
                Check(transition != null && gate != null,
                    ForestMountainTransitionBuilder.TransitionObjectName + " has SceneTransicioner and BoxCollider2D.",
                    ref failures);
                if (transition != null && gate != null)
                {
                    Vector3 position = transitionObject.transform.position;
                    Check(Mathf.Approximately(position.x, ForestMountainTransitionBuilder.ArchX) &&
                          Mathf.Approximately(position.y, ForestMountainTransitionBuilder.ArchY),
                        "Forest transition sits in the stone arch doorway.", ref failures);
                    Check(Mathf.Approximately(gate.size.x, ForestMountainTransitionBuilder.GateWidth) &&
                          Mathf.Approximately(gate.size.y, ForestMountainTransitionBuilder.GateHeight),
                        "Forest transition collider covers the arch opening.", ref failures);
                    Check(!gate.isTrigger, "Forest transition starts closed in the saved scene.", ref failures);

                    SerializedObject serialized = new SerializedObject(transition);
                    Check(serialized.FindProperty("targetScene").stringValue ==
                          ForestMountainTransitionBuilder.TargetSceneName,
                        "Forest transition loads Mountain.", ref failures);
                    Check(serialized.FindProperty("targetSpawnID").stringValue ==
                          ForestMountainTransitionBuilder.TargetSpawnId,
                        "Forest transition targets the FromForest spawn.", ref failures);
                    Check(serialized.FindProperty("areaRecordsGate").objectReferenceValue == gate,
                        "Forest transition uses its own collider as the area gate.", ref failures);
                    Check(serialized.FindProperty("beachRecordsGate").objectReferenceValue == null,
                        "Forest transition is not gated by Beach records.", ref failures);
                    Check(serialized.FindProperty("requiredArea").intValue == (int)IslandArea.Forest,
                        "Forest transition requires all Forest records.", ref failures);
                    Check(Mathf.Approximately(serialized.FindProperty("fadeSeconds").floatValue,
                          ForestMountainTransitionBuilder.GateFadeSeconds),
                        "Forest transition uses the standard fade.", ref failures);
                }
            }

            Check(guideObject != null, "Forest scene has Forest_Guide.", ref failures);
            BeachDialogue guide = guideObject != null ? guideObject.GetComponent<BeachDialogue>() : null;
            Check(guide != null, "Forest_Guide has BeachDialogue.", ref failures);
            if (guide != null)
            {
                SerializedObject serialized = new SerializedObject(guide);
                SerializedProperty exit = serialized.FindProperty("beachExit");
                Check(exit != null && transition != null && exit.objectReferenceValue == transition,
                    "Forest_Guide beachExit references the Forest transition.", ref failures);
                SerializedProperty gateOpen = serialized.FindProperty("beachCompleteGateOpen");
                Check(gateOpen != null && gateOpen.arraySize == 4,
                    "Forest_Guide has four arch-open completion lines.", ref failures);
                if (gateOpen != null && gateOpen.arraySize > 0)
                {
                    string last = gateOpen.GetArrayElementAtIndex(gateOpen.arraySize - 1)
                        .FindPropertyRelative("text").stringValue;
                    Check(last.Contains("arch is open"),
                        "Forest_Guide's final arch-open line announces the open arch.", ref failures);
                }
            }

            Check(guardian3 != null, "Forest scene has " + ForestMountainTransitionBuilder.Guardian3ObjectName + ".",
                ref failures);
            if (guardian3 != null)
            {
                Vector3 position = guardian3.transform.position;
                Check(Mathf.Approximately(position.x, ForestMountainTransitionBuilder.Guardian3Position.x) &&
                      Mathf.Approximately(position.y, ForestMountainTransitionBuilder.Guardian3Position.y),
                    "Forest Monk stands beside the arch without blocking it.", ref failures);
            }
        }

        private static void CheckMountainScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MountainRouteLayout.ScenePath) == null)
            {
                Check(false, "Mountain scene exists at " + MountainRouteLayout.ScenePath + ".", ref failures);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MountainRouteLayout.ScenePath, OpenSceneMode.Single);
            var roots = new Dictionary<string, GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects()) roots[root.name] = root;

            Check(MountainRouteLayout.IsWalkable(MountainRouteLayout.GuideCell),
                "Guide cell is walkable.", ref failures);
            bool[,] reachable = MountainRouteLayout.ReachableFrom(MountainRouteLayout.SpawnCell);
            Check(reachable[MountainRouteLayout.GuideCell.x, MountainRouteLayout.GuideCell.y],
                "Guide cell is reachable from the spawn.", ref failures);

            Check(roots.ContainsKey("Player"), "Mountain scene has a Player.", ref failures);
            GameObject player = roots.ContainsKey("Player") ? roots["Player"] : null;

            Check(roots.ContainsKey(MountainContentBuilder.DialogueCanvasName),
                "Mountain scene has DialogueCanvas.", ref failures);
            GameObject canvas = roots.ContainsKey(MountainContentBuilder.DialogueCanvasName)
                ? roots[MountainContentBuilder.DialogueCanvasName] : null;
            DialogueUI dialogueUi = null;
            if (canvas != null)
            {
                DialogueUI[] uis = canvas.GetComponentsInChildren<DialogueUI>(true);
                Check(uis.Length == 1, "DialogueCanvas has one DialogueUI.", ref failures);
                if (uis.Length > 0) dialogueUi = uis[0];
                DialoguePresentation[] presentations = canvas.GetComponentsInChildren<DialoguePresentation>(true);
                Check(presentations.Length == 1, "DialogueCanvas has one DialoguePresentation.", ref failures);
                for (int i = 0; i < presentations.Length; i++)
                    Check(presentations[i].Location == DialogueLocation.Mountains,
                        "DialoguePresentation uses the Mountains theme.", ref failures);
                DialogueFrameGraphic[] frames = canvas.GetComponentsInChildren<DialogueFrameGraphic>(true);
                Check(frames.Length > 0, "DialogueCanvas has frame graphics.", ref failures);
                for (int i = 0; i < frames.Length; i++)
                    Check(frames[i].Location == DialogueLocation.Mountains,
                        "Dialogue frame '" + frames[i].name + "' uses the Mountains theme.", ref failures);
            }

            Check(roots.ContainsKey(MountainContentBuilder.RecordHudName),
                "Mountain scene has RecordCollectionHUD.", ref failures);
            if (roots.ContainsKey(MountainContentBuilder.RecordHudName))
            {
                RecordCollectionHUD hud = roots[MountainContentBuilder.RecordHudName]
                    .GetComponentInChildren<RecordCollectionHUD>(true);
                Check(hud != null, "RecordCollectionHUD component is present.", ref failures);
                if (hud != null)
                {
                    SerializedObject serialized = new SerializedObject(hud);
                    SerializedProperty slots = serialized.FindProperty("slots");
                    Check(slots != null && slots.arraySize >= 9, "HUD has nine record slots.", ref failures);
                    if (slots != null)
                    {
                        CheckHudSlot(slots, "mountain_1", MountainContentBuilder.Song1Path);
                        CheckHudSlot(slots, "mountain_2", MountainContentBuilder.Song2Path);
                        CheckHudSlot(slots, "mountain_3", MountainContentBuilder.Song3Path);
                    }
                }
            }

            CheckNpc(roots, player, dialogueUi, MountainContentBuilder.GuideObjectName, MountainRouteLayout.GuideCell,
                "OldMan2_0", MountainContentBuilder.OldMan2PortraitPath, null, false, null,
                true);
            CheckNpc(roots, player, dialogueUi, MountainContentBuilder.Guardian1ObjectName,
                MountainRouteLayout.Guardian1Cell, "Cavegirl_0",
                MountainContentBuilder.CavegirlPortraitPath, MountainContentBuilder.CavegirlSpritePath,
                true, "mountain_1", false);
            CheckNpc(roots, player, dialogueUi, MountainContentBuilder.Guardian2ObjectName,
                MountainRouteLayout.Guardian2Cell, "Caveman_0",
                MountainContentBuilder.CavemanPortraitPath, MountainContentBuilder.CavemanSpritePath,
                true, "mountain_2", false);
            CheckNpc(roots, player, dialogueUi, MountainContentBuilder.Guardian3ObjectName,
                MountainRouteLayout.Guardian3Cell, "Monk2_0",
                MountainContentBuilder.Monk2PortraitPath, MountainContentBuilder.Monk2SpritePath,
                true, "mountain_3", false);
            CheckBoss(roots, player, dialogueUi);
        }

        private static void CheckBoss(Dictionary<string, GameObject> roots, GameObject player, DialogueUI dialogueUi)
        {
            string objectName = MountainContentBuilder.BossObjectName;
            Check(roots.ContainsKey(objectName), "Scene has " + objectName + ".", ref failures);
            if (!roots.ContainsKey(objectName)) return;
            GameObject npc = roots[objectName];

            Vector2 expectedPosition = MountainRouteLayout.CellCenter(MountainRouteLayout.SummitDjCell);
            Vector3 actualPosition = npc.transform.position;
            Check(Mathf.Approximately(actualPosition.x, expectedPosition.x) &&
                  Mathf.Approximately(actualPosition.y, expectedPosition.y),
                objectName + " sits on the summit DJ cell.", ref failures);

            SpriteRenderer renderer = npc.GetComponentInChildren<SpriteRenderer>(true);
            Check(renderer != null && renderer.sprite != null && renderer.sprite.name == "Inspector_0",
                objectName + " uses sprite frame Inspector_0.", ref failures);
            Check(renderer != null && renderer.sortingOrder == 7,
                objectName + " renders above the route.", ref failures);

            DialogueInteractable interactable = npc.GetComponent<DialogueInteractable>();
            Check(interactable != null, objectName + " has DialogueInteractable.", ref failures);
            if (interactable != null)
            {
                SerializedObject serialized = new SerializedObject(interactable);
                SerializedProperty playerProperty = serialized.FindProperty("player");
                SerializedProperty uiProperty = serialized.FindProperty("ui");
                SerializedProperty radius = serialized.FindProperty("interactionRadius");
                Check(player != null && playerProperty != null && playerProperty.objectReferenceValue == player.transform,
                    objectName + " wires the Player reference.", ref failures);
                Check(dialogueUi != null && uiProperty != null && uiProperty.objectReferenceValue == dialogueUi,
                    objectName + " wires the DialogueUI reference.", ref failures);
                Check(radius != null && Mathf.Approximately(radius.floatValue, 1.5f),
                    objectName + " uses the standard 1.5 interaction radius.", ref failures);
            }

            Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(MountainContentBuilder.InspectorPortraitPath);
            RhythmSong bossSong = AssetDatabase.LoadAssetAtPath<RhythmSong>(MountainContentBuilder.BossSongPath);
            DialogueAppearance appearance = npc.GetComponent<DialogueAppearance>();
            Check(appearance != null && appearance.Portrait == portrait,
                objectName + " uses the Inspector portrait.", ref failures);
            if (appearance != null)
            {
                SerializedObject serialized = new SerializedObject(appearance);
                SerializedProperty song = serialized.FindProperty("song");
                SerializedProperty artwork = serialized.FindProperty("recordArtwork");
                Check(song != null && song.objectReferenceValue == bossSong,
                    objectName + " appearance references the boss song.", ref failures);
                Check(artwork != null && artwork.objectReferenceValue == null && appearance.RecordArtwork == null,
                    objectName + " shows no collectable record artwork.", ref failures);
            }

            BeachRhythmChallenge challenge = npc.GetComponent<BeachRhythmChallenge>();
            Check(challenge != null, objectName + " has BeachRhythmChallenge.", ref failures);
            if (challenge != null)
            {
                SerializedObject serialized = new SerializedObject(challenge);
                SerializedProperty recordId = serialized.FindProperty("recordId");
                SerializedProperty overrideId = serialized.FindProperty("challengeIdOverride");
                Check(recordId != null && string.IsNullOrEmpty(recordId.stringValue),
                    objectName + " awards no record.", ref failures);
                Check(overrideId != null && overrideId.stringValue == RecordCatalog.FinalBossChallengeId,
                    objectName + " challenge is '" + RecordCatalog.FinalBossChallengeId + "'.", ref failures);
                Check(challenge.ChallengeId == RecordCatalog.FinalBossChallengeId && challenge.IsFinalBossChallenge,
                    objectName + " is recognized as the final boss challenge.", ref failures);
            }

            BeachDialogue dialogue = npc.GetComponent<BeachDialogue>();
            Check(dialogue != null, objectName + " has BeachDialogue.", ref failures);
            if (dialogue != null)
            {
                SerializedObject serialized = new SerializedObject(dialogue);
                SerializedProperty area = serialized.FindProperty("area");
                SerializedProperty required = serialized.FindProperty("requiredRecord");
                SerializedProperty requiresAll = serialized.FindProperty("requiresAllRecords");
                Check(area != null && area.intValue == (int)IslandArea.Mountain,
                    objectName + " dialogue uses the Mountain area.", ref failures);
                Check(required != null && string.IsNullOrEmpty(required.stringValue),
                    objectName + " has no single-record prerequisite.", ref failures);
                Check(requiresAll != null && requiresAll.boolValue,
                    objectName + " requires all nine records.", ref failures);
                string[] branches =
                {
                    "locked", "firstInvitation", "repeatInvitation", "replayInvitation",
                    "failure", "success", "successMedium", "successHigh"
                };
                for (int i = 0; i < branches.Length; i++)
                {
                    SerializedProperty branch = serialized.FindProperty(branches[i]);
                    Check(branch != null && branch.arraySize > 0,
                        objectName + " has dialogue for " + branches[i] + ".", ref failures);
                }
                var tierFirstLines = new HashSet<string>();
                string[] tierBranches = { "success", "successMedium", "successHigh" };
                for (int i = 0; i < tierBranches.Length; i++)
                {
                    SerializedProperty branch = serialized.FindProperty(tierBranches[i]);
                    if (branch == null || branch.arraySize == 0) continue;
                    SerializedProperty firstLine = branch.GetArrayElementAtIndex(0);
                    string text = firstLine.FindPropertyRelative("text").stringValue;
                    tierFirstLines.Add(text);
                }
                Check(tierFirstLines.Count == 3,
                    objectName + " has distinct success text for all three star tiers.", ref failures);
            }
        }

        private static void CheckHudSlot(SerializedProperty slots, string recordId, string songPath)
        {
            RhythmSong expectedSong = AssetDatabase.LoadAssetAtPath<RhythmSong>(songPath);
            for (int i = 0; i < slots.arraySize; i++)
            {
                SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                SerializedProperty id = slot.FindPropertyRelative("recordId");
                if (id == null || id.stringValue != recordId) continue;
                SerializedProperty song = slot.FindPropertyRelative("song");
                Check(song != null && song.objectReferenceValue == expectedSong,
                    "HUD slot " + recordId + " references " + songPath + ".", ref failures);
                return;
            }
            Check(false, "HUD has a slot for " + recordId + ".", ref failures);
        }

        private static void CheckNpc(Dictionary<string, GameObject> roots, GameObject player, DialogueUI dialogueUi,
            string objectName, Vector2Int cell, string frameName, string portraitPath, string spritePath,
            bool guardian, string recordId, bool expectedGuideHints)
        {
            Check(roots.ContainsKey(objectName), "Scene has " + objectName + ".", ref failures);
            if (!roots.ContainsKey(objectName)) return;
            GameObject npc = roots[objectName];

            Vector2 expectedPosition = MountainRouteLayout.CellCenter(cell);
            Vector3 actualPosition = npc.transform.position;
            Check(Mathf.Approximately(actualPosition.x, expectedPosition.x) &&
                  Mathf.Approximately(actualPosition.y, expectedPosition.y),
                objectName + " sits on its layout cell.", ref failures);

            SpriteRenderer renderer = npc.GetComponentInChildren<SpriteRenderer>(true);
            Check(renderer != null && renderer.sprite != null && renderer.sprite.name == frameName,
                objectName + " uses sprite frame " + frameName + ".", ref failures);
            Check(renderer != null && renderer.sortingOrder == 7,
                objectName + " renders above the route.", ref failures);

            DialogueInteractable interactable = npc.GetComponent<DialogueInteractable>();
            Check(interactable != null, objectName + " has DialogueInteractable.", ref failures);
            if (interactable != null)
            {
                SerializedObject serialized = new SerializedObject(interactable);
                SerializedProperty playerProperty = serialized.FindProperty("player");
                SerializedProperty uiProperty = serialized.FindProperty("ui");
                SerializedProperty radius = serialized.FindProperty("interactionRadius");
                Check(player != null && playerProperty != null && playerProperty.objectReferenceValue == player.transform,
                    objectName + " wires the Player reference.", ref failures);
                Check(dialogueUi != null && uiProperty != null && uiProperty.objectReferenceValue == dialogueUi,
                    objectName + " wires the DialogueUI reference.", ref failures);
                Check(radius != null && Mathf.Approximately(radius.floatValue, 1.5f),
                    objectName + " uses the standard 1.5 interaction radius.", ref failures);
            }

            Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            DialogueAppearance appearance = npc.GetComponent<DialogueAppearance>();
            Check(appearance != null && appearance.Portrait == portrait,
                objectName + " uses portrait " + portraitPath + ".", ref failures);

            BeachDialogue dialogue = npc.GetComponent<BeachDialogue>();
            Check(dialogue != null, objectName + " has BeachDialogue.", ref failures);
            if (dialogue != null)
            {
                SerializedObject serialized = new SerializedObject(dialogue);
                Check(serialized.FindProperty("area").intValue == (int)IslandArea.Mountain,
                    objectName + " dialogue uses the Mountain area.", ref failures);
                if (expectedGuideHints)
                {
                    SerializedProperty hints = serialized.FindProperty("guideHints");
                    Check(hints != null && hints.arraySize == 3,
                        objectName + " has hints for all three Mountain records.", ref failures);
                    if (hints != null)
                    {
                        for (int i = 0; i < hints.arraySize; i++)
                        {
                            SerializedProperty hint = hints.GetArrayElementAtIndex(i);
                            string expectedId = "mountain_" + (i + 1);
                            Check(hint.FindPropertyRelative("RecordId").stringValue == expectedId,
                                objectName + " hint " + (i + 1) + " targets " + expectedId + ".", ref failures);
                            Check(hint.FindPropertyRelative("First").arraySize > 0 &&
                                  hint.FindPropertyRelative("Repeat").arraySize > 0,
                                objectName + " hint " + expectedId + " has first and repeat lines.", ref failures);
                        }
                    }
                    Check(serialized.FindProperty("beachComplete").arraySize > 0,
                        objectName + " has completion lines.", ref failures);
                }
                else
                {
                    SerializedProperty required = serialized.FindProperty("requiredRecord");
                    string expectedRequired = recordId == "mountain_2" ? "mountain_1" :
                        recordId == "mountain_3" ? "mountain_2" : "";
                    Check(required != null && required.stringValue == expectedRequired,
                        objectName + " requires '" + expectedRequired + "'.", ref failures);
                    string[] branches = { "firstInvitation", "repeatInvitation", "replayInvitation", "failure", "success" };
                    for (int i = 0; i < branches.Length; i++)
                    {
                        SerializedProperty branch = serialized.FindProperty(branches[i]);
                        Check(branch != null && branch.arraySize > 0,
                            objectName + " has dialogue for " + branches[i] + ".", ref failures);
                    }
                }
            }

            if (!guardian)
            {
                Check(npc.GetComponent<BeachRhythmChallenge>() == null,
                    objectName + " has no rhythm challenge.", ref failures);
                return;
            }

            BeachRhythmChallenge challenge = npc.GetComponent<BeachRhythmChallenge>();
            Check(challenge != null, objectName + " has BeachRhythmChallenge.", ref failures);
            if (challenge != null)
            {
                SerializedObject serialized = new SerializedObject(challenge);
                Check(challenge.RecordId == recordId, objectName + " awards " + recordId + ".", ref failures);
                Check(challenge.ChallengeId == recordId,
                    objectName + " challenge maps to " + recordId + ".", ref failures);
                SerializedProperty overrideProperty = serialized.FindProperty("challengeIdOverride");
                Check(overrideProperty != null && string.IsNullOrEmpty(overrideProperty.stringValue),
                    objectName + " has no stray challenge override.", ref failures);
            }

            RhythmSong expectedSong = AssetDatabase.LoadAssetAtPath<RhythmSong>(
                recordId == "mountain_1" ? MountainContentBuilder.Song1Path :
                recordId == "mountain_2" ? MountainContentBuilder.Song2Path :
                MountainContentBuilder.Song3Path);
            if (appearance != null)
            {
                SerializedObject serialized = new SerializedObject(appearance);
                SerializedProperty song = serialized.FindProperty("song");
                Check(song != null && song.objectReferenceValue == expectedSong,
                    objectName + " appearance references its Mountain song.", ref failures);
            }
            Sprite recordArt = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Records/" + recordId + ".png");
            Check(appearance != null && appearance.RecordArtwork == recordArt,
                objectName + " shows " + recordId + " artwork in dialogue.", ref failures);
        }

        private static void CheckRhythmScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RhythmScenePath) == null)
            {
                Check(false, "RhythmPrototype scene exists.", ref failures);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(RhythmScenePath, OpenSceneMode.Single);
            RhythmPrototypeController controller = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<RhythmPrototypeController>(true);
                if (controller != null) break;
            }
            Check(controller != null, "RhythmPrototype has a RhythmPrototypeController.", ref failures);
            if (controller == null) return;

            SerializedObject serialized = new SerializedObject(controller);
            CheckSongReference(serialized, "mountainSong1", MountainContentBuilder.Song1Path);
            CheckSongReference(serialized, "mountainSong2", MountainContentBuilder.Song2Path);
            CheckSongReference(serialized, "mountainSong3", MountainContentBuilder.Song3Path);
            CheckSongReference(serialized, "mountainBossSong", MountainContentBuilder.BossSongPath);
        }

        private static void CheckSongReference(SerializedObject serialized, string propertyName, string songPath)
        {
            RhythmSong expected = AssetDatabase.LoadAssetAtPath<RhythmSong>(songPath);
            SerializedProperty property = serialized.FindProperty(propertyName);
            Check(property != null && expected != null && property.objectReferenceValue == expected,
                "RhythmPrototypeController." + propertyName + " references " + songPath + ".", ref failures);
        }

        private static void Check(bool condition, string message, ref int failureCount)
        {
            if (condition)
                Debug.Log("[Mountain content] OK: " + message);
            else
            {
                failureCount++;
                Debug.LogError("[Mountain content] FAIL: " + message);
            }
        }
    }
}
