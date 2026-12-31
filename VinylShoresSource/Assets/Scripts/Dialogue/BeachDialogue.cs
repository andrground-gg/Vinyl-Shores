using System;
using UnityEngine;
using VinylShores.Progress;
using VinylShores.Rhythm;

namespace VinylShores.Dialogue
{
    [RequireComponent(typeof(DialogueInteractable))]
    public sealed class BeachDialogue : MonoBehaviour, IDialogueSource
    {
        [Serializable]
        private struct GuideHint
        {
            public string RecordId;
            public DialogueLine[] First;
            public DialogueLine[] Repeat;
        }

        [Header("Old Spin")]
        [SerializeField] private IslandArea area = IslandArea.Beach;
        [SerializeField] private GuideHint[] guideHints;
        [SerializeField] private DialogueLine[] beachComplete;
        [Tooltip("Beach-complete lines used once the exit to the Forest is actually open.")]
        [SerializeField] private DialogueLine[] beachCompleteGateOpen;
        [Tooltip("The Beach -> Forest transition whose open state picks the gate-open lines.")]
        [SerializeField] private SceneTransicioner beachExit;

        [Header("Guardian")]
        [SerializeField] private string requiredRecord;
        [Tooltip("Final challenge gate: the dialogue stays locked until all nine records are collected.")]
        [SerializeField] private bool requiresAllRecords;
        [SerializeField] private DialogueLine[] locked;
        [SerializeField] private DialogueLine[] firstInvitation;
        [SerializeField] private DialogueLine[] repeatInvitation;
        [SerializeField] private DialogueLine[] replayInvitation;
        [SerializeField] private DialogueLine[] failure;
        [SerializeField] private DialogueLine[] success;
        [Header("Final Boss star tiers")]
        [Tooltip("Final boss success lines with 15-21 total best stars.")]
        [SerializeField] private DialogueLine[] successMedium;
        [Tooltip("Final boss success lines with 22-27 total best stars.")]
        [SerializeField] private DialogueLine[] successHigh;

        private DialogueInteractable dialogue;
        private BeachRhythmChallenge challenge;
        private string lastHint;
        private bool invited;

        private void Awake()
        {
            dialogue = GetComponent<DialogueInteractable>();
            challenge = GetComponent<BeachRhythmChallenge>();
        }

        private void OnEnable()
        {
            if (challenge != null)
                challenge.onChallengeFailed.AddListener(ShowFailure);
            else if (beachExit != null)
                dialogue.onDialogueFinished.AddListener(beachExit.Unlock);
        }

        private void OnDisable()
        {
            if (challenge != null)
                challenge.onChallengeFailed.RemoveListener(ShowFailure);
            else if (beachExit != null)
                dialogue.onDialogueFinished.RemoveListener(beachExit.Unlock);
        }

        public DialogueLine[] GetLines(out bool notifyFinished)
        {
            notifyFinished = false;
            if (challenge == null) return GetGuideLines(out notifyFinished);

            if (!string.IsNullOrEmpty(requiredRecord) && !RecordProgress.HasRecord(requiredRecord))
                return locked;
            if (requiresAllRecords && !RecordProgress.AllRecordsCollected)
                return locked;

            notifyFinished = true;
            if (ChallengeAlreadyCleared()) return replayInvitation;
            if (invited) return repeatInvitation;

            invited = true;
            return firstInvitation;
        }

        private bool ChallengeAlreadyCleared()
        {
            if (challenge.IsFinalBossChallenge) return RecordProgress.FinalBossDefeated;
            return !string.IsNullOrEmpty(challenge.RecordId) && RecordProgress.HasRecord(challenge.RecordId);
        }

        private DialogueLine[] GetGuideLines(out bool notifyFinished)
        {
            notifyFinished = false;
            if (!RecordProgress.TryGetNextMissingRecord(area, out var next))
            {
                notifyFinished = beachExit != null && !beachExit.IsOpen;
                return beachExit != null && beachExit.IsOpen && beachCompleteGateOpen != null &&
                       beachCompleteGateOpen.Length > 0
                    ? beachCompleteGateOpen
                    : beachComplete;
            }

            foreach (var hint in guideHints)
            {
                if (hint.RecordId != next.Id) continue;
                bool repeated = lastHint == next.Id;
                lastHint = next.Id;
                return repeated ? hint.Repeat : hint.First;
            }

            Debug.LogError($"Old Spin has no hint for {next.Id}.", this);
            return Array.Empty<DialogueLine>();
        }

        private void ShowFailure()
        {
            if (!RecordProgress.HasRecord(challenge.RecordId))
                dialogue.TryOpen(failure, notifyFinished: false);
        }

        internal bool TryShowSuccess()
        {
            DialogueLine[] lines = success;
            if (challenge != null && challenge.IsFinalBossChallenge)
            {
                FinalBossStarTier tier = RecordProgress.FinalBossEndingTier;
                if (tier == FinalBossStarTier.High && successHigh != null && successHigh.Length > 0)
                    lines = successHigh;
                else if (tier == FinalBossStarTier.Medium && successMedium != null && successMedium.Length > 0)
                    lines = successMedium;
            }
            return lines != null && lines.Length > 0 && dialogue.TryOpen(lines, notifyFinished: false);
        }
    }
}
