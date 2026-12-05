using System;
using TMPro;
using UnityEngine;
using VinylShores.Progress;
using VinylShores.Rhythm;

namespace VinylShores.UI
{
    /// <summary>Read-only exploration view of the nine records in the current session.</summary>
    public sealed class RecordCollectionHUD : MonoBehaviour
    {
        [Serializable]
        private sealed class Slot
        {
            [SerializeField] internal string recordId;
            [SerializeField] internal RhythmSong song;
            [Tooltip("Temporary artwork until this record has a song asset.")]
            [SerializeField] internal Sprite fallbackSprite;
            [SerializeField] internal UnityEngine.UI.Image image;
        }

        [SerializeField] private TMP_Text counter;
        [SerializeField] private Sprite emptySprite;
        [SerializeField] private Sprite celebrationJump;
        [SerializeField] private Sprite celebrationLift;
        [SerializeField] private Slot[] slots = Array.Empty<Slot>();
        private string pulsingRecord;
        private float pulseStarted;
        private const float PulseDuration = 0.32f;

        private void OnEnable()
        {
            RecordProgress.Changed += OnProgressChanged;
            pulsingRecord = null;
            Refresh();
        }

        private void OnDisable()
        {
            RecordProgress.Changed -= OnProgressChanged;
            pulsingRecord = null;
            ResetScale();
        }

        private void OnProgressChanged(RecordSubmission result)
        {
            Refresh();
            if (!result.GrantedNow) return;
            ResetScale();
            pulsingRecord = result.RecordId;
            pulseStarted = Time.unscaledTime;
        }

        private void Update()
        {
            if (pulsingRecord == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - pulseStarted) / PulseDuration);
            float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
            foreach (var slot in slots)
                if (slot != null && slot.image != null && slot.recordId == pulsingRecord)
                    slot.image.rectTransform.localScale = Vector3.one * scale;
            if (t >= 1f) pulsingRecord = null;
        }

        public void Refresh()
        {
            if (counter != null) counter.text = $"{RecordProgress.CollectedCount}/{RecordCatalog.Count}";
            foreach (var slot in slots)
            {
                if (slot == null || slot.image == null) continue;
                slot.image.sprite = RecordProgress.HasRecord(slot.recordId) ? ArtworkFor(slot) : emptySprite;
                slot.image.color = Color.white;
            }
        }

        internal RecordRewardView CreateRewardView(string recordId, Transform player)
        {
            Camera camera = Camera.main;
            if (player == null || camera == null || !isActiveAndEnabled ||
                transform is not RectTransform canvasRect) return null;

            foreach (var slot in slots)
            {
                if (slot == null || slot.recordId != recordId) continue;
                Sprite artwork = ArtworkFor(slot);
                return artwork != null
                    ? new RecordRewardView(canvasRect, player, camera, artwork, celebrationJump, celebrationLift)
                    : null;
            }
            return null;
        }

        private static Sprite ArtworkFor(Slot slot) =>
            slot.song != null && slot.song.RecordSprite != null ? slot.song.RecordSprite : slot.fallbackSprite;

        private void ResetScale()
        {
            foreach (var slot in slots)
                if (slot != null && slot.image != null) slot.image.rectTransform.localScale = Vector3.one;
        }
    }
}
