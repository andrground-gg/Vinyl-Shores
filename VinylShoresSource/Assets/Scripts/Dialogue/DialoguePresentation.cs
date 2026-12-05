using System;
using TMPro;
using UnityEngine;

namespace VinylShores.Dialogue
{
    /// <summary>Variant 08: portrait with a small optional record at its lower corner.</summary>
    [DisallowMultipleComponent]
    public sealed class DialoguePresentation : MonoBehaviour
    {
        [SerializeField] private DialogueLocation location;
        [SerializeField] private DialogueFrameGraphic[] frames;
        [SerializeField] private UnityEngine.UI.Image portrait;
        [SerializeField] private Sprite boyPortrait;
        [SerializeField] private UnityEngine.UI.Image record;
        [SerializeField] private RectTransform interactionPrompt;
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text hint;

        public DialogueLocation Location
        {
            get => location;
            set
            {
                location = value;
                ApplyTheme();
            }
        }
        public bool RecordVisible => record != null && record.gameObject.activeSelf;
        public Sprite DisplayedPortrait => portrait != null ? portrait.sprite : null;

        private void Awake() => ApplyTheme();

        public void ApplyTheme()
        {
            if (frames == null) return;
            foreach (var frame in frames)
                if (frame != null) frame.Location = location;
        }

        public void Render(DialogueLine line, Sprite fallbackPortrait, Sprite recordArt, bool last)
        {
            bool isBoy = string.Equals(line?.speaker?.Trim(), "Boy", StringComparison.OrdinalIgnoreCase);
            Sprite npcPortrait = line?.portrait != null ? line.portrait : fallbackPortrait;
            portrait.sprite = isBoy ? boyPortrait : npcPortrait;
            portrait.enabled = portrait.sprite != null;
            record.sprite = isBoy ? null : recordArt;
            record.gameObject.SetActive(record.sprite != null);
            speaker.text = line?.speaker ?? string.Empty;
            body.text = line?.text ?? string.Empty;
            hint.text = last ? "CLOSE" : "CONTINUE";
        }

        public void Clear()
        {
            record.sprite = null;
            record.gameObject.SetActive(false);
            portrait.sprite = null;
            portrait.enabled = false;
        }

        internal bool TryGetPromptPosition(DialogueInteractable npc, Camera camera, out Vector2 position)
        {
            position = default;
            if (camera == null || interactionPrompt == null ||
                interactionPrompt.parent is not RectTransform parent) return false;

            Bounds bounds = npc.PromptBounds;
            Vector3 center = camera.WorldToScreenPoint(bounds.center);
            if (center.z <= 0 || !camera.pixelRect.Contains(center)) return false;

            Vector3 screenPoint = camera.WorldToScreenPoint(bounds.center + Vector3.up * bounds.extents.y);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out var point))
                return false;

            const float edgePadding = 8f;
            Rect canvas = parent.rect;
            Rect bubble = interactionPrompt.rect;
            var origin = new Vector2(point.x, point.y + 8f);
            origin = new Vector2(Mathf.Round(origin.x / 2f) * 2f, Mathf.Round(origin.y / 2f) * 2f);
            position.x = Mathf.Clamp(origin.x, canvas.xMin + edgePadding - bubble.xMin,
                canvas.xMax - edgePadding - bubble.xMax);
            position.y = Mathf.Clamp(origin.y, canvas.yMin + edgePadding - bubble.yMin,
                canvas.yMax - edgePadding - bubble.yMax);
            return true;
        }

        internal void PositionPrompt(Vector2 position) => interactionPrompt.localPosition = position;
    }
}
