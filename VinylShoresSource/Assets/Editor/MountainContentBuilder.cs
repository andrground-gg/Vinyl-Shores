using System;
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
    /// Populates the Mountain scene with its guide, guardians, Summit DJ and shared
    /// dialogue/record UI, and ensures the temporary Mountain rhythm song assets
    /// exist. The route and collision tilemaps are owned by MountainRouteBuilder.
    /// </summary>
    public static class MountainContentBuilder
    {
        public const string GuideObjectName = "Old-Spin";
        public const string Guardian1ObjectName = "Mountain_Guardian_1";
        public const string Guardian2ObjectName = "Mountain_Guardian_2";
        public const string Guardian3ObjectName = "Mountain_Guardian_3";
        public const string BossObjectName = "Summit_DJ";
        public const string DialogueCanvasName = "DialogueCanvas";
        public const string RecordHudName = "RecordCollectionHUD";

        public const string Song1Path = "Assets/Audio/RhythmSongs/MountainSong1.asset";
        public const string Song2Path = "Assets/Audio/RhythmSongs/MountainSong2.asset";
        public const string Song3Path = "Assets/Audio/RhythmSongs/MountainSong3.asset";
        public const string BossSongPath = "Assets/Audio/RhythmSongs/MountainBossSong.asset";

        public const string OldMan2SpritePath = "Assets/Sprites/BeachCharacters/OldMan2.png";
        public const string CavegirlSpritePath = "Assets/Sprites/MountainCharacters/Cavegirl.png";
        public const string CavemanSpritePath = "Assets/Sprites/MountainCharacters/Caveman.png";
        public const string Monk2SpritePath = "Assets/Sprites/MountainCharacters/Monk2.png";
        public const string InspectorSpritePath = "Assets/Sprites/MountainCharacters/Inspector.png";

        public const string OldMan2PortraitPath = "Assets/Art/Dialogue/OldMan2Portrait.png";
        public const string BoyPortraitPath = "Assets/Art/Dialogue/BoyPortrait.png";
        public const string CavegirlPortraitPath = "Assets/Art/Dialogue/CavegirlPortrait.png";
        public const string CavemanPortraitPath = "Assets/Art/Dialogue/CavemanPortrait.png";
        public const string Monk2PortraitPath = "Assets/Art/Dialogue/Monk2Portrait.png";
        public const string InspectorPortraitPath = "Assets/Art/Dialogue/InspectorPortrait.png";

        public const string Record1ArtPath = "Assets/Art/Records/mountain_1.png";
        public const string Record2ArtPath = "Assets/Art/Records/mountain_2.png";
        public const string Record3ArtPath = "Assets/Art/Records/mountain_3.png";

        private const string NpcPrefabPath = "Assets/Prefabs/Dialogue/DialogueNpc.prefab";
        private const string DialogueCanvasPrefabPath = "Assets/Prefabs/Dialogue/DialogueCanvas.prefab";
        private const string RecordHudPrefabPath = "Assets/Prefabs/UI/RecordCollectionHUD.prefab";
        private const string RhythmScenePath = "Assets/Scenes/Prototypes/RhythmPrototype.unity";

        private const string RoadTrackPath = "Assets/Audio/NinjaAdventure/Musics/23 - Road.ogg";
        private const string RuinsTrackPath = "Assets/Audio/NinjaAdventure/Musics/30 - Ruins.ogg";
        private const string AscensionTrackPath = "Assets/Audio/NinjaAdventure/Musics/19 - Ascension.ogg";
        private const string FinalAreaTrackPath = "Assets/Audio/NinjaAdventure/Musics/24 - Final Area.ogg";

        private static readonly string[] GeneratedRootNames =
        {
            GuideObjectName,
            Guardian1ObjectName,
            Guardian2ObjectName,
            Guardian3ObjectName,
            BossObjectName,
            DialogueCanvasName,
            RecordHudName,
        };

        [MenuItem("Tools/Vinyl Shores/Build Mountain Content")]
        public static void BuildMountainContentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before building Mountain content.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MountainRouteLayout.ScenePath) == null)
            {
                Debug.LogError("Build the Mountain route scene first: " + MountainRouteLayout.ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MountainRouteLayout.ScenePath, OpenSceneMode.Single);
            PopulateCurrentScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, MountainRouteLayout.ScenePath))
            {
                Debug.LogError("Could not save " + MountainRouteLayout.ScenePath + ".");
                return;
            }

            WireRhythmPrototypeScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Mountain content built in " + MountainRouteLayout.ScenePath + ".");
        }

        /// <summary>Builds the content roots in the already-open Mountain scene.</summary>
        public static void PopulateCurrentScene(Scene scene)
        {
            RhythmSong song1 = EnsureSong(Song1Path, RoadTrackPath, "Mountain Song 1",
                Record1ArtPath, 130, 1, BuildSong1Notes);
            RhythmSong song2 = EnsureSong(Song2Path, RuinsTrackPath, "Mountain Song 2",
                Record2ArtPath, 120, 2, BuildSong2Notes);
            RhythmSong song3 = EnsureSong(Song3Path, AscensionTrackPath, "Mountain Song 3",
                Record3ArtPath, 110, 3, BuildSong3Notes);
            RhythmSong bossSong = EnsureSong(BossSongPath, FinalAreaTrackPath, "Mountain Boss Song",
                null, 140, 4, BuildBossNotes);
            if (song1 == null || song2 == null || song3 == null || bossSong == null) return;

            for (int i = 0; i < GeneratedRootNames.Length; i++)
            {
                GameObject existing = FindRoot(scene, GeneratedRootNames[i]);
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
            }

            GameObject player = FindRoot(scene, "Player");
            if (player == null)
            {
                Debug.LogError("Mountain scene has no Player; content generation aborted.");
                return;
            }

            GameObject canvas = InstantiatePrefab(DialogueCanvasPrefabPath, DialogueCanvasName, scene);
            if (canvas == null) return;
            ConfigureDialoguePresentation(canvas);
            DialogueUI dialogueUi = canvas.GetComponentInChildren<DialogueUI>(true);
            if (dialogueUi == null)
            {
                Debug.LogError("DialogueCanvas prefab has no DialogueUI component.");
                return;
            }

            GameObject hud = InstantiatePrefab(RecordHudPrefabPath, RecordHudName, scene);
            if (hud == null) return;
            ConfigureRecordHud(hud, song1, song2, song3);

            ConfigureGuide(scene, player, dialogueUi);
            ConfigureGuardian(scene, player, dialogueUi, Guardian1ObjectName,
                MountainRouteLayout.Guardian1Cell, "Cavegirl", CavegirlSpritePath,
                CavegirlPortraitPath, "mountain_1", string.Empty,
                Record1ArtPath, song1, Guardian1Dialogue());
            ConfigureGuardian(scene, player, dialogueUi, Guardian2ObjectName,
                MountainRouteLayout.Guardian2Cell, "Caveman", CavemanSpritePath,
                CavemanPortraitPath, "mountain_2", "mountain_1",
                Record2ArtPath, song2, Guardian2Dialogue());
            ConfigureGuardian(scene, player, dialogueUi, Guardian3ObjectName,
                MountainRouteLayout.Guardian3Cell, "Mountain Monk", Monk2SpritePath,
                Monk2PortraitPath, "mountain_3", "mountain_2",
                Record3ArtPath, song3, Guardian3Dialogue());
            ConfigureBoss(scene, player, dialogueUi, bossSong);
        }

        public static void WireRhythmPrototypeScene()
        {
            Scene rhythmScene = SceneManager.GetSceneByPath(RhythmScenePath);
            bool wasLoaded = rhythmScene.IsValid() && rhythmScene.isLoaded;
            if (!wasLoaded)
            {
                rhythmScene = EditorSceneManager.OpenScene(RhythmScenePath, OpenSceneMode.Additive);
            }

            GameObject controllerObject = null;
            GameObject[] roots = rhythmScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length && controllerObject == null; i++)
            {
                var controller = roots[i].GetComponentInChildren<RhythmPrototypeController>(true);
                if (controller != null) controllerObject = controller.gameObject;
            }

            if (controllerObject == null)
            {
                Debug.LogError("RhythmPrototype scene has no RhythmPrototypeController.");
                return;
            }

            var prototype = controllerObject.GetComponent<RhythmPrototypeController>();
            var songs = new (string property, string path)[]
            {
                ("mountainSong1", Song1Path),
                ("mountainSong2", Song2Path),
                ("mountainSong3", Song3Path),
                ("mountainBossSong", BossSongPath),
            };
            SerializedObject serialized = new SerializedObject(prototype);
            bool same = true;
            for (int i = 0; i < songs.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(songs[i].property);
                RhythmSong expected = AssetDatabase.LoadAssetAtPath<RhythmSong>(songs[i].path);
                if (property == null || expected == null || property.objectReferenceValue != expected) same = false;
            }
            if (same)
            {
                if (!wasLoaded) EditorSceneManager.CloseScene(rhythmScene, true);
                return;
            }
            SetObject(serialized, "mountainSong1", AssetDatabase.LoadAssetAtPath<RhythmSong>(Song1Path));
            SetObject(serialized, "mountainSong2", AssetDatabase.LoadAssetAtPath<RhythmSong>(Song2Path));
            SetObject(serialized, "mountainSong3", AssetDatabase.LoadAssetAtPath<RhythmSong>(Song3Path));
            SetObject(serialized, "mountainBossSong", AssetDatabase.LoadAssetAtPath<RhythmSong>(BossSongPath));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(prototype);
            EditorSceneManager.MarkSceneDirty(rhythmScene);
            EditorSceneManager.SaveScene(rhythmScene);
            if (!wasLoaded) EditorSceneManager.CloseScene(rhythmScene, true);
        }

        private static void ConfigureDialoguePresentation(GameObject canvas)
        {
            DialoguePresentation[] presentations = canvas.GetComponentsInChildren<DialoguePresentation>(true);
            for (int i = 0; i < presentations.Length; i++)
            {
                SerializedObject serialized = new SerializedObject(presentations[i]);
                SerializedProperty location = serialized.FindProperty("location");
                if (location != null)
                {
                    location.intValue = (int)DialogueLocation.Mountains;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(presentations[i]);
            }

            DialogueFrameGraphic[] frames = canvas.GetComponentsInChildren<DialogueFrameGraphic>(true);
            for (int i = 0; i < frames.Length; i++)
            {
                SerializedObject serialized = new SerializedObject(frames[i]);
                SerializedProperty location = serialized.FindProperty("location");
                if (location != null)
                {
                    location.intValue = (int)DialogueLocation.Mountains;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(frames[i]);
            }
        }

        private static void ConfigureRecordHud(GameObject hud, RhythmSong song1, RhythmSong song2, RhythmSong song3)
        {
            RecordCollectionHUD collection = hud.GetComponentInChildren<RecordCollectionHUD>(true);
            if (collection == null)
            {
                Debug.LogError("RecordCollectionHUD prefab has no RecordCollectionHUD component.");
                return;
            }

            SerializedObject serialized = new SerializedObject(collection);
            SerializedProperty slots = serialized.FindProperty("slots");
            if (slots != null && slots.isArray)
            {
                for (int i = 0; i < slots.arraySize; i++)
                {
                    SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                    SerializedProperty id = slot.FindPropertyRelative("recordId");
                    if (id == null) continue;
                    if (id.stringValue == "mountain_1") SetRelativeObject(slot, "song", song1);
                    else if (id.stringValue == "mountain_2") SetRelativeObject(slot, "song", song2);
                    else if (id.stringValue == "mountain_3") SetRelativeObject(slot, "song", song3);
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(collection);
        }

        private static void ConfigureGuide(Scene scene, GameObject player, DialogueUI dialogueUi)
        {
            Sprite portrait = LoadPortrait(OldMan2PortraitPath);
            Sprite boyPortrait = LoadPortrait(BoyPortraitPath);
            GameObject npc = CreateNpc(scene, GuideObjectName,
                MountainRouteLayout.CellCenter(MountainRouteLayout.GuideCell),
                "OldMan2_0", OldMan2SpritePath, player, dialogueUi);
            if (npc == null) return;

            AddAppearance(npc, portrait, null, null);
            var guide = npc.AddComponent<BeachDialogue>();
            SerializedObject serialized = new SerializedObject(guide);
            serialized.FindProperty("area").intValue = (int)IslandArea.Mountain;
            SerializedProperty hints = serialized.FindProperty("guideHints");
            GuideHintText[] hintTexts = GuideHints();
            hints.arraySize = hintTexts.Length;
            for (int i = 0; i < hintTexts.Length; i++)
            {
                SerializedProperty hint = hints.GetArrayElementAtIndex(i);
                hint.FindPropertyRelative("RecordId").stringValue = hintTexts[i].RecordId;
                SetLineArray(hint.FindPropertyRelative("First"), hintTexts[i].First, portrait, boyPortrait);
                SetLineArray(hint.FindPropertyRelative("Repeat"), hintTexts[i].Repeat, portrait, boyPortrait);
            }
            SetLineArray(serialized.FindProperty("beachComplete"), GuideCompleteLines(), portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("beachCompleteGateOpen"), Array.Empty<LineText>(), portrait, boyPortrait);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(guide);
        }

        private static void ConfigureGuardian(Scene scene, GameObject player, DialogueUI dialogueUi,
            string objectName, Vector2Int cell, string speaker, string spritePath, string portraitPath,
            string recordId, string requiredRecord, string recordArtPath, RhythmSong song, GuardianTexts texts)
        {
            Sprite portrait = LoadPortrait(portraitPath);
            Sprite boyPortrait = LoadPortrait(BoyPortraitPath);
            GameObject npc = CreateNpc(scene, objectName, MountainRouteLayout.CellCenter(cell),
                CharacterFrame(spritePath), spritePath, player, dialogueUi);
            if (npc == null) return;

            AddAppearance(npc, portrait, song, AssetDatabase.LoadAssetAtPath<Sprite>(recordArtPath));

            var challenge = npc.AddComponent<BeachRhythmChallenge>();
            SerializedObject challengeSerialized = new SerializedObject(challenge);
            challengeSerialized.FindProperty("recordId").stringValue = recordId;
            challengeSerialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(challenge);

            var guardian = npc.AddComponent<BeachDialogue>();
            SerializedObject serialized = new SerializedObject(guardian);
            serialized.FindProperty("area").intValue = (int)IslandArea.Mountain;
            serialized.FindProperty("requiredRecord").stringValue = requiredRecord ?? string.Empty;
            SetLineArray(serialized.FindProperty("locked"), texts.Locked, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("firstInvitation"), texts.FirstInvitation, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("repeatInvitation"), texts.RepeatInvitation, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("replayInvitation"), texts.ReplayInvitation, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("failure"), texts.Failure, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("success"), texts.Success, portrait, boyPortrait);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(guardian);
        }

        private static void ConfigureBoss(Scene scene, GameObject player, DialogueUI dialogueUi, RhythmSong song)
        {
            Sprite portrait = LoadPortrait(InspectorPortraitPath);
            Sprite boyPortrait = LoadPortrait(BoyPortraitPath);
            GameObject npc = CreateNpc(scene, BossObjectName,
                MountainRouteLayout.CellCenter(MountainRouteLayout.SummitDjCell),
                CharacterFrame(InspectorSpritePath), InspectorSpritePath, player, dialogueUi);
            if (npc == null) return;

            AddAppearance(npc, portrait, song, null);

            var challenge = npc.AddComponent<BeachRhythmChallenge>();
            SerializedObject challengeSerialized = new SerializedObject(challenge);
            challengeSerialized.FindProperty("recordId").stringValue = string.Empty;
            challengeSerialized.FindProperty("challengeIdOverride").stringValue =
                RecordCatalog.FinalBossChallengeId;
            challengeSerialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(challenge);

            GuardianTexts texts = BossDialogue();
            var boss = npc.AddComponent<BeachDialogue>();
            SerializedObject serialized = new SerializedObject(boss);
            serialized.FindProperty("area").intValue = (int)IslandArea.Mountain;
            serialized.FindProperty("requiredRecord").stringValue = string.Empty;
            serialized.FindProperty("requiresAllRecords").boolValue = true;
            SetLineArray(serialized.FindProperty("locked"), texts.Locked, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("firstInvitation"), texts.FirstInvitation, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("repeatInvitation"), texts.RepeatInvitation, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("replayInvitation"), texts.ReplayInvitation, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("failure"), texts.Failure, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("success"), texts.Success, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("successMedium"), texts.SuccessMedium, portrait, boyPortrait);
            SetLineArray(serialized.FindProperty("successHigh"), texts.SuccessHigh, portrait, boyPortrait);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(boss);
        }

        private static GameObject CreateNpc(Scene scene, string objectName, Vector2 position, string frameName,
            string spritePath, GameObject player, DialogueUI dialogueUi)
        {
            GameObject npc = InstantiatePrefab(NpcPrefabPath, objectName, scene);
            if (npc == null) return null;

            npc.transform.position = new Vector3(position.x, position.y, 0f);

            SpriteRenderer renderer = npc.GetComponentInChildren<SpriteRenderer>(true);
            Sprite sprite = DialogueArtLibrary.LoadSpriteFrame(spritePath, frameName);
            if (renderer != null && sprite != null)
            {
                renderer.sprite = sprite;
                renderer.sortingOrder = 7;
                Transform visual = renderer.transform;
                visual.localPosition = Vector3.zero;
                visual.localScale = Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            }
            else
            {
                Debug.LogError("Could not load NPC sprite " + frameName + " from " + spritePath + ".");
            }

            BoxCollider2D collider = npc.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                collider.size = new Vector2(1f, 1.5f);
                collider.offset = new Vector2(0f, -0.25f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }

            DialogueInteractable interactable = npc.GetComponent<DialogueInteractable>();
            if (interactable != null)
            {
                SerializedObject serialized = new SerializedObject(interactable);
                serialized.FindProperty("interactionRadius").floatValue = 1.5f;
                serialized.FindProperty("player").objectReferenceValue = player.transform;
                serialized.FindProperty("ui").objectReferenceValue = dialogueUi;
                SerializedProperty lines = serialized.FindProperty("lines");
                if (lines != null) lines.arraySize = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(interactable);
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(npc.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
            return npc;
        }

        private static Sprite LoadPortrait(string portraitPath)
        {
            DialogueArtLibrary.ConfigurePixelArtTexture(portraitPath);
            Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            if (portrait == null) Debug.LogError("Could not load portrait " + portraitPath + ".");
            return portrait;
        }

        private static void AddAppearance(GameObject npc, Sprite portrait, RhythmSong song, Sprite recordArtwork)
        {
            var appearance = npc.AddComponent<DialogueAppearance>();
            SerializedObject serialized = new SerializedObject(appearance);
            serialized.FindProperty("portrait").objectReferenceValue = portrait;
            serialized.FindProperty("song").objectReferenceValue = song;
            serialized.FindProperty("recordArtwork").objectReferenceValue = recordArtwork;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(appearance);
        }

        private static GameObject InstantiatePrefab(string path, string name, Scene scene)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("Missing prefab " + path + ".");
                return null;
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            return instance;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i].name == name) return roots[i];
            return null;
        }

        private static string CharacterFrame(string spritePath)
        {
            int slash = spritePath.LastIndexOf('/');
            string file = spritePath.Substring(slash + 1);
            return file.Substring(0, file.Length - 4) + "_0";
        }

        private static void SetLineArray(SerializedProperty array, LineText[] lines,
            Sprite npcPortrait, Sprite boyPortrait)
        {
            if (array == null) return;
            lines ??= Array.Empty<LineText>();
            array.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                Sprite linePortrait = string.Equals(lines[i].Speaker, "Boy", StringComparison.Ordinal)
                    ? boyPortrait
                    : npcPortrait;
                DialogueArtLibrary.SetLine(array.GetArrayElementAtIndex(i), lines[i].Speaker, lines[i].Text, linePortrait);
            }
        }

        private static void SetRelativeObject(SerializedProperty parent, string name, UnityEngine.Object value)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null) property.objectReferenceValue = value;
        }

        private static void SetObject(SerializedObject serialized, string name, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null)
            {
                Debug.LogError("Serialized property " + name + " was not found on " + serialized.targetObject.name + ".");
                return;
            }
            property.objectReferenceValue = value;
        }

        // ------------------------------------------------------------------
        // Temporary Mountain songs
        // ------------------------------------------------------------------

        private readonly struct NoteSpec
        {
            public readonly double Beat;
            public readonly int Lane;
            public readonly double Hold;
            public NoteSpec(double beat, int lane, double hold) { Beat = beat; Lane = lane; Hold = hold; }
        }

        private static RhythmSong EnsureSong(string path, string clipPath, string title, string recordArtPath,
            double bpm, int style, Action<List<NoteSpec>> buildNotes)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip == null)
            {
                Debug.LogError("Missing Mountain track " + clipPath + ".");
                return null;
            }

            RhythmSong song = AssetDatabase.LoadAssetAtPath<RhythmSong>(path);
            if (song == null)
            {
                song = ScriptableObject.CreateInstance<RhythmSong>();
                AssetDatabase.CreateAsset(song, path);
            }

            var notes = new List<NoteSpec>();
            buildNotes(notes);

            SerializedObject serialized = new SerializedObject(song);
            serialized.FindProperty("track").objectReferenceValue = clip;
            serialized.FindProperty("trackTitle").stringValue = title;
            serialized.FindProperty("recordSprite").objectReferenceValue =
                string.IsNullOrEmpty(recordArtPath) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(recordArtPath);
            serialized.FindProperty("location").intValue = (int)RhythmLocation.Mountains;
            serialized.FindProperty("laneCount").intValue = 4;
            serialized.FindProperty("bpm").doubleValue = bpm;
            serialized.FindProperty("firstBeatOffsetSeconds").doubleValue = 0;
            SerializedProperty notesProperty = serialized.FindProperty("notes");
            notesProperty.arraySize = notes.Count;
            for (int i = 0; i < notes.Count; i++)
            {
                SerializedProperty note = notesProperty.GetArrayElementAtIndex(i);
                note.FindPropertyRelative("beat").doubleValue = notes[i].Beat;
                note.FindPropertyRelative("lane").enumValueIndex = notes[i].Lane;
                note.FindPropertyRelative("holdBeats").doubleValue = notes[i].Hold;
            }
            SerializedProperty patterns = serialized.FindProperty("patterns");
            if (patterns != null) patterns.arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(song);

            if (!song.TryCreateChart(out var chart, out string error))
            {
                Debug.LogError("Mountain song " + path + " is invalid: " + error);
                return null;
            }
            if (chart.LaneCount != 4 || chart.Location != RhythmLocation.Mountains)
            {
                Debug.LogError("Mountain song " + path + " must use four lanes and the Mountains location.");
                return null;
            }
            return song;
        }

        private static void Tap(List<NoteSpec> notes, double beat, int lane) => notes.Add(new NoteSpec(beat, lane, 0));
        private static void Hold(List<NoteSpec> notes, double beat, int lane, double length) =>
            notes.Add(new NoteSpec(beat, lane, length));
        private static void Chord(List<NoteSpec> notes, double beat, int a, int b)
        {
            Tap(notes, beat, a);
            Tap(notes, beat, b);
        }

        private static int Rotate(int lane, int block) => (lane + block) % 4;

        private static void BuildSong1Notes(List<NoteSpec> notes)
        {
            // 0-8: a clear four-lane introduction.
            Tap(notes, 0, 0); Tap(notes, 2, 1); Tap(notes, 4, 2); Tap(notes, 6, 3);

            // 8-40: steady stepping groove with off-beats.
            double[] grooveBeats = { 0, 1, 1.5, 2.5, 3, 4, 5, 5.5, 6.5, 7 };
            int[] grooveLanes = { 0, 2, 1, 3, 2, 0, 3, 1, 2, 0 };
            for (int start = 8, block = 0; start < 40; start += 8, block++)
                for (int i = 0; i < grooveBeats.Length; i++)
                    Tap(notes, start + grooveBeats[i], Rotate(grooveLanes[i], block));

            // 40-64: long holds in the outer lanes, short taps in the inner lanes.
            for (int start = 40; start < 64; start += 8)
            {
                Hold(notes, start, 0, 1.5);
                Tap(notes, start + 1.5, 1);
                Tap(notes, start + 2.5, 2);
                Hold(notes, start + 3.5, 3, 2.0);
                Tap(notes, start + 5.5, 0);
                Tap(notes, start + 6.5, 1);
                Tap(notes, start + 7, 2);
                Tap(notes, start + 7.5, 3);
            }

            // 64-88: eighth-note runs with paired notes.
            for (int start = 64; start < 88; start += 8)
            {
                Tap(notes, start, 0);
                Tap(notes, start + 0.5, 1);
                Tap(notes, start + 1, 2);
                Tap(notes, start + 1.5, 3);
                Tap(notes, start + 2, 0);
                Tap(notes, start + 2.5, 1);
                Tap(notes, start + 3, 2);
                Chord(notes, start + 4, 0, 2);
                Tap(notes, start + 4.5, 1);
                Tap(notes, start + 5, 3);
                Tap(notes, start + 5.5, 2);
                Tap(notes, start + 6, 0);
                Tap(notes, start + 6.5, 1);
                Tap(notes, start + 7, 3);
            }

            // 88-93: compact finish.
            Tap(notes, 88, 0); Tap(notes, 88.5, 1); Tap(notes, 89, 2); Tap(notes, 89.5, 3);
            Tap(notes, 90, 0); Tap(notes, 90.5, 1); Tap(notes, 91, 2);
            Chord(notes, 92, 0, 3); Tap(notes, 92.5, 1); Tap(notes, 93, 2);
        }

        private static void BuildSong2Notes(List<NoteSpec> notes)
        {
            // 0-16: eight-beat pulse in rotating lanes.
            int[] opening = { 0, 2, 1, 3 };
            for (int beat = 0; beat < 16; beat++)
                Tap(notes, beat, opening[beat % opening.Length]);

            // 16-40: syncopated groove.
            double[] grooveBeats = { 0, 0.5, 1.5, 2, 2.5, 3.5, 4.5, 5.5, 6, 6.5, 7 };
            int[] grooveLanes = { 0, 2, 1, 3, 0, 2, 0, 2, 3, 1, 0 };
            int[] chordLanesA = { 1, 1, 3, 2 };
            int[] chordLanesB = { 3, 3, 2, 0 };
            for (int start = 16, block = 0; start < 40; start += 8, block++)
            {
                for (int i = 0; i < grooveBeats.Length; i++)
                    Tap(notes, start + grooveBeats[i], Rotate(grooveLanes[i], block));
                Chord(notes, start + 4, Rotate(chordLanesA[block], block), Rotate(chordLanesB[block], block));
            }

            // 40-64: holds with delayed inner taps.
            for (int start = 40, block = 0; start < 64; start += 8, block++)
            {
                Hold(notes, start, Rotate(0, block), 2.0);
                Tap(notes, start + 1.5, Rotate(2, block));
                Tap(notes, start + 2.25, Rotate(1, block));
                Hold(notes, start + 3, Rotate(3, block), 2.5);
                Tap(notes, start + 5.5, Rotate(2, block));
                Tap(notes, start + 6.25, Rotate(0, block));
                Chord(notes, start + 7, Rotate(1, block), Rotate(3, block));
            }

            // 64-88: dense mixed patterns.
            for (int start = 64, block = 0; start < 88; start += 8, block++)
            {
                Tap(notes, start, Rotate(0, block));
                Tap(notes, start + 0.5, Rotate(1, block));
                Tap(notes, start + 1, Rotate(2, block));
                Tap(notes, start + 1.5, Rotate(3, block));
                Chord(notes, start + 2, Rotate(0, block), Rotate(2, block));
                Tap(notes, start + 2.5, Rotate(1, block));
                Tap(notes, start + 3, Rotate(3, block));
                Tap(notes, start + 3.5, Rotate(2, block));
                Tap(notes, start + 4, Rotate(0, block));
                Tap(notes, start + 4.5, Rotate(1, block));
                Tap(notes, start + 5.25, Rotate(3, block));
                Tap(notes, start + 5.5, Rotate(0, block));
                Chord(notes, start + 6, Rotate(1, block), Rotate(2, block));
                Tap(notes, start + 6.5, Rotate(3, block));
                Tap(notes, start + 7, Rotate(0, block));
                Tap(notes, start + 7.5, Rotate(1, block));
            }

            // 88-93: finish.
            Tap(notes, 88, 0); Tap(notes, 88.5, 1); Tap(notes, 89, 2); Tap(notes, 89.5, 3);
            Chord(notes, 90, 0, 2); Tap(notes, 90.5, 1); Tap(notes, 91, 3); Tap(notes, 91.5, 2);
            Chord(notes, 92, 0, 3); Tap(notes, 92.5, 1); Tap(notes, 93, 2);
        }

        private static void BuildSong3Notes(List<NoteSpec> notes)
        {
            // 0-8: opening call.
            Tap(notes, 0, 0); Tap(notes, 1, 2); Tap(notes, 2, 1); Tap(notes, 3, 3);
            Tap(notes, 4, 0); Tap(notes, 5, 2); Tap(notes, 6, 1); Tap(notes, 7, 3);

            // 8-32: syncopated patterns with paired notes.
            double[] blockBeats = { 0, 0.5, 1.5, 2, 2.5, 3.5, 4, 4.5, 5, 6, 6.5, 7 };
            int[] blockLanes = { 0, 1, 2, 3, 0, 1, 2, 0, 1, 2, 3, 0 };
            for (int start = 8, block = 0; start < 32; start += 8, block++)
            {
                for (int i = 0; i < blockBeats.Length; i++)
                {
                    if (Math.Abs(blockBeats[i] - 4) < 0.001) continue;
                    Tap(notes, start + blockBeats[i], Rotate(blockLanes[i], block));
                }
                Chord(notes, start + 4, Rotate(2, block), Rotate(3, block));
            }

            // 32-56: longer holds and close replies.
            for (int start = 32, block = 0; start < 56; start += 8, block++)
            {
                Hold(notes, start, Rotate(0, block), 1.5);
                Tap(notes, start + 1, Rotate(2, block));
                Tap(notes, start + 1.5, Rotate(1, block));
                Tap(notes, start + 2.5, Rotate(3, block));
                Hold(notes, start + 3, Rotate(1, block), 2.5);
                Tap(notes, start + 3.5, Rotate(0, block));
                Tap(notes, start + 4.5, Rotate(2, block));
                Chord(notes, start + 5.5, Rotate(0, block), Rotate(3, block));
                Tap(notes, start + 6.5, Rotate(2, block));
                Tap(notes, start + 7, Rotate(1, block));
            }

            // 56-72: mixed density.
            for (int start = 56, block = 0; start < 72; start += 8, block++)
            {
                Tap(notes, start, Rotate(0, block));
                Tap(notes, start + 0.5, Rotate(1, block));
                Tap(notes, start + 1, Rotate(2, block));
                Tap(notes, start + 1.5, Rotate(3, block));
                Chord(notes, start + 2, Rotate(0, block), Rotate(2, block));
                Tap(notes, start + 2.5, Rotate(1, block));
                Tap(notes, start + 3, Rotate(3, block));
                Tap(notes, start + 3.5, Rotate(2, block));
                Tap(notes, start + 4, Rotate(0, block));
                Hold(notes, start + 4.5, Rotate(1, block), 1.5);
                Tap(notes, start + 5.0, Rotate(3, block));
                Tap(notes, start + 5.5, Rotate(2, block));
                Tap(notes, start + 6, Rotate(0, block));
                Chord(notes, start + 6.5, Rotate(1, block), Rotate(3, block));
                Tap(notes, start + 7, Rotate(2, block));
            }

            // 72-78: finale.
            Tap(notes, 72, 0); Tap(notes, 72.5, 1); Tap(notes, 73, 2); Tap(notes, 73.5, 3);
            Chord(notes, 74, 0, 2); Tap(notes, 74.5, 1); Tap(notes, 75, 3); Tap(notes, 75.5, 2);
            Chord(notes, 76, 1, 3); Tap(notes, 76.5, 0); Tap(notes, 77, 2);
        }

        private static void BuildBossNotes(List<NoteSpec> notes)
        {
            // 0-16: full four-lane opening.
            int[] opening = { 0, 2, 1, 3 };
            for (int beat = 0; beat < 16; beat++)
                Tap(notes, beat, opening[beat % opening.Length]);

            // 16-48: driving syncopation.
            double[] driveBeats = { 0, 0.5, 1.5, 2, 2.5, 3.5, 4.5, 5.5, 6, 6.5, 7 };
            int[] driveLanes = { 0, 2, 1, 3, 0, 2, 0, 2, 3, 1, 0 };
            for (int start = 16, block = 0; start < 48; start += 8, block++)
            {
                for (int i = 0; i < driveBeats.Length; i++)
                    Tap(notes, start + driveBeats[i], Rotate(driveLanes[i], block));
                Chord(notes, start + 4, Rotate(1, block), Rotate(3, block));
            }

            // 48-80: holds and quick replies.
            for (int start = 48, block = 0; start < 80; start += 8, block++)
            {
                Hold(notes, start, Rotate(0, block), 1.5);
                Tap(notes, start + 1.5, Rotate(1, block));
                Tap(notes, start + 2.25, Rotate(2, block));
                Hold(notes, start + 3, Rotate(3, block), 2.5);
                Tap(notes, start + 5.5, Rotate(2, block));
                Tap(notes, start + 6.25, Rotate(0, block));
                Chord(notes, start + 7, Rotate(1, block), Rotate(3, block));
            }

            // 80-112: dense layered patterns.
            for (int start = 80, block = 0; start < 112; start += 8, block++)
            {
                Tap(notes, start, Rotate(0, block));
                Tap(notes, start + 0.5, Rotate(1, block));
                Tap(notes, start + 1, Rotate(2, block));
                Tap(notes, start + 1.5, Rotate(3, block));
                Chord(notes, start + 2, Rotate(0, block), Rotate(2, block));
                Tap(notes, start + 2.5, Rotate(1, block));
                Tap(notes, start + 3, Rotate(3, block));
                Tap(notes, start + 3.5, Rotate(2, block));
                Tap(notes, start + 4, Rotate(0, block));
                Tap(notes, start + 4.5, Rotate(1, block));
                Tap(notes, start + 5.25, Rotate(3, block));
                Tap(notes, start + 5.5, Rotate(0, block));
                Chord(notes, start + 6, Rotate(1, block), Rotate(2, block));
                Tap(notes, start + 6.5, Rotate(3, block));
                Tap(notes, start + 7, Rotate(0, block));
                Tap(notes, start + 7.5, Rotate(1, block));
            }

            // 112-136: final combined run with holds and pairs.
            for (int start = 112, block = 0; start < 136; start += 8, block++)
            {
                Tap(notes, start, Rotate(0, block));
                Tap(notes, start + 0.5, Rotate(2, block));
                Tap(notes, start + 1, Rotate(1, block));
                Tap(notes, start + 1.5, Rotate(3, block));
                Chord(notes, start + 2, Rotate(0, block), Rotate(1, block));
                Hold(notes, start + 3, Rotate(2, block), 1.5);
                Tap(notes, start + 3.5, Rotate(3, block));
                Tap(notes, start + 4, Rotate(0, block));
                Tap(notes, start + 4.5, Rotate(1, block));
                Tap(notes, start + 5.5, Rotate(3, block));
                Chord(notes, start + 6, Rotate(0, block), Rotate(2, block));
                Tap(notes, start + 6.5, Rotate(1, block));
                Tap(notes, start + 7, Rotate(2, block));
                Tap(notes, start + 7.5, Rotate(3, block));
            }

            // 136-144: closing burst.
            Tap(notes, 136, 0); Tap(notes, 136.5, 1); Tap(notes, 137, 2); Tap(notes, 137.5, 3);
            Chord(notes, 138, 0, 2); Tap(notes, 138.5, 1); Tap(notes, 139, 3);
            Hold(notes, 140, 0, 2); Tap(notes, 140.5, 1); Tap(notes, 141, 2); Tap(notes, 141.5, 3);
            Chord(notes, 143, 0, 3); Tap(notes, 143.5, 1);
        }

        // ------------------------------------------------------------------
        // Dialogue text (source of truth: documents/Mountain_Dialogue_Script.md)
        // ------------------------------------------------------------------

        private readonly struct LineText
        {
            public readonly string Speaker;
            public readonly string Text;
            public LineText(string speaker, string text) { Speaker = speaker; Text = text; }
        }

        private readonly struct GuardianTexts
        {
            public readonly LineText[] Locked;
            public readonly LineText[] FirstInvitation;
            public readonly LineText[] RepeatInvitation;
            public readonly LineText[] ReplayInvitation;
            public readonly LineText[] Failure;
            public readonly LineText[] Success;
            public readonly LineText[] SuccessMedium;
            public readonly LineText[] SuccessHigh;
            public GuardianTexts(LineText[] locked, LineText[] first, LineText[] repeat, LineText[] replay,
                LineText[] failure, LineText[] success,
                LineText[] successMedium = null, LineText[] successHigh = null)
            {
                Locked = locked; FirstInvitation = first; RepeatInvitation = repeat;
                ReplayInvitation = replay; Failure = failure; Success = success;
                SuccessMedium = successMedium; SuccessHigh = successHigh;
            }
        }

        private readonly struct GuideHintText
        {
            public readonly string RecordId;
            public readonly LineText[] First;
            public readonly LineText[] Repeat;
            public GuideHintText(string recordId, LineText[] first, LineText[] repeat)
            { RecordId = recordId; First = first; Repeat = repeat; }
        }

        private static LineText[] L(params string[] speakerAndText)
        {
            var lines = new LineText[speakerAndText.Length / 2];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = new LineText(speakerAndText[i * 2], speakerAndText[i * 2 + 1]);
            return lines;
        }

        private static GuideHintText[] GuideHints() => new[]
        {
            new GuideHintText("mountain_1",
                L("Old Spin", "We made it, child. Look how far the path climbs.",
                  "Boy", "It's colder up here. But the air is clear.",
                  "Old Spin", "One of the last songs came back to me on the climb. A cavegirl drummed it on the stone.",
                  "Old Spin", "Take the path up from here and look for the first clearing on the left."),
                L("Old Spin", "The first mountain song was with the cavegirl.",
                  "Old Spin", "Up the path, first clearing on the left.")),
            new GuideHintText("mountain_2",
                L("Old Spin", "Seven. Seven songs back, and the mountain is answering.",
                  "Old Spin", "The next one I wrote with a caveman. He beat it out on the cliff face.",
                  "Old Spin", "Follow the path east from the first clearing, then climb to the wide clearing on the right."),
                L("Old Spin", "The next song was with the caveman.",
                  "Old Spin", "East from the first clearing, then climb to the wide clearing on the right.")),
            new GuideHintText("mountain_3",
                L("Old Spin", "Eight. Eight songs, home again.",
                  "Boy", "One more?",
                  "Old Spin", "One more. I wrote it with a quiet monk, high on the mountain.",
                  "Old Spin", "Follow the path west, then climb to the high clearing on the left."),
                L("Old Spin", "The last mountain record is with the monk.",
                  "Old Spin", "Follow the path west, then climb to the high clearing on the left.")),
        };

        private static LineText[] GuideCompleteLines() => L(
            "Old Spin", "Nine. Nine songs, back in the album.",
            "Boy", "Then the record is complete.",
            "Old Spin", "Not quite. Listen... someone is still playing at the summit.",
            "Old Spin", "Rest first, child. Then climb to the top.");

        private static GuardianTexts Guardian1Dialogue() => new GuardianTexts(
            Array.Empty<LineText>(),
            L("Cavegirl", "You climbed all this way for an old song? Good.",
              "Cavegirl", "Old Spin and I beat this one out on the cave walls.",
              "Cavegirl", "Keep four lanes moving and the record is yours."),
            L("Cavegirl", "Back for another round? Good. The mountain likes a steady pulse.",
              "Cavegirl", "Four lanes, no slipping. Ready?"),
            L("Cavegirl", "You already carry that song.",
              "Cavegirl", "Play it again if you want a cleaner run."),
            L("Cavegirl", "Not yet. The beat rolled away down the slope.",
              "Cavegirl", "Shake out your hands and try again."),
            L("Cavegirl", "There it is. Strong and steady.",
              "Cavegirl", "Take the first mountain record. Tell Old Spin the peaks still sing."));

        private static GuardianTexts Guardian2Dialogue() => new GuardianTexts(
            L("Caveman", "The cavegirl's song comes first. Her clearing is below.",
              "Caveman", "The mountain only opens one door at a time."),
            L("Caveman", "You have the first song. I can feel its echo.",
              "Caveman", "Old Spin and I pounded this one out beneath the cliff.",
              "Caveman", "Keep your pace through the holds and it is yours."),
            L("Caveman", "The rhythm is still warm. Ready to carry it higher?",
              "Caveman", "Hold the long notes. Do not let go too soon."),
            L("Caveman", "You already earned this one.",
              "Caveman", "Another round? Let us see a cleaner climb."),
            L("Caveman", "You let go too early, or not early enough.",
              "Caveman", "Breathe. The cliff is not going anywhere."),
            L("Caveman", "Heavy and sure. Like stone.",
              "Caveman", "Take the second mountain record. One more waits above."));

        private static GuardianTexts BossDialogue() => new GuardianTexts(
            L("Summit DJ", "Not yet. Nine songs have to come home before the final set.",
              "Summit DJ", "Bring the whole album to the summit, then we'll talk."),
            L("Summit DJ", "You brought all nine records to the top of the mountain.",
              "Summit DJ", "Old Spin's album, whole again. I've been waiting to hear it finished.",
              "Summit DJ", "One last set, no record on the line. Just the summit, the speakers, and you.",
              "Summit DJ", "Think you can keep up with the final mix?"),
            L("Summit DJ", "The summit is still warm. Ready for another set?",
              "Summit DJ", "Same rules: all four lanes, no record on the line."),
            L("Summit DJ", "The summit already knows your name.",
              "Summit DJ", "One more set? The crowd up here never gets tired."),
            L("Summit DJ", "The mix slipped away. Shake it off and climb back to the decks.",
              "Summit DJ", "One more try. The summit isn't going anywhere."),
            L("Summit DJ", "That's it! Every record, every beat, all the way to the top.",
              "Summit DJ", "Old Spin's album is whole again. Listen to the mountain sing."),
            L("Summit DJ", "That's it! Every record is home, and the summit is glowing.",
              "Summit DJ", "Old Spin's album is whole again, and its songs carry across the peaks."),
            L("Summit DJ", "You didn't just finish the album. You made it shine.",
              "Summit DJ", "Every record, every star, all the way to the top. The summit will remember this set."));

        private static GuardianTexts Guardian3Dialogue() => new GuardianTexts(
            L("Mountain Monk", "The caveman's song must be returned first.",
              "Mountain Monk", "Climb back down. The order matters."),
            L("Mountain Monk", "You carry two mountain songs. The air is thin here.",
              "Mountain Monk", "Old Spin and I wrote this one with nothing but wind and a slow drum.",
              "Mountain Monk", "Use every lane you have learned. The record will follow."),
            L("Mountain Monk", "You return to the high clearing. Good.",
              "Mountain Monk", "Steady breath, steady hands."),
            L("Mountain Monk", "The mountain record is already yours.",
              "Mountain Monk", "Climb it again, if you wish. The summit is waiting."),
            L("Mountain Monk", "The wind took your rhythm. Listen for it again.",
              "Mountain Monk", "Rest. Then climb the pattern once more."),
            L("Mountain Monk", "All three mountain songs are awake.",
              "Mountain Monk", "Take the last record to Old Spin. Then go to the summit."));
    }
}
