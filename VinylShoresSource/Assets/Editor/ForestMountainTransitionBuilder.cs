using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VinylShores.Dialogue;
using VinylShores.Progress;

namespace VinylShores.EditorTools
{
    /// <summary>
    /// Wires the Forest -> Mountain transition under the stone arch where the
    /// Forest Monk stands, unlocks it with all three Forest records, sets the
    /// Forest guide's arch-open line and exposes the Mountain scene to builds.
    /// WARNING: saving Forest.unity from the editor rewrites most of the scene
    /// YAML. The current scene was patched minimally by hand; run this only when
    /// a full scene re-save is acceptable, otherwise re-apply the same edits by
    /// hand and keep these constants in sync with MountainContentChecks.
    /// </summary>
    public static class ForestMountainTransitionBuilder
    {
        public const string ForestScenePath = "Assets/Scenes/Forest_Level/Forest.unity";
        public const string TransitionObjectName = "ForestToMountain";
        public const string GuideObjectName = "Forest_Guide";
        public const string Guardian3ObjectName = "Forest_Guardian_3";
        public const string TargetSceneName = "Mountain";
        public const string TargetSpawnId = "FromForest";

        public const float ArchX = -36.5f;
        public const float ArchY = 33.5f;
        public const float GateWidth = 1.4f;
        public const float GateHeight = 1.4f;
        public const float GateFadeSeconds = 0.3f;

        // Move the Monk one cell east so the arch opening stays walkable.
        public static readonly Vector2 Guardian3Position = new Vector2(-35.5f, 32.5f);
        public const string ArchOpenLine = "The arch is open. Rest, then we'll see what's left up there.";

        [MenuItem("Tools/Vinyl Shores/Build Forest Mountain Transition")]
        public static void BuildForestMountainTransition()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before building the Forest transition.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ForestScenePath) == null)
            {
                Debug.LogError("Forest scene is missing: " + ForestScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ForestScenePath, OpenSceneMode.Single);

            GameObject transitionObject = FindRoot(scene, TransitionObjectName);
            if (transitionObject == null) transitionObject = new GameObject(TransitionObjectName);
            transitionObject.transform.position = new Vector3(ArchX, ArchY, 0f);

            BoxCollider2D gate = transitionObject.GetComponent<BoxCollider2D>();
            if (gate == null) gate = transitionObject.AddComponent<BoxCollider2D>();
            gate.size = new Vector2(GateWidth, GateHeight);
            gate.offset = Vector2.zero;
            // Closed by default in the saved scene; SceneTransicioner refreshes it on load.
            gate.isTrigger = false;

            SceneTransicioner transition = transitionObject.GetComponent<SceneTransicioner>();
            if (transition == null) transition = transitionObject.AddComponent<SceneTransicioner>();
            SerializedObject transitionSerialized = new SerializedObject(transition);
            transitionSerialized.FindProperty("targetScene").stringValue = TargetSceneName;
            transitionSerialized.FindProperty("targetSpawnID").stringValue = TargetSpawnId;
            transitionSerialized.FindProperty("isLocked").boolValue = false;
            transitionSerialized.FindProperty("blocker").objectReferenceValue = null;
            transitionSerialized.FindProperty("beachRecordsGate").objectReferenceValue = null;
            transitionSerialized.FindProperty("areaRecordsGate").objectReferenceValue = gate;
            transitionSerialized.FindProperty("requiredArea").intValue = (int)IslandArea.Forest;
            transitionSerialized.FindProperty("fadeSeconds").floatValue = GateFadeSeconds;
            transitionSerialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject guardian3 = FindRoot(scene, Guardian3ObjectName);
            if (guardian3 == null)
            {
                Debug.LogError("Forest scene has no " + Guardian3ObjectName + ".");
                return;
            }
            guardian3.transform.position = new Vector3(Guardian3Position.x, Guardian3Position.y, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guardian3.transform);

            GameObject guideObject = FindRoot(scene, GuideObjectName);
            BeachDialogue guide = guideObject != null ? guideObject.GetComponent<BeachDialogue>() : null;
            if (guide == null)
            {
                Debug.LogError("Forest scene has no " + GuideObjectName + " with BeachDialogue.");
                return;
            }
            SerializedObject guideSerialized = new SerializedObject(guide);
            guideSerialized.FindProperty("beachExit").objectReferenceValue = transition;
            SerializedProperty complete = guideSerialized.FindProperty("beachComplete");
            SerializedProperty gateOpen = guideSerialized.FindProperty("beachCompleteGateOpen");
            int sourceCount = complete != null ? complete.arraySize : 0;
            if (sourceCount == 0)
            {
                Debug.LogError("Forest guide has no Forest-complete lines to build the arch-open variant.");
                return;
            }
            gateOpen.arraySize = sourceCount;
            for (int i = 0; i < sourceCount; i++)
            {
                SerializedProperty source = complete.GetArrayElementAtIndex(i);
                SerializedProperty destination = gateOpen.GetArrayElementAtIndex(i);
                destination.FindPropertyRelative("speaker").stringValue =
                    source.FindPropertyRelative("speaker").stringValue;
                destination.FindPropertyRelative("portrait").objectReferenceValue =
                    source.FindPropertyRelative("portrait").objectReferenceValue;
                destination.FindPropertyRelative("text").stringValue = i == sourceCount - 1
                    ? ArchOpenLine
                    : source.FindPropertyRelative("text").stringValue;
            }
            guideSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ForestScenePath))
            {
                Debug.LogError("Could not save " + ForestScenePath + ".");
                return;
            }

            EnsureMountainInBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Forest -> Mountain transition built in " + ForestScenePath + ".");
        }

        private static void EnsureMountainInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path != MountainRouteLayout.ScenePath) continue;
                scenes[i] = new EditorBuildSettingsScene(MountainRouteLayout.ScenePath, true);
                found = true;
                break;
            }
            if (!found)
                scenes.Add(new EditorBuildSettingsScene(MountainRouteLayout.ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root;
            return null;
        }
    }
}
