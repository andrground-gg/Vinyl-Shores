using UnityEngine;
using VinylShores.Rhythm;

namespace VinylShores.Dialogue
{
    /// <summary>Artwork belongs to the NPC, independently of its dialogue branches.</summary>
    [DisallowMultipleComponent]
    public sealed class DialogueAppearance : MonoBehaviour
    {
        [SerializeField] private Sprite portrait;
        [SerializeField] private RhythmSong song;
        [Tooltip("Optional record art for a guardian whose song is not authored yet. Leave empty for ordinary NPCs.")]
        [SerializeField] private Sprite recordArtwork;

        public Sprite Portrait => portrait;
        public Sprite RecordArtwork => song != null && song.RecordSprite != null ? song.RecordSprite : recordArtwork;
    }
}
