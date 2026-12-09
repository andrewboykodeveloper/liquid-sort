using System;
using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum PotionScreen
    {
        Menu,
        Story,
        Lesson,
        Result,

        LoadFailed,
    }

    public enum PotionStep
    {
        None = 0,
        T1 = 1,
        T2 = 2,
        T3 = 3,
        T4 = 4,
    }

    public enum PotionCue
    {
        Step,
        Help,
        Wrong,
    }

    public enum PotionStart
    {
        Begin,
        Continue,
        Repeat,
    }

    public enum PotionTapKind
    {
        Ignored,
        Wrong,
        Selected,
        Deselected,
        Poured,
    }

    public readonly struct PotionTap
    {
        public PotionTap(PotionTapKind kind, int bottle, PourResult pour)
        {
            Kind = kind;
            Bottle = bottle;
            Pour = pour;
        }

        public PotionTapKind Kind { get; }

        public int Bottle { get; }

        public PourResult Pour { get; }
    }

    public interface ILessonHost
    {
        GuidedLesson Lesson { get; }

        bool OnLesson { get; }

        bool SaveFailed { get; }

        int Attempt { get; }

        PotionTap Tap(int bottle);

        bool Help();

        void PourShown();

        void Wait(float seconds);
    }

    public sealed class FirstPotion : ILessonHost
    {
        public const string Key = "first-potion";
        public const string BackupKey = Key + "-backup";

        public const string DamagedKey = Key + "-damaged";

        public const string LevelId = "T00";
        public const int LevelRevision = 1;
        public const int Capacity = 4;
        public const string Layout = "AAA A =AAAA";
        public const int Cards = 4;
        public const int Steps = 4;

        public const int Goal = 2;

        private const string AttemptPrefix = "t00-";

        private readonly LessonSave _save;
        private bool _won;
        private readonly WrittenFact _written = new WrittenFact();

        public FirstPotion(ISaveStorage storage, bool sound)
        {
            _save = new LessonSave(storage, Key);
            var level = new LevelInfo(0, LevelId, LevelRevision, 0UL, LevelLabel.Normal, Capacity, TipKind.None, Array.Empty<Move>(), Layout);
            Lesson = new GuidedLesson(level, new[] { new Move(0, Goal), new Move(1, Goal) }, new[] { 1, 2 });
            Sound = sound;
            Fresh();
            Load();
        }

        public static string LayoutHash { get; } = PotionSnapshot.Hash(Layout);

        public static string AfterFirstPour { get; } = FirstPour();

        public GuidedLesson Lesson { get; }

        public PotionPhase Phase { get; private set; }

        public PotionScreen Screen { get; private set; }

        public int Card { get; private set; }

        public int Attempt { get; private set; }

        public string AttemptId => AttemptPrefix + Attempt.ToString("D4", CultureInfo.InvariantCulture);

        public bool Completed { get; private set; }

        public bool Sound { get; private set; }

        public Puzzle Puzzle => Lesson.Puzzle;

        public PotionCue Cue => Lesson.Cue;

        public int HelpCount => Lesson.HelpCount;

        public bool Moving => Lesson.Moving;

        public bool OnLesson => Screen == PotionScreen.Lesson;

        public bool SaveFailed => _save.Failed;

        public string SaveProblem => _save.Problem;

        public string BackupProblem => _save.BackupProblem;

        public string LoadProblem => _save.LoadProblem;

        public bool UsedBackup { get; private set; }

        public LessonLoad Loaded { get; private set; }

        public IPathFacts Facts { get; set; }

        public IReadOnlyList<string> ValidStates => Lesson.States;

        public PotionStart StartKind => Phase == PotionPhase.Menu ? PotionStart.Begin : Phase == PotionPhase.Result ? PotionStart.Repeat : PotionStart.Continue;

        public int Filled => Lesson.Filled;

        public int FilledShown => Lesson.FilledShown;

        public PotionStep Step => Screen == PotionScreen.Lesson ? (PotionStep)Lesson.Step : PotionStep.None;

        public int Required => Step == PotionStep.None ? -1 : Lesson.Required;

        public string Snapshot => MakeSnapshot().ToJson();

        public void Begin()
        {
            if (Screen != PotionScreen.Menu)
            {
                return;
            }

            switch (Phase)
            {
                case PotionPhase.Menu:
                    Phase = PotionPhase.Story;
                    Card = 1;
                    Screen = PotionScreen.Story;
                    Persist();
                    break;
                case PotionPhase.Story:
                    Screen = PotionScreen.Story;
                    break;
                case PotionPhase.Lesson:
                    Lesson.Settle();
                    Screen = PotionScreen.Lesson;
                    break;
                default:
                    NewAttempt();
                    break;
            }
        }

        public void Next()
        {
            if (Screen != PotionScreen.Story)
            {
                return;
            }

            if (Card < Cards)
            {
                Card++;
                Persist();
                return;
            }

            OpenLesson();
        }

        public void Skip()
        {
            if (Screen == PotionScreen.Story)
            {
                OpenLesson();
            }
        }

        public void Home()
        {
            if ((Screen != PotionScreen.Story && Screen != PotionScreen.Lesson && Screen != PotionScreen.Result) || SaveFailed)
            {
                return;
            }

            _won = false;
            Lesson.Settle();
            Screen = PotionScreen.Menu;
            Persist();
        }

        public PotionTap Tap(int bottle)
        {
            if (Screen != PotionScreen.Lesson || SaveFailed)
            {
                return new PotionTap(PotionTapKind.Ignored, bottle, default);
            }

            PotionTap tap = Lesson.Tap(bottle);
            if (tap.Kind != PotionTapKind.Poured)
            {
                return tap;
            }

            if (tap.Pour.Won)
            {
                Phase = PotionPhase.Result;
                Completed = true;
            }

            Persist();
            if (tap.Pour.Won)
            {
                string attempt = AttemptId;
                int moves = Lesson.Puzzle.History.Count;
                _written.After(SaveFailed, () => Facts?.LessonCompleted(LevelId, attempt, moves));
            }

            return tap;
        }

        public void PourShown()
        {
            if (!Lesson.Moving)
            {
                return;
            }

            Lesson.PourShown();
            if (Phase == PotionPhase.Result && Screen == PotionScreen.Lesson)
            {
                Screen = PotionScreen.Result;
                _won = true;
            }
        }

        public bool TakeWin()
        {
            bool won = _won;
            _won = false;
            return won;
        }

        public bool Help()
        {
            bool shown = Screen == PotionScreen.Lesson && !SaveFailed && Lesson.Help();
            if (shown)
            {
                Facts?.HintShown(LevelId, -1);
            }

            return shown;
        }

        public void Again()
        {
            if (Screen == PotionScreen.Result)
            {
                NewAttempt();
            }
        }

        public void Wait(float seconds)
        {
            if (Screen == PotionScreen.Lesson && !SaveFailed)
            {
                Lesson.Wait(seconds);
            }
        }

        public void Rest()
        {
            if (Screen == PotionScreen.LoadFailed)
            {
                return;
            }

            _won = false;
            Lesson.Settle();
            Screen = PotionScreen.Menu;
        }

        public void RestartAfterLoadFailure()
        {
            if (Screen != PotionScreen.LoadFailed)
            {
                return;
            }

            Fresh();
            Phase = PotionPhase.Lesson;
            Card = Cards;
            Screen = PotionScreen.Lesson;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
        }

        public void LeaveLoadFailure()
        {
            if (Screen == PotionScreen.LoadFailed)
            {
                Screen = PotionScreen.Menu;
            }
        }

        public bool RetrySave()
        {
            bool written = _save.Retry();
            _written.Retried(written);
            return written;
        }

        public void SetSound(bool on)
        {
            if (Sound == on)
            {
                return;
            }

            Sound = on;
            Persist();
        }

        public void Suspend()
        {
            bool begun = Phase != PotionPhase.Menu || _save.Written != null;
            if (!SaveFailed && Screen != PotionScreen.LoadFailed && begun && MakeSnapshot().ToJson() != _save.Written)
            {
                Persist();
            }
        }

        public int Poured(PuzzleState state)
        {
            return Lesson.Poured(state);
        }

        private void OpenLesson()
        {
            Phase = PotionPhase.Lesson;
            Lesson.Settle();
            Screen = PotionScreen.Lesson;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
        }

        private void NewAttempt()
        {
            Attempt++;
            Lesson.Reset();
            Phase = PotionPhase.Lesson;
            Screen = PotionScreen.Lesson;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
        }

        private void Fresh()
        {
            Phase = PotionPhase.Menu;
            Screen = PotionScreen.Menu;
            Card = 1;
            Attempt = 1;
            Completed = false;
            Lesson.Reset();
            _won = false;
        }

        private PotionSnapshot MakeSnapshot()
        {
            return new PotionSnapshot(PotionSnapshot.Version, Phase, Card, LevelId, LevelRevision, LayoutHash, AttemptId, Puzzle.State.Encode(Capacity), Completed, Sound, Capacity);
        }

        private void Persist()
        {
            _save.Persist(MakeSnapshot().ToJson());
        }

        private void Load()
        {
            LessonLoad found = _save.Load(ProblemOf, out string text);
            Loaded = found;
            if (found == LessonLoad.Broken)
            {
                Screen = PotionScreen.LoadFailed;
                return;
            }

            if (found == LessonLoad.Nothing)
            {
                return;
            }

            Apply(PotionSnapshot.Parse(text));
            UsedBackup = found == LessonLoad.Backup;
        }

        private string ProblemOf(string text)
        {
            try
            {
                return Check(PotionSnapshot.Parse(text));
            }
            catch (FormatException e)
            {
                return e.Message;
            }
        }

        private string Check(PotionSnapshot s)
        {
            if (s.SchemaVersion != PotionSnapshot.Version)
            {
                return "schema_version is " + s.SchemaVersion.ToString(CultureInfo.InvariantCulture);
            }

            if (s.LevelId != LevelId || s.LevelRevision != LevelRevision || s.Capacity != Capacity || s.LayoutHash != LayoutHash)
            {
                return "it is for another level: " + s.LevelId + " r" + s.LevelRevision.ToString(CultureInfo.InvariantCulture);
            }

            if (s.IntroCard < 1 || s.IntroCard > Cards)
            {
                return "intro_card is " + s.IntroCard.ToString(CultureInfo.InvariantCulture);
            }

            if (ParseAttempt(s.AttemptId, AttemptPrefix) < 1)
            {
                return "attempt_id is " + s.AttemptId;
            }

            int poured = IndexOf(Lesson.States, s.Puzzle);
            if (poured < 0)
            {
                return "puzzle_encoded is no place of this lesson: " + s.Puzzle;
            }

            bool fits = s.Phase switch
            {
                PotionPhase.Menu => poured == 0 && !s.Completed,
                PotionPhase.Story => poured == 0 && !s.Completed,
                PotionPhase.Lesson => poured < 2,
                _ => poured == 2 && s.Completed,
            };

            return fits ? null : "phase " + PotionSnapshot.PhaseName(s.Phase) + " does not go with " + s.Puzzle + (s.Completed ? " and t00_completed" : string.Empty);
        }

        private void Apply(PotionSnapshot s)
        {
            Phase = s.Phase;
            Card = s.IntroCard;
            Attempt = ParseAttempt(s.AttemptId, AttemptPrefix);
            Completed = s.Completed;
            Sound = s.Sound;
            Lesson.Restore(s.Puzzle);

            Screen = s.Phase == PotionPhase.Story ? PotionScreen.Story
                : s.Phase == PotionPhase.Lesson ? PotionScreen.Lesson
                : s.Phase == PotionPhase.Result ? PotionScreen.Result
                : PotionScreen.Menu;
        }

        private static string FirstPour()
        {
            var state = PuzzleState.Decode(Layout, Capacity);
            state.Pour(0, Goal);
            return state.Encode(Capacity);
        }

        internal static int IndexOf(IReadOnlyList<string> states, string encoded)
        {
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i] == encoded)
                {
                    return i;
                }
            }

            return -1;
        }

        internal static int ParseAttempt(string id, string prefix)
        {
            if (id == null || !id.StartsWith(prefix, StringComparison.Ordinal) || id.Length < prefix.Length + 4)
            {
                return -1;
            }

            string digits = id.Substring(prefix.Length);
            foreach (char c in digits)
            {
                if (c < '0' || c > '9')
                {
                    return -1;
                }
            }

            return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : -1;
        }
    }
}
