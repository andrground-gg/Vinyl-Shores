using UnityEngine;
using UnityEngine.SceneManagement;
using VinylShores.Core;
using VinylShores.Progress;

public class SceneTransicioner : MonoBehaviour
{
    [SerializeField] private string targetScene;
    [SerializeField] private string targetSpawnID;
    [SerializeField] private bool isLocked = false;
    [SerializeField] private GameObject blocker;
    [Tooltip("When assigned, this passage opens after the player brings all three Beach records to Old Spin.")]
    [SerializeField] private Collider2D beachRecordsGate;
    [Tooltip("When assigned, this passage opens once every record of Required Area is collected.")]
    [SerializeField] private Collider2D areaRecordsGate;
    [SerializeField] private IslandArea requiredArea = IslandArea.Forest;

    [SerializeField, Min(0f)] private float fadeSeconds;

    private bool IsLocked
    {
        get
        {
            if (beachRecordsGate != null) return !RecordProgress.Session.BeachExitOpened;
            if (areaRecordsGate != null) return !RecordProgress.IsAreaComplete(requiredArea);
            return isLocked;
        }
    }

    private Collider2D ActiveGate => beachRecordsGate != null ? beachRecordsGate : areaRecordsGate;

    private bool transitioning;

    /// <summary>True when the passage is open and crossing it loads the target scene.</summary>
    public bool IsOpen => !IsLocked;

    private void OnEnable()
    {
        if (areaRecordsGate != null) RecordProgress.Changed += HandleProgressChanged;
        ApplyLockState();
    }

    private void OnDisable()
    {
        if (areaRecordsGate != null) RecordProgress.Changed -= HandleProgressChanged;
    }

    private void HandleProgressChanged(RecordSubmission submission) => ApplyLockState();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (transitioning || SceneTransitionFade.IsRunning || IsLocked || !other.CompareTag("Player"))
            return;
        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"Scene '{targetScene}' is missing from the build scene list.", this);
            return;
        }

        // Load once, even if several player colliders touch the trigger in the same frame.
        transitioning = true;
        Debug.Log($"[Scene transition] Loading {targetScene} at '{targetSpawnID}'. " +
                  $"Records kept in session: {RecordProgress.CollectedCount}/{RecordCatalog.Count}.", this);
        if (fadeSeconds > 0)
        {
            var movement = other.GetComponentInParent<IPlayerMovementLock>();
            SceneTransitionFade.Load(targetScene, targetSpawnID, fadeSeconds, movement);
        }
        else
        {
            SpawnPoint.NextSpawnId = targetSpawnID;
            SceneManager.LoadScene(targetScene);
        }
    }

    public void Unlock()
    {
        if (beachRecordsGate != null)
            RecordProgress.Session.OpenBeachExit();
        else if (areaRecordsGate == null)
            isLocked = false;
        ApplyLockState();
    }

    private void ApplyLockState()
    {
        bool locked = IsLocked;
        if (blocker != null)
            blocker.SetActive(locked);
        Collider2D gate = ActiveGate;
        if (gate != null)
            gate.isTrigger = !locked;
    }
}
