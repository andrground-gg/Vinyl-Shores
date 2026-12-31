using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using VinylShores.Audio;
using VinylShores.Dialogue;
using VinylShores.Progress;
using VinylShores.UI;

namespace VinylShores.Rhythm
{
    public enum BeachChallengeState { Pending, Running, Failed, Completed }

    /// <summary>
    /// Bridge between a guardian's dialogue and the rhythm challenge.
    /// Dialogue closes -> challenge opens -> player returns -> result goes to RecordProgress.
    /// </summary>
    [RequireComponent(typeof(DialogueInteractable))]
    public sealed class BeachRhythmChallenge : MonoBehaviour
    {
        [Tooltip("Record awarded by this guardian (e.g. beach_1). Leave empty for a practice challenge that grants nothing.")]
        [SerializeField] private string recordId = "";
        [Tooltip("Optional rhythm challenge id when it differs from the awarded record id. Leave empty to use Record Id.")]
        [SerializeField] private string challengeIdOverride = "";

        [Header("Result hooks (for guardian dialogue variants)")]
        [Tooltip("Returned from a challenge whose best attempt was below 50%.")]
        public UnityEvent onChallengeFailed = new UnityEvent();
        [Tooltip("First passing result: the record has just been granted.")]
        public UnityEvent onRecordGranted = new UnityEvent();
        [Tooltip("Passing result after the record was already granted (replay).")]
        public UnityEvent onReplayPassed = new UnityEvent();

        private DialogueInteractable dialogue;
        private BeachRhythmOutcome? pendingReward;
        private RecordRewardView rewardView;

        public string RecordId => recordId;
        public string ChallengeId => string.IsNullOrEmpty(challengeIdOverride) ? recordId : challengeIdOverride;
        public bool IsFinalBossChallenge => string.Equals(ChallengeId, RecordCatalog.FinalBossChallengeId, StringComparison.Ordinal);
        public BeachChallengeState State { get; private set; } = BeachChallengeState.Pending;

        private void Awake() => dialogue = GetComponent<DialogueInteractable>();
        private void OnEnable() => dialogue.onDialogueFinished.AddListener(StartChallenge);
        private void OnDisable()
        {
            dialogue.onDialogueFinished.RemoveListener(StartChallenge);
            StopAllCoroutines();
            CompleteFirstReward();
        }

        private void StartChallenge()
        {
            if (State == BeachChallengeState.Running || BeachRhythmSession.IsActive) return;
            SpriteRenderer guardian = GetComponentInChildren<SpriteRenderer>();
            if (guardian == null || guardian.sprite == null)
            {
                Debug.LogError("Guardian has no visible sprite for the rhythm challenge.", this);
                return;
            }
            if (BeachRhythmSession.StartChallenge(gameObject.scene, guardian.sprite, ChallengeId, OnChallengeReturned))
                State = BeachChallengeState.Running;
        }

        private void OnChallengeReturned(BeachRhythmOutcome outcome)
        {
            if (pendingReward.HasValue) return;
            bool hadRecord = IsFinalBossChallenge
                ? RecordProgress.FinalBossDefeated
                : RecordProgress.HasRecord(recordId);
            if (!outcome.Attempted)
            {
                // The song never finished (e.g. audio failed to load): nothing changes.
                State = hadRecord ? BeachChallengeState.Completed : BeachChallengeState.Pending;
                Log($"returned without a finished attempt. State: {State}.");
                return;
            }

            if (!outcome.Passed)
            {
                State = hadRecord ? BeachChallengeState.Completed : BeachChallengeState.Failed;
                Log($"failed with best {outcome.BestPercentage:0.#}% (below 50%). Nothing granted. State: {State}.");
                onChallengeFailed.Invoke();
                return;
            }

            if (IsFinalBossChallenge)
            {
                State = BeachChallengeState.Completed;
                bool firstClear = RecordProgress.MarkFinalBossDefeated();
                if (firstClear)
                {
                    if (!TryGetComponent(out BeachDialogue response) || !response.TryShowSuccess())
                        dialogue.TryOpen(new[]
                        {
                            new DialogueLine { speaker = "Summit DJ", text = "That's it! Every record, every beat, all the way to the top." }
                        }, notifyFinished: false);
                }
                else
                {
                    onReplayPassed.Invoke();
                }
                Log($"passed with {outcome.BestPercentage:0.#}% ({outcome.Stars} stars). " +
                    (firstClear ? "Final boss cleared. " : "Final boss replay. ") +
                    "No record or stars awarded. " +
                    $"Records: {RecordProgress.CollectedCount}/{RecordCatalog.Count}, " +
                    $"total best stars: {RecordProgress.TotalBestStars}/{RecordProgress.MaxTotalStars}.");
                return;
            }

            if (string.IsNullOrEmpty(recordId))
            {
                State = BeachChallengeState.Completed;
                Log($"passed with {outcome.BestPercentage:0.#}% ({outcome.Stars} stars). Practice only: no record id.");
                return;
            }

            if (!hadRecord && RecordCatalog.IsRecord(recordId) && isActiveAndEnabled)
            {
                State = BeachChallengeState.Running;
                pendingReward = outcome;
                StartCoroutine(PlayFirstReward());
                return;
            }

            SubmitPassingResult(outcome);
        }

        private IEnumerator PlayFirstReward()
        {
            if (!TryGetComponent(out BeachDialogue response) || !response.TryShowSuccess())
                dialogue.TryOpen(new[]
                {
                    new DialogueLine { speaker = "Guardian", text = "You earned this record. Take it with you!" }
                }, notifyFinished: false);

            while (dialogue.IsShowingDialogue) yield return null;

            var hud = FindFirstObjectByType<RecordCollectionHUD>();
            if (hud != null && hud.gameObject.scene == gameObject.scene)
            {
                rewardView = hud.CreateRewardView(recordId, dialogue.Player);
                if (rewardView != null)
                {
                    dialogue.SetInteractionSuspended(true);
                    yield return rewardView.Play();
                }
            }
            CompleteFirstReward();
        }

        private void CompleteFirstReward()
        {
            if (!pendingReward.HasValue) return;
            BeachRhythmOutcome outcome = pendingReward.Value;
            pendingReward = null;
            if (rewardView != null)
            {
                rewardView.Close();
                rewardView = null;
                dialogue.SetInteractionSuspended(false);
            }
            SubmitPassingResult(outcome);
        }

        private void SubmitPassingResult(BeachRhythmOutcome outcome)
        {
            RecordSubmission result = RecordProgress.ReportChallengeResult(recordId, outcome.Stars);
            if (!result.Accepted)
            {
                // Unknown id (typo in the Inspector): RecordProgress already logged an error.
                State = BeachChallengeState.Pending;
                return;
            }
            State = BeachChallengeState.Completed;
            string areaProgress = RecordCatalog.TryGet(recordId, out var definition)
                ? $"{definition.Area}: {RecordProgress.GetCollectedCount(definition.Area)}/{RecordCatalog.RecordsPerArea}. "
                : $"Beach: {RecordProgress.GetCollectedCount(IslandArea.Beach)}/{RecordCatalog.RecordsPerArea}. ";
            // Final boss returns before this method; all records still use the catalog area.
            Log($"passed with {outcome.BestPercentage:0.#}% ({result.Stars} stars). " +
                (result.GrantedNow ? $"Record '{recordId}' GRANTED. " : $"Record '{recordId}' already owned, not granted again. ") +
                $"Best stars: {result.BestStars}. {areaProgress}" +
                $"Records: {RecordProgress.CollectedCount}/{RecordCatalog.Count}, total best stars: {RecordProgress.TotalBestStars}/{RecordProgress.MaxTotalStars}.");
            if (result.GrantedNow) onRecordGranted.Invoke();
            else onReplayPassed.Invoke();
        }

        private string AreaLabel =>
            IsFinalBossChallenge ? "Mountain boss" :
            RecordCatalog.TryGet(recordId, out var definition) ? definition.Area.ToString() : "Beach";

        private void Log(string message)
        {
            Debug.Log($"[{AreaLabel} record loop] {name}: {message}", this);
        }
    }

    /// <summary>Best result of one visit to the rhythm scene (restarts included).</summary>
    public readonly struct BeachRhythmOutcome
    {
        public string ChallengeId { get; }
        public int Attempts { get; }
        public double BestPercentage { get; }
        public bool Attempted => Attempts > 0;
        public int Stars => Attempted ? RhythmResultView.StarsForPercentage(BestPercentage) : 0;
        public bool Passed => Stars > 0;

        public BeachRhythmOutcome(string challengeId, int attempts, double bestPercentage)
        {
            ChallengeId = challengeId;
            Attempts = attempts;
            BestPercentage = bestPercentage;
        }
    }

    // Keeps the map and its runtime state intact while the challenge is open.
    public sealed class BeachRhythmSession : MonoBehaviour
    {
        private const string RhythmScenePath = "Assets/Scenes/Prototypes/RhythmPrototype.unity";
        private static BeachRhythmSession current;
        private Scene beach;
        private GameObject[] roots;
        private bool[] wasActive;
        private bool returning;
        private Sprite opponentSprite;
        private string challengeId;
        private Action<BeachRhythmOutcome> onReturned;
        private int attempts;
        private double bestPercentage;
        public static Sprite OpponentSprite => current != null ? current.opponentSprite : null;
        public static bool IsActive => current != null;
        public static string ReturnLabel
        {
            get
            {
                if (current == null) return "Return to beach";
                if (current.beach.name.StartsWith("Mountain", StringComparison.Ordinal)) return "Return to mountain";
                if (current.beach.name.StartsWith("Forest", StringComparison.Ordinal)) return "Return to forest";
                return "Return to beach";
            }
        }
        public static string ActiveChallengeId => current != null ? current.challengeId : null;

        /// <summary>Opens the rhythm scene. Returns false if a challenge is already open or the scene is missing.</summary>
        public static bool StartChallenge(Scene beachScene, Sprite sprite, string challengeId = "",
            Action<BeachRhythmOutcome> onReturned = null)
        {
            if (current != null) return false;
            if (!Application.CanStreamedLevelBeLoaded(RhythmScenePath))
            {
                Debug.LogError("RhythmPrototype is missing from the build scene list.");
                return false;
            }
            var sessionObject = new GameObject("BeachRhythmSession");
            DontDestroyOnLoad(sessionObject);
            current = sessionObject.AddComponent<BeachRhythmSession>();
            current.beach = beachScene;
            current.opponentSprite = sprite;
            current.challengeId = challengeId;
            current.onReturned = onReturned;
            current.StartCoroutine(current.OpenChallenge());
            return true;
        }

        /// <summary>Called by the rhythm controller each time a song finishes. Keeps the best attempt.</summary>
        public static void ReportResult(double percentage)
        {
            if (current == null || current.returning) return;
            if (current.attempts == 0 || percentage > current.bestPercentage) current.bestPercentage = percentage;
            current.attempts++;
        }

        private IEnumerator OpenChallenge()
        {
            // Let the dialogue close event finish before disabling its UI.
            yield return null;
            roots = beach.GetRootGameObjects();
            wasActive = new bool[roots.Length];
            for (int i = 0; i < roots.Length; i++)
            {
                wasActive[i] = roots[i].activeSelf;
                if (!wasActive[i]) continue;
                // Deactivating a GameObject can discard its AudioSource playback position.
                foreach (var audio in roots[i].GetComponentsInChildren<BeachAudio>())
                    if (audio.isActiveAndEnabled) audio.Suspend();
                roots[i].SetActive(false);
            }
            AsyncOperation load = SceneManager.LoadSceneAsync(RhythmScenePath, LoadSceneMode.Additive);
            if (load == null)
            {
                RestoreBeach();
                yield break;
            }
            yield return load;
            Scene rhythm = SceneManager.GetSceneByPath(RhythmScenePath);
            if (rhythm.IsValid() && rhythm.isLoaded) SceneManager.SetActiveScene(rhythm);
            else RestoreBeach();
        }

        public static void ReturnToBeach()
        {
            if (current != null && !current.returning) current.StartCoroutine(current.CloseChallenge());
        }

        private IEnumerator CloseChallenge()
        {
            returning = true;
            Scene rhythm = SceneManager.GetSceneByPath(RhythmScenePath);
            if (beach.IsValid() && beach.isLoaded) SceneManager.SetActiveScene(beach);
            if (rhythm.IsValid() && rhythm.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(rhythm);
                if (unload != null) yield return unload;
            }
            RestoreBeach();
        }

        private void RestoreBeach()
        {
            if (roots != null)
            {
                for (int i = 0; i < roots.Length; i++)
                    if (roots[i] != null && wasActive[i]) roots[i].SetActive(true);
            }
            current = null;
            // Report after the Beach is active again so listeners can show dialogue or prompts.
            var callback = onReturned;
            onReturned = null;
            var outcome = new BeachRhythmOutcome(challengeId, attempts, bestPercentage);
            Destroy(gameObject);
            if (callback == null) return;
            try { callback(outcome); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }
    }
}
