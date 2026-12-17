using UnityEditor;
using UnityEngine;
using VinylShores.Progress;

/// <summary>
/// Play Mode shortcut to test the Beach exit without playing three songs.
/// Reports a 1-star result (as if a challenge was passed with 50-69%) for the next missing
/// Beach record, through the same RecordProgress API the rhythm challenges use.
/// </summary>
public static class BeachExitDebug
{
    private const string MenuPath = "Tools/Vinyl Shores/Debug/Grant Next Beach Record (1 star)";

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
