using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VinylShores.Progress;

namespace VinylShores.Rhythm
{
    public enum RhythmPlaybackState { Ready, Loading, CountIn, Playing, Finished, Error }

    /// <summary>Plays rhythm charts against the DSP clock and reports the result to the active challenge.</summary>
    public sealed class RhythmPrototypeController : MonoBehaviour
    {
        [Header("Track")]
        [SerializeField] private RhythmSong song;
        [SerializeField] private RhythmSong beachSong;
        [SerializeField] private RhythmSong beachSong2;
        [SerializeField] private RhythmSong beachSong3;
        [SerializeField] private RhythmSong forestSong1;
        [SerializeField] private RhythmSong forestSong2;
        [SerializeField] private RhythmSong forestSong3;
        [SerializeField] private RhythmSong mountainSong1;
        [SerializeField] private RhythmSong mountainSong2;
        [SerializeField] private RhythmSong mountainSong3;
        [SerializeField] private RhythmSong mountainBossSong;
        [SerializeField] private AudioSource countInSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField, Min(0.1f)] private double leadSeconds = 2.4;

        [Header("Local display calibration")]
        [Tooltip("Positive values make notes and count-in digits appear later. Does not change audio timing.")]
        [SerializeField, Range(-500, 500)] private float visualDelayMilliseconds;

        [Header("Hit windows (milliseconds)")]
        [SerializeField, Min(1)] private double perfectWindowMilliseconds = 50;
        [SerializeField, Min(1)] private double goodWindowMilliseconds = 100;
        [SerializeField, Min(1)] private double hitWindowMilliseconds = 150;

        [Header("Scene references")]
        [SerializeField] private RhythmLaneView[] lanes;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private TMP_Text readyTitle;
        [SerializeField] private TMP_Text trackTitle;
        [SerializeField] private TMP_Text readyMessage;
        [SerializeField] private UnityEngine.UI.Button startButton;
        [SerializeField] private TMP_Text startButtonText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text elapsedText;
        [SerializeField] private TMP_Text durationText;
        [SerializeField] private TMP_Text playbackTimeText;
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private RectTransform progressTrack;
        [SerializeField] private RhythmStageView stageView;
        [SerializeField] private RhythmComboView comboView;
        [SerializeField] private RhythmResultView resultView;

        private double countStartDsp;
        private double musicStartDsp;
        private double loadStartedDsp;
        private bool configured;
        private bool previousListenerPause;
        private const int CountInBeats = 4;
        private const double PreparationSeconds = 0.2;
        private const string CalibrationPreference = "VinylShores.RhythmPrototype.VisualDelayMs";
        private const string BeachSongCalibrationPreference = "VinylShores.BeachSong1.VisualDelayMs.v2";
        private const float BeachSongDefaultDelayMilliseconds = 110f;
        private float defaultVisualDelayMilliseconds;
        private string calibrationPreferenceKey;
        // Indexed by RhythmLane. The available keys are DJ, DJL, or ADJL from left to right.
        private static readonly string[] LaneKeys = { "d", "j", "l", "a" };
        private static readonly string[] ArrowKeys = { "downArrow", "upArrow", "rightArrow", "leftArrow" };
        private readonly InputAction[] laneActions = new InputAction[LaneKeys.Length];
        private const float LaneSpacing = 116;
        private int activeLaneCount;
        private RhythmChart chart;
        private AudioClip countInSample;
        private AudioClip countInClick;
        private AudioSource[] countSources;
        private double firstBeatDsp;
        public RhythmScoreSession Scoring { get; private set; }
        public RhythmChart Chart => chart;

        public RhythmPlaybackState State { get; private set; } = RhythmPlaybackState.Ready;
        public bool IsPaused { get; private set; }
        private bool IsPlayingAttempt => State == RhythmPlaybackState.CountIn || State == RhythmPlaybackState.Playing;
        public double SecondsPerBeat => chart != null ? chart.SecondsPerBeat : 0;
        public int TotalNotes => chart != null ? chart.NoteCount : 0;
        public double SongTime => State == RhythmPlaybackState.Finished ? DurationSeconds :
            State == RhythmPlaybackState.CountIn || State == RhythmPlaybackState.Playing ?
            AudioSettings.dspTime - musicStartDsp : 0;
        public double MusicStartDsp => musicStartDsp;
        public double CountStartDsp => countStartDsp;
        public double FirstBeatDsp => firstBeatDsp;
        public double DurationSeconds => chart != null ? chart.DurationSeconds : 0;
        public float VisualDelayMilliseconds => visualDelayMilliseconds;
        public double VisualSongTime => State == RhythmPlaybackState.CountIn || State == RhythmPlaybackState.Playing ?
            SongTime - visualDelayMilliseconds / 1000.0 : SongTime;

        private void Awake()
        {
            configured = countInSource != null && countInSource.clip != null && musicSource != null && countInSource != musicSource &&
                leadSeconds > 0 && lanes != null && lanes.Length == LaneKeys.Length &&
                readyPanel != null && readyTitle != null && readyMessage != null && startButton != null &&
                startButtonText != null && countText != null && elapsedText != null && durationText != null &&
                progressFill != null && progressTrack != null && stageView != null && stageView.IsConfigured &&
                comboView != null && comboView.IsConfigured && resultView != null && resultView.IsConfigured &&
                perfectWindowMilliseconds > 0 && goodWindowMilliseconds >= perfectWindowMilliseconds &&
                hitWindowMilliseconds >= goodWindowMilliseconds;
            if (configured)
            {
                for (int i = 0; i < lanes.Length; i++)
                    configured &= lanes[i] != null && lanes[i].IsConfigured && lanes[i].LaneIndex == i;
            }
            if (!configured)
            {
                Debug.LogError("Rhythm prototype has missing or invalid Inspector references.", this);
                enabled = false;
                return;
            }
            countInSample = countInSource.clip;
            ConfigureSource(musicSource);
            countSources = new AudioSource[CountInBeats];
            countSources[0] = countInSource;
            for (int i = 1; i < CountInBeats; i++)
            {
                var beatObject = new GameObject("CountInBeat" + (i + 1));
                beatObject.transform.SetParent(transform, false);
                countSources[i] = beatObject.AddComponent<AudioSource>();
                countSources[i].outputAudioMixerGroup = countInSource.outputAudioMixerGroup;
                countSources[i].volume = countInSource.volume;
            }
            foreach (var source in countSources) ConfigureSource(source);
            for (int i = 0; i < lanes.Length; i++)
            {
                int lane = i;
                lanes[i].Initialize();
                var action = new InputAction("Rhythm" + LaneKeys[i].ToUpperInvariant(),
                    InputActionType.Button, "<Keyboard>/" + LaneKeys[i]);
                action.AddBinding("<Keyboard>/" + ArrowKeys[i]);
                action.performed += context => JudgeInput(lane, context.time);
                action.canceled += context => ReleaseInput(lane, context.time);
                laneActions[i] = action;
            }
            bool usesBeachCalibration = BeachRhythmSession.IsActive ||
                (song != null && (song == beachSong || song == beachSong2 || song == beachSong3));
            calibrationPreferenceKey = usesBeachCalibration ? BeachSongCalibrationPreference : CalibrationPreference;
            defaultVisualDelayMilliseconds = usesBeachCalibration ? BeachSongDefaultDelayMilliseconds : visualDelayMilliseconds;
            SetVisualDelay(PlayerPrefs.GetFloat(calibrationPreferenceKey, defaultVisualDelayMilliseconds));
            startButton.onClick.AddListener(BeginPlayback);
            countText.text = "";
            UpdateProgress(0);
        }

        private static void ConfigureSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0;
            source.pitch = 1;
            source.Stop();
        }

        public void BeginPlayback()
        {
            if (!configured || !isActiveAndEnabled || State == RhythmPlaybackState.Loading ||
                (IsPlayingAttempt && !IsPaused)) return;
            // Cancel the old scheduled audio before releasing the DSP clock on restart.
            StopPlayback();
            ClearPause();
            if (!PrepareSong()) return;
            State = RhythmPlaybackState.Loading;
            readyPanel.SetActive(false);
            startButton.interactable = false;
            countText.text = "Loading audio...";
            UpdateProgress(0);
            loadStartedDsp = AudioSettings.dspTime;
            if (!RequestAudioData(chart.Track) || !RequestAudioData(countInSample)) FailLoading();
            else if (AudioLoaded()) SchedulePlayback();
        }

        private RhythmSong SelectedSong => BeachRhythmSession.IsActive
            ? BeachRhythmSession.ActiveChallengeId switch
            {
                "beach_2" => beachSong2,
                "beach_3" => beachSong3,
                "forest_1" => forestSong1,
                "forest_2" => forestSong2,
                "forest_3" => forestSong3,
                "mountain_1" => mountainSong1,
                "mountain_2" => mountainSong2,
                "mountain_3" => mountainSong3,
                "mountain_boss" => mountainBossSong,
                _ => beachSong
            }
            : song;

        private void LayoutLanes(int laneCount)
        {
            activeLaneCount = laneCount;
            for (int i = 0; i < lanes.Length; i++)
            {
                bool active = i < laneCount;
                lanes[i].gameObject.SetActive(active);
                if (!active) continue;
                int column = laneCount == 4 ? (i + 1) % 4 : i;
                var rect = (RectTransform)lanes[i].transform;
                rect.anchoredPosition = new Vector2((column - (laneCount - 1) * 0.5f) * LaneSpacing, rect.anchoredPosition.y);
                laneActions[i].Enable();
            }
            float laneWidth = ((RectTransform)lanes[0].transform).rect.width;
            stageView.SetLaneGroupWidth((laneCount - 1) * LaneSpacing + laneWidth);
        }

        private bool PrepareSong()
        {
            RhythmSong selectedSong = SelectedSong;
            if (selectedSong == null)
            {
                FailLoading("Assign a Rhythm Song asset on RhythmPlayback.");
                return false;
            }
            if (!selectedSong.TryCreateChart(out var preparedChart, out string error))
            {
                FailLoading(error);
                return false;
            }
            chart = preparedChart;
            musicSource.clip = chart.Track;
            stageView.ApplyLocation(chart.Location);
            if (trackTitle != null) trackTitle.text = chart.TrackTitle;
            ResetScoring();
            return true;
        }

        private static bool RequestAudioData(AudioClip clip)
        {
            return clip.loadState == AudioDataLoadState.Loaded || clip.loadState == AudioDataLoadState.Loading || clip.LoadAudioData();
        }

        private bool AudioLoaded() => chart.Track.loadState == AudioDataLoadState.Loaded &&
            countInSample.loadState == AudioDataLoadState.Loaded;

        private bool PrepareCountInClick()
        {
            if (countInClick != null) return true;
            // Reuse only the first metronome click; the original OGG is never edited.
            int frames = Math.Min(countInSample.samples, Math.Max(1, (int)(countInSample.frequency * 0.12)));
            var samples = new float[frames * countInSample.channels];
            if (!countInSample.GetData(samples, 0)) return false;
            countInClick = AudioClip.Create("Rhythm count-in click", frames, countInSample.channels, countInSample.frequency, false);
            countInClick.SetData(samples, 0);
            return true;
        }

        private void SchedulePlayback()
        {
            if (!PrepareCountInClick())
            {
                FailLoading("Could not read the count-in metronome. Its audio data must be decompressed on load.");
                return;
            }
            double countDuration = CountInBeats * SecondsPerBeat;
            double firstNoteAfterBeatZero = chart.GetNote(0).TimeSeconds - chart.FirstBeatOffsetSeconds;
            double preRoll = Math.Max(Math.Max(countDuration, chart.FirstBeatOffsetSeconds), leadSeconds - firstNoteAfterBeatZero);
            firstBeatDsp = AudioSettings.dspTime + PreparationSeconds + preRoll + Math.Max(0, -visualDelayMilliseconds / 1000.0);
            countStartDsp = firstBeatDsp - countDuration;
            musicStartDsp = firstBeatDsp - chart.FirstBeatOffsetSeconds;
            for (int i = 0; i < CountInBeats; i++)
            {
                double start = countStartDsp + i * SecondsPerBeat;
                countSources[i].clip = countInClick;
                countSources[i].PlayScheduled(start);
                countSources[i].SetScheduledEndTime(start + Math.Min((double)countInClick.samples / countInClick.frequency, SecondsPerBeat));
            }
            musicSource.PlayScheduled(musicStartDsp);
            musicSource.SetScheduledEndTime(musicStartDsp + DurationSeconds);
            State = RhythmPlaybackState.CountIn;
            stageView.Begin(musicStartDsp, chart, visualDelayMilliseconds);
            countText.text = "Get ready";
        }

        private void Update()
        {
            if (!configured) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && IsPlayingAttempt)
            {
                if (IsPaused) ResumePlayback();
                else PausePlayback();
                return;
            }
            if (IsPaused) return;
            if (keyboard != null)
            {
                if (keyboard.spaceKey.wasPressedThisFrame) BeginPlayback();
                if (keyboard.minusKey.wasPressedThisFrame) SaveVisualDelay(visualDelayMilliseconds - 10);
                if (keyboard.equalsKey.wasPressedThisFrame) SaveVisualDelay(visualDelayMilliseconds + 10);
                if (keyboard.backspaceKey.wasPressedThisFrame) SaveVisualDelay(defaultVisualDelayMilliseconds);
            }
            if (State == RhythmPlaybackState.Loading)
            {
                if (AudioLoaded()) SchedulePlayback();
                else if (chart.Track.loadState == AudioDataLoadState.Failed || countInSample.loadState == AudioDataLoadState.Failed ||
                    AudioSettings.dspTime - loadStartedDsp > 10) FailLoading();
                return;
            }
            if (State != RhythmPlaybackState.CountIn && State != RhythmPlaybackState.Playing) return;
            double now = AudioSettings.dspTime;
            double audioTime = now - musicStartDsp;
            double time = audioTime - visualDelayMilliseconds / 1000.0;
            Scoring.Advance(time);
            // Let both the scheduled audio and the delayed display finish before resetting.
            if (audioTime >= DurationSeconds && time >= Math.Max(DurationSeconds, Scoring.LastHitWindowEnd + 0.000001))
            {
                StopPlayback();
                State = RhythmPlaybackState.Finished;
                UpdateProgress(DurationSeconds);
                BeachRhythmSession.ReportResult(Scoring.ScorePercentage);
                ShowReady(RhythmResultView.StarsForPercentage(Scoring.ScorePercentage) > 0 ? "Challenge passed" : "Try that beat again",
                    $"Perfect: {Scoring.Perfects}   Good: {Scoring.Goods}   OK: {Scoring.Oks}\n" +
                    $"Miss: {Scoring.Misses}   Extra presses: {Scoring.ExtraPresses}\n" +
                    $"Best combo: {Scoring.BestCombo}", "Restart");
                resultView.Show(Scoring);
                return;
            }
            State = now < firstBeatDsp ? RhythmPlaybackState.CountIn : RhythmPlaybackState.Playing;
            double timeFromFirstBeat = time - chart.FirstBeatOffsetSeconds;
            double countElapsed = timeFromFirstBeat + CountInBeats * SecondsPerBeat;
            countText.text = countElapsed < 0 ? "Get ready" : timeFromFirstBeat < 0 ?
                (Math.Min(CountInBeats - 1, (int)(countElapsed / SecondsPerBeat)) + 1).ToString() : "";
            for (int i = 0; i < activeLaneCount; i++) lanes[i].Render(time, chart, leadSeconds, Scoring);
            UpdateProgress(Math.Max(0, time));
        }

        private void ResetScoring()
        {
            if (Scoring != null) Scoring.Judged -= OnJudged;
            Scoring = new RhythmScoreSession(chart, perfectWindowMilliseconds / 1000,
                goodWindowMilliseconds / 1000, hitWindowMilliseconds / 1000);
            Scoring.Judged += OnJudged;
            resultView.ResetView();
        }

        private double EventSongTime(double inputEventTime)
        {
            // Use the time of the input event rather than the frame in which it was delivered.
            return VisualSongTime - (InputState.currentTime - inputEventTime);
        }

        private void JudgeInput(int lane, double inputEventTime)
        {
            if (!isActiveAndEnabled || IsPaused || !IsPlayingAttempt) return;
            lanes[lane].Press();
            Scoring.Press(lane, EventSongTime(inputEventTime));
        }

        private void ReleaseInput(int lane, double inputEventTime)
        {
            if (!isActiveAndEnabled || IsPaused || !IsPlayingAttempt) return;
            Scoring.Release(lane, EventSongTime(inputEventTime));
        }

        private void OnJudged(RhythmHitResult result)
        {
            bool missed = result.Rating == RhythmRating.Miss || result.Rating == RhythmRating.EmptyPress;
            Color color = missed ? new Color(0.98f, 0.35f, 0.32f) : result.Rating == RhythmRating.Perfect ?
                new Color(0.96f, 0.78f, 0.49f) : new Color(0.65f, 0.9f, 0.8f);
            lanes[result.Lane].ShowJudgement(result, color);
            comboView.SetCombo(Scoring.Combo);
            stageView.Judge(result, Scoring.Combo);
        }

        private void PausePlayback()
        {
            previousListenerPause = AudioListener.pause;
            // The listener also freezes DSP time, keeping scheduled counts, notes and music in sync.
            AudioListener.pause = true;
            IsPaused = true;
            resultView.ShowPause(ResumePlayback, BeachRhythmSession.IsActive ? ExitPausedChallenge : null);
            readyPanel.SetActive(true);
            resultView.SelectResumeButton();
        }

        private void ResumePlayback()
        {
            if (!IsPaused) return;
            double resumeTime = VisualSongTime;
            ClearPause();
            // A release during pause takes effect at the frozen chart time.
            for (int i = 0; i < activeLaneCount; i++)
                if (!laneActions[i].IsPressed()) Scoring.Release(i, resumeTime);
        }

        private void ClearPause()
        {
            if (!IsPaused) return;
            readyPanel.SetActive(false);
            resultView.ResetView();
            IsPaused = false;
            AudioListener.pause = previousListenerPause;
        }

        private void ExitPausedChallenge()
        {
            if (!IsPaused || !BeachRhythmSession.IsActive) return;
            // No result is submitted for the interrupted attempt. Completed retries still count.
            enabled = false;
            BeachRhythmSession.ReturnToBeach();
        }

        public void SetVisualDelay(float milliseconds)
        {
            if (float.IsNaN(milliseconds) || float.IsInfinity(milliseconds))
                throw new ArgumentOutOfRangeException(nameof(milliseconds));
            visualDelayMilliseconds = Mathf.Clamp(milliseconds, -500, 500);
            if (stageView != null) stageView.SetCalibration(visualDelayMilliseconds);
        }

        private void SaveVisualDelay(float milliseconds)
        {
            SetVisualDelay(milliseconds);
            PlayerPrefs.SetFloat(calibrationPreferenceKey, visualDelayMilliseconds);
            PlayerPrefs.Save();
        }

        private void UpdateProgress(double time)
        {
            if (playbackTimeText != null)
                playbackTimeText.text = FormatTime(time) + " / " + FormatTime(DurationSeconds);
            elapsedText.text = FormatTime(time);
            durationText.text = FormatTime(DurationSeconds);
            progressFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                progressTrack.rect.width * (float)Math.Clamp(time / Math.Max(DurationSeconds, 0.001), 0, 1));
        }

        private static string FormatTime(double seconds)
        {
            int whole = (int)Math.Max(0, seconds);
            return (whole / 60) + ":" + (whole % 60).ToString("00");
        }

        private void ShowReady(string title, string message, string buttonLabel, float messageSize = 30)
        {
            readyTitle.text = title;
            readyMessage.text = message;
            readyMessage.fontSize = messageSize;
            startButtonText.text = buttonLabel;
            startButton.interactable = true;
            readyPanel.SetActive(true);
        }

        private void FailLoading(string message = "Could not load the audio. Please try again.")
        {
            StopPlayback();
            if (resultView != null) resultView.ResetView();
            State = RhythmPlaybackState.Error;
            ShowReady("Song unavailable", message, "Try again");
            resultView.ShowReturnButton(false);
        }

        private void StopPlayback()
        {
            if (countSources != null) foreach (var source in countSources) if (source != null) source.Stop();
            if (musicSource != null) musicSource.Stop();
            if (lanes != null) foreach (var lane in lanes) if (lane != null) lane.Clear();
            if (countText != null) countText.text = "";
            if (stageView != null) stageView.Finish();
            if (comboView != null) comboView.ResetView();
        }

        private void OnDisable()
        {
            foreach (var action in laneActions) action?.Disable();
            StopPlayback();
            ClearPause();
            if (stageView != null) stageView.ResetView();
            if (resultView != null) resultView.ResetView();
            State = RhythmPlaybackState.Ready;
        }

        private void OnEnable()
        {
            if (!configured) return;
            var selected = SelectedSong;
            LayoutLanes(Mathf.Clamp(selected != null ? selected.LaneCount : 2, 2, lanes.Length));
            if (selected != null)
            {
                stageView.ApplyLocation(selected.Location);
                if (trackTitle != null) trackTitle.text = selected.TrackTitle;
            }
            if (BeachRhythmSession.IsActive)
                stageView.SetOpponentSprite(BeachRhythmSession.OpponentSprite);
            State = RhythmPlaybackState.Ready;
            string challengeId = BeachRhythmSession.ActiveChallengeId;
            if (!RecordProgress.HasRecord(challengeId))
            {
                (string title, string guide) = challengeId switch
                {
                    "beach_1" => ("Your first duel", "D or Down Arrow     J or Up Arrow\n" +
                        "Press as notes reach the markers.\n" + RhythmResultView.StarThresholds),
                    "beach_2" => ("Hold notes", "Use D and J. Press when the head hits the marker.\n" +
                        "Release when the square hits the marker."),
                    "forest_1" => ("Three lanes", "L or Right Arrow is your third lane.\n" +
                        "Press D, J and L as notes reach their markers."),
                    "forest_2" => ("Paired notes", "When two notes line up, press both keys together\n" +
                        "as the notes reach the markers."),
                    "mountain_1" => ("Four lanes", "A or Left Arrow is your fourth lane.\n" +
                        "Press D, J, L and A as notes reach their markers."),
                    "mountain_2" => ("Long holds", "Hold the long notes, then release when the\n" +
                        "square reaches the marker."),
                    "mountain_3" => ("Mountain wind", "Keep all four lanes moving. Paired notes need\n" +
                        "both keys together."),
                    "mountain_boss" => ("Summit duel", "Everything you have learned, all four lanes.\n" +
                        "Press D, J, L and A as notes reach their markers."),
                    _ => (null, null)
                };
                if (guide != null)
                {
                    resultView.ResetView();
                    ShowReady(title, guide, "Start", messageSize: 24);
                    resultView.ShowReturnButton(false);
                    return;
                }
            }
            readyPanel.SetActive(false);
            BeginPlayback();
        }

        private void OnDestroy()
        {
            foreach (var action in laneActions) action?.Dispose();
            if (countInClick != null) Destroy(countInClick);
            if (Scoring != null) Scoring.Judged -= OnJudged;
            if (startButton != null) startButton.onClick.RemoveListener(BeginPlayback);
        }
    }
}
