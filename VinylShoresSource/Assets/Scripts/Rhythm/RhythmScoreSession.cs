using System;
using System.Collections.Generic;

namespace VinylShores.Rhythm
{
    public enum RhythmRating { None, Perfect, Good, Ok, Miss, EmptyPress }

    public readonly struct RhythmHitResult
    {
        public int NoteIndex { get; }
        public int Lane { get; }
        public RhythmRating Rating { get; }
        public double ErrorSeconds { get; }

        public RhythmHitResult(int noteIndex, int lane, RhythmRating rating, double errorSeconds = 0)
        {
            NoteIndex = noteIndex;
            Lane = lane;
            Rating = rating;
            ErrorSeconds = errorSeconds;
        }
    }

    /// <summary>Judges the song's explicit note list using calibrated timestamps, independently of frames.</summary>
    public sealed class RhythmScoreSession
    {
        private readonly RhythmRating[] ratings;
        private readonly RhythmChart chart;
        private readonly double perfectWindow;
        private readonly double goodWindow;
        private readonly double hitWindow;
        private readonly RhythmHitResult[] activeHolds;
        private readonly Dictionary<int, RhythmHitResult> pendingChords = new Dictionary<int, RhythmHitResult>();
        private const double ChordPressWindow = 0.085;
        private int earnedPoints;
        private int nextMissCheck;
        private const double BoundaryTolerance = 0.000000001;

        public event Action<RhythmHitResult> Judged;
        public int TotalNotes => ratings.Length;
        public int MaximumScore => TotalNotes * 100;
        public int Score => earnedPoints;
        public double ScorePercentage => 100.0 * Score / MaximumScore;
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int Perfects { get; private set; }
        public int Goods { get; private set; }
        public int Oks { get; private set; }
        public int Misses { get; private set; }
        public int ExtraPresses { get; private set; }
        public int ResolvedNotes { get; private set; }
        public double LastHitWindowEnd { get; }

        public RhythmScoreSession(RhythmChart chart, double perfectWindow = 0.05,
            double goodWindow = 0.1, double hitWindow = 0.15)
        {
            if (chart == null || chart.NoteCount <= 0 ||
                !IsFinite(perfectWindow) || !IsFinite(goodWindow) || !IsFinite(hitWindow) ||
                perfectWindow <= 0 || goodWindow < perfectWindow || hitWindow < goodWindow)
            {
                throw new ArgumentOutOfRangeException(nameof(chart), "Invalid chart or timing windows.");
            }
            ratings = new RhythmRating[chart.NoteCount];
            this.chart = chart;
            this.perfectWindow = perfectWindow;
            this.goodWindow = goodWindow;
            this.hitWindow = hitWindow;
            activeHolds = new RhythmHitResult[chart.LaneCount];
            double lastEnd = chart.GetNote(TotalNotes - 1).TimeSeconds + hitWindow;
            for (int i = 0; i < TotalNotes; i++)
                lastEnd = Math.Max(lastEnd, chart.GetNote(i).EndSeconds + hitWindow);
            LastHitWindowEnd = lastEnd;
        }

        public bool IsResolved(int noteIndex) => ratings[noteIndex] != RhythmRating.None;

        public bool IsHolding(int noteIndex)
        {
            var hold = activeHolds[chart.GetNote(noteIndex).Lane];
            return hold.Rating != RhythmRating.None && hold.NoteIndex == noteIndex;
        }

        public bool IsWaitingForChordPartner(int noteIndex) => pendingChords.ContainsKey(noteIndex);

        public void Advance(double songTime)
        {
            if (!IsFinite(songTime)) throw new ArgumentOutOfRangeException(nameof(songTime));
            while (true)
            {
                while (nextMissCheck < TotalNotes && (IsResolved(nextMissCheck) || IsHolding(nextMissCheck)))
                    nextMissCheck++;

                double missTime = nextMissCheck < TotalNotes
                    ? chart.GetNote(nextMissCheck).TimeSeconds + hitWindow + BoundaryTolerance
                    : double.PositiveInfinity;
                int expiredHoldLane = -1;
                int expiredChord = -1;
                double deadline = songTime;
                for (int lane = 0; lane < activeHolds.Length; lane++)
                {
                    var hold = activeHolds[lane];
                    if (hold.Rating == RhythmRating.None) continue;
                    double end = chart.GetNote(hold.NoteIndex).EndSeconds + hitWindow + BoundaryTolerance;
                    if (end >= deadline) continue;
                    expiredHoldLane = lane;
                    deadline = end;
                }
                foreach (var pending in pendingChords)
                {
                    double end = chart.GetNote(pending.Key).TimeSeconds + pending.Value.ErrorSeconds +
                        ChordPressWindow + BoundaryTolerance;
                    if (end >= deadline) continue;
                    expiredChord = pending.Key;
                    deadline = end;
                }

                // Preserve scoring order even when one frame crosses several deadlines.
                if (missTime < deadline)
                    MissNote(nextMissCheck++);
                else if (expiredChord >= 0)
                    MissNote(expiredChord);
                else if (expiredHoldLane >= 0)
                    FinishHold(expiredHoldLane, RhythmRating.Miss, hitWindow);
                else
                    break;
            }
        }

        public RhythmHitResult Press(int lane, double songTime)
        {
            if (lane < 0 || lane >= chart.LaneCount) throw new ArgumentOutOfRangeException(nameof(lane));
            if (!IsFinite(songTime)) throw new ArgumentOutOfRangeException(nameof(songTime));
            Advance(songTime);
            if (songTime < chart.GetNote(0).TimeSeconds - hitWindow - BoundaryTolerance ||
                songTime > LastHitWindowEnd + BoundaryTolerance || ResolvedNotes == TotalNotes ||
                activeHolds[lane].Rating != RhythmRating.None)
            {
                return new RhythmHitResult(-1, lane, RhythmRating.None);
            }
            int closest = -1;
            double closestDistance = double.MaxValue;
            for (int i = nextMissCheck; i < TotalNotes; i++)
            {
                var note = chart.GetNote(i);
                if (note.TimeSeconds > songTime + hitWindow + BoundaryTolerance) break;
                if (note.IsHold && songTime >= note.EndSeconds) continue;
                double distance = Math.Abs(songTime - note.TimeSeconds);
                if (note.Lane == lane && !IsResolved(i) && !IsWaitingForChordPartner(i) &&
                    distance <= hitWindow + BoundaryTolerance && distance < closestDistance)
                {
                    closest = i;
                    closestDistance = distance;
                }
            }
            if (closest < 0)
            {
                ExtraPresses++;
                Combo = 0;
                var empty = new RhythmHitResult(-1, lane, RhythmRating.EmptyPress);
                Judged?.Invoke(empty);
                return empty;
            }
            var hitNote = chart.GetNote(closest);
            int partner = chart.GetChordPartner(closest);
            var result = new RhythmHitResult(closest, lane, RateError(closestDistance), songTime - hitNote.TimeSeconds);
            if (hitNote.IsHold)
                activeHolds[lane] = result;
            else if (partner >= 0)
                PressChord(result, partner);
            else
                Resolve(result);
            return result;
        }

        public void Release(int lane, double songTime)
        {
            if (lane < 0 || lane >= chart.LaneCount) throw new ArgumentOutOfRangeException(nameof(lane));
            Advance(songTime);
            var hold = activeHolds[lane];
            if (hold.Rating == RhythmRating.None) return;
            double error = songTime - chart.GetNote(hold.NoteIndex).EndSeconds;
            FinishHold(lane, RateError(Math.Abs(error)), error);
        }

        private void FinishHold(int lane, RhythmRating releaseRating, double error)
        {
            var hold = activeHolds[lane];
            activeHolds[lane] = default;
            Resolve(new RhythmHitResult(hold.NoteIndex, lane, WorseRating(hold.Rating, releaseRating), error));
        }

        private void PressChord(RhythmHitResult result, int partner)
        {
            if (!pendingChords.TryGetValue(partner, out var first))
            {
                pendingChords.Add(result.NoteIndex, result);
                return;
            }

            pendingChords.Remove(partner);
            var rating = Math.Abs(first.ErrorSeconds - result.ErrorSeconds) <= ChordPressWindow + BoundaryTolerance
                ? WorseRating(first.Rating, result.Rating) : RhythmRating.Miss;
            Resolve(new RhythmHitResult(partner, first.Lane, rating, first.ErrorSeconds));
            Resolve(new RhythmHitResult(result.NoteIndex, result.Lane, rating, result.ErrorSeconds));
        }

        private void MissNote(int index)
        {
            int partner = chart.GetChordPartner(index);
            pendingChords.Remove(index);
            if (partner >= 0) pendingChords.Remove(partner);
            Resolve(new RhythmHitResult(index, chart.GetNote(index).Lane, RhythmRating.Miss));
            if (partner >= 0)
                Resolve(new RhythmHitResult(partner, chart.GetNote(partner).Lane, RhythmRating.Miss));
        }

        private RhythmRating RateError(double absoluteError)
        {
            if (absoluteError <= perfectWindow + BoundaryTolerance) return RhythmRating.Perfect;
            if (absoluteError <= goodWindow + BoundaryTolerance) return RhythmRating.Good;
            return absoluteError <= hitWindow + BoundaryTolerance ? RhythmRating.Ok : RhythmRating.Miss;
        }

        private static RhythmRating WorseRating(RhythmRating a, RhythmRating b) =>
            (RhythmRating)Math.Max((int)a, (int)b);

        private void Resolve(RhythmHitResult result)
        {
            ratings[result.NoteIndex] = result.Rating;
            ResolvedNotes++;
            switch (result.Rating)
            {
                case RhythmRating.Perfect: Perfects++; earnedPoints += 100; break;
                case RhythmRating.Good: Goods++; earnedPoints += 70; break;
                case RhythmRating.Ok: Oks++; earnedPoints += 40; break;
                case RhythmRating.Miss: Misses++; Combo = 0; break;
            }
            if (result.Rating != RhythmRating.Miss)
            {
                Combo++;
                BestCombo = Math.Max(BestCombo, Combo);
            }
            Judged?.Invoke(result);
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
