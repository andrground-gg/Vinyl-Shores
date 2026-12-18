using System;
using System.Collections.Generic;
using UnityEngine;

namespace VinylShores.Rhythm
{
    // The two original serialized lane indices are now the inner D and J lanes.
    public enum RhythmLane { Down = 0, Up = 1, Right = 2, Left = 3 }
    public enum RhythmLocation { Beach, Forest, Mountains }

    [Serializable]
    public struct RhythmNote
    {
        [Tooltip("Zero-based beat position. Fractions are supported: 2.5 is halfway between beats 2 and 3.")]
        [SerializeField, Min(0)] private double beat;
        [SerializeField] private RhythmLane lane;
        [Tooltip("Length of a hold in beats. Zero is a tap.")]
        [SerializeField, Min(0)] private double holdBeats;

        public double Beat => beat;
        public RhythmLane Lane => lane;
        public double HoldBeats => holdBeats;

        public RhythmNote(double beat, RhythmLane lane, double holdBeats = 0)
        {
            this.beat = beat;
            this.lane = lane;
            this.holdBeats = holdBeats;
        }
    }

    public readonly struct RhythmChartNote
    {
        public double TimeSeconds { get; }
        public int Lane { get; }
        public double HoldSeconds { get; }
        public double EndSeconds => TimeSeconds + HoldSeconds;
        public bool IsHold => HoldSeconds > 0;

        public RhythmChartNote(double timeSeconds, int lane, double holdSeconds = 0)
        {
            TimeSeconds = timeSeconds;
            Lane = lane;
            HoldSeconds = holdSeconds;
        }
    }

    /// <summary>Immutable timing snapshot shared by scoring and presentation during one attempt.</summary>
    public sealed class RhythmChart
    {
        private readonly RhythmChartNote[] notes;
        private readonly int[] chordPartners;
        public AudioClip Track { get; }
        public string TrackTitle { get; }
        public double Bpm { get; }
        public double FirstBeatOffsetSeconds { get; }
        public double SecondsPerBeat => 60.0 / Bpm;
        public double DurationSeconds { get; }
        public RhythmLocation Location { get; }
        public int LaneCount { get; }
        public int NoteCount => notes.Length;
        public RhythmChartNote GetNote(int index) => notes[index];
        public int GetChordPartner(int index) => chordPartners[index];

        internal RhythmChart(AudioClip track, double bpm, double firstBeatOffsetSeconds, RhythmChartNote[] notes,
            int[] chordPartners, RhythmLocation location, string trackTitle, int laneCount)
        {
            Track = track;
            TrackTitle = trackTitle;
            Bpm = bpm;
            FirstBeatOffsetSeconds = firstBeatOffsetSeconds;
            DurationSeconds = (double)track.samples / track.frequency;
            this.notes = notes;
            this.chordPartners = chordPartners;
            LaneCount = laneCount;
            Location = location;
        }
    }

    [CreateAssetMenu(fileName = "RhythmSong", menuName = "Vinyl Shores/Rhythm Song")]
    public sealed class RhythmSong : ScriptableObject
    {
        [SerializeField] private AudioClip track;
        [SerializeField] private string trackTitle;
        [Tooltip("Collectible record artwork for this song. Use a Point-filtered pixel sprite.")]
        [SerializeField] private Sprite recordSprite;
        [SerializeField] private RhythmLocation location;
        [SerializeField, Range(2, 4)] private int laneCount = 2;
        [SerializeField, Min(1)] private double bpm = 100;
        [Tooltip("Time of beat zero from the start of the audio file, in seconds. Not device calibration.")]
        [SerializeField, Min(0)] private double firstBeatOffsetSeconds;
        [Tooltip("Extra individual notes, combined with pattern placements.")]
        [SerializeField] private List<RhythmNote> notes = new List<RhythmNote>();
        [SerializeField] private List<RhythmPatternPlacement> patterns = new List<RhythmPatternPlacement>();

        public int LaneCount => laneCount;
        public RhythmLocation Location => location;
        public string TrackTitle => string.IsNullOrWhiteSpace(trackTitle) && track != null ? track.name : trackTitle?.Trim();
        public Sprite RecordSprite => recordSprite;

        public bool TryCreateChart(out RhythmChart chart, out string error)
        {
            chart = null;
            error = null;
            if (track == null || track.frequency <= 0 || track.samples <= 0)
                error = "Assign an audio track to the song asset.";
            else if (!IsFinite(bpm) || bpm <= 0)
                error = "Song BPM must be a positive, finite number.";
            else if (!IsFinite(firstBeatOffsetSeconds) || firstBeatOffsetSeconds < 0)
                error = "First beat offset must be a finite number of seconds, at least zero.";
            else if ((int)location < 0 || (int)location > 2)
                error = "Choose Beach, Forest, or Mountains for the song location.";

            else if (laneCount < 2 || laneCount > 4)
                error = "Choose two, three, or four lanes for the song.";

            if (error != null) return false;

            var expanded = notes != null ? new List<RhythmNote>(notes) : new List<RhythmNote>();
            if (patterns != null)
            {
                foreach (var placement in patterns)
                    if (!placement.TryAppend(expanded, out error)) return false;
            }
            if (expanded.Count == 0 || expanded.Count > int.MaxValue / 100)
            {
                error = "The song needs notes or pattern placements.";
                return false;
            }

            double duration = (double)track.samples / track.frequency;
            var timedNotes = new RhythmChartNote[expanded.Count];
            for (int i = 0; i < expanded.Count; i++)
            {
                var note = expanded[i];
                double time = firstBeatOffsetSeconds + note.Beat * (60.0 / bpm);
                double hold = note.HoldBeats * (60.0 / bpm);
                if (note.Beat < 0 || !IsFinite(time) || time < 0 || !IsFinite(hold) || hold < 0 ||
                    time + hold >= duration || (int)note.Lane < 0 || (int)note.Lane >= laneCount)
                {
                    error = $"Note {i}: choose an active lane and a non-negative beat and length that fit the track.";
                    return false;
                }
                timedNotes[i] = new RhythmChartNote(time, (int)note.Lane, hold);
            }
            Array.Sort(timedNotes, (a, b) =>
            {
                int order = a.TimeSeconds.CompareTo(b.TimeSeconds);
                return order != 0 ? order : a.Lane.CompareTo(b.Lane);
            });
            var laneEnds = new double[laneCount];
            Array.Fill(laneEnds, double.NegativeInfinity);
            foreach (var note in timedNotes)
            {
                if (note.TimeSeconds <= laneEnds[note.Lane] + 0.000000001)
                {
                    error = $"Overlapping notes on {(RhythmLane)note.Lane} at {note.TimeSeconds:F3} seconds.";
                    return false;
                }
                laneEnds[note.Lane] = note.EndSeconds;
            }
            var chordPartners = new int[timedNotes.Length];
            Array.Fill(chordPartners, -1);
            for (int i = 1; i < timedNotes.Length; i++)
            {
                var previous = timedNotes[i - 1];
                var current = timedNotes[i];
                if (Math.Abs(current.TimeSeconds - previous.TimeSeconds) > 0.000000001) continue;
                if (chordPartners[i - 1] >= 0 || previous.IsHold || current.IsHold)
                {
                    error = $"At {current.TimeSeconds:F3} seconds, use at most two simultaneous tap notes.";
                    return false;
                }
                chordPartners[i - 1] = i;
                chordPartners[i] = i - 1;
            }
            chart = new RhythmChart(track, bpm, firstBeatOffsetSeconds, timedNotes, chordPartners, location,
                TrackTitle, laneCount);
            return true;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
