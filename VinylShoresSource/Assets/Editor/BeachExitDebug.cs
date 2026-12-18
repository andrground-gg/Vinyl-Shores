using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VinylShores.Progress;

/// <summary>
/// Play Mode shortcut to test the Beach exit without playing three songs.
/// Reports a 1-star result (as if a challenge was passed with 50-69%) for the next missing
/// Beach record, through the same RecordProgress API the rhythm challenges use.
/// </summary>
public static class BeachExitDebug
{
    private const string MenuPath = "Tools/Vinyl Shores/Debug/Grant Next Beach Record (1 star)";
    private static InputAction grantBeachRecords;

    [InitializeOnLoadMethod]
    private static void InitializeHotkey()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        AssemblyReloadEvents.beforeAssemblyReload += UnbindHotkey;
        if (EditorApplication.isPlaying) BindHotkey();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            BindHotkey();
        else if (state == PlayModeStateChange.ExitingPlayMode)
            UnbindHotkey();
    }

    private static void BindHotkey()
    {
        if (grantBeachRecords != null) return;
        grantBeachRecords = new InputAction("Grant Missing Beach Records", InputActionType.Button, "<Keyboard>/f8");
        grantBeachRecords.performed += OnGrantBeachRecords;
        grantBeachRecords.Enable();
    }

    private static void UnbindHotkey()
    {
        grantBeachRecords?.Dispose();
        grantBeachRecords = null;
    }

    private static void OnGrantBeachRecords(InputAction.CallbackContext context)
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Beach") return;
        while (RecordProgress.TryGetNextMissingRecord(IslandArea.Beach, out _))
            GrantNextBeachRecord();
    }

    [MenuItem(MenuPath)]
    public static void GrantNextBeachRecord()
    {
        if (!RecordProgress.TryGetNextMissingRecord(IslandArea.Beach, out RecordDefinition next))
        {
            Debug.Log("[Beach exit debug] The Beach is already complete.");
            return;
        }
        RecordProgress.ReportChallengeResult(next.Id, 1);
        Debug.Log($"[Beach exit debug] Granted {next.Id} with 1 star. Beach: " +
                  $"{RecordProgress.GetCollectedCount(IslandArea.Beach)}/{RecordCatalog.RecordsPerArea}.");
    }

    [MenuItem(MenuPath, true)]
    private static bool CanGrant() => EditorApplication.isPlaying;
}
