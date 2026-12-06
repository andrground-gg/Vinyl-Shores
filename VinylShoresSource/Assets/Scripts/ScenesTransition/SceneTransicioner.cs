using UnityEngine;
using UnityEngine.SceneManagement;
using VinylShores.Progress;

public class SceneTransicioner : MonoBehaviour
{
    [SerializeField] private string targetScene;
    [SerializeField] private string targetSpawnID;
    [SerializeField] private bool isLocked = false;
    [SerializeField] private GameObject blocker;
    [Tooltip("When assigned, this collider blocks the passage until all Beach records are collected.")]
    [SerializeField] private Collider2D beachRecordsGate;

    private bool IsLocked => isLocked ||
        (beachRecordsGate != null && !RecordProgress.IsAreaComplete(IslandArea.Beach));

    private void OnEnable()
    {
        if (beachRecordsGate == null)
            return;

        RecordProgress.Changed += OnRecordProgressChanged;
        ApplyLockState();
    }

    private void OnDisable()
    {
        if (beachRecordsGate != null)
            RecordProgress.Changed -= OnRecordProgressChanged;
    }

    private void Start()
    {
        if (beachRecordsGate == null)
            ApplyLockState();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (IsLocked || !other.CompareTag("Player"))
            return;

        SpawnPoint.NextSpawnId = targetSpawnID;
        SceneManager.LoadScene(targetScene);
    }

    public void Unlock()
    {
        isLocked = false;
        ApplyLockState();
    }

    private void OnRecordProgressChanged(RecordSubmission _) => ApplyLockState();

    private void ApplyLockState()
    {
        bool locked = IsLocked;
        if (blocker != null)
            blocker.SetActive(locked);
        if (beachRecordsGate != null)
            beachRecordsGate.isTrigger = !locked;
    }
}
