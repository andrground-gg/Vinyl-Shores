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
    }
}
