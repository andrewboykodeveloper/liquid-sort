using System;
using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum BottlePhase
    {
        None,
        Intro,
        Lesson,
        Result,
    }

    public enum BottleScreen
    {
        None,
        Brief,
        Lesson,
        Result,

        LoadFailed,
    }

    public sealed class BottleSnapshot
    {
        public const int Version = 1;

        private static readonly string[] PhaseNames = { "none", "intro", "lesson", "result" };

        public BottleSnapshot(int schemaVersion, BottlePhase phase, string levelId, int levelRevision, int capacity, string layoutHash, string attemptId, string puzzle, bool completed)
        {
            SchemaVersion = schemaVersion;
            Phase = phase;
            LevelId = levelId;
            LevelRevision = levelRevision;
            Capacity = capacity;
            LayoutHash = layoutHash;
            AttemptId = attemptId;
            Puzzle = puzzle;
            Completed = completed;
        }

        public int SchemaVersion { get; }

        public BottlePhase Phase { get; }

        public string LevelId { get; }

        public int LevelRevision { get; }

        public int Capacity { get; }

        public string LayoutHash { get; }

        public string AttemptId { get; }

        public string Puzzle { get; }

        public bool Completed { get; }

        public static string PhaseName(BottlePhase phase)
        {
            return PhaseNames[(int)phase];
        }

        public string ToJson()
        {
            return FlatJson.Write(new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>("schema_version", SchemaVersion),
                new KeyValuePair<string, object>("phase", PhaseName(Phase)),
                new KeyValuePair<string, object>("level_id", LevelId),
                new KeyValuePair<string, object>("level_revision", LevelRevision),
                new KeyValuePair<string, object>("layout_hash", LayoutHash),
                new KeyValuePair<string, object>("attempt_id", AttemptId),
                new KeyValuePair<string, object>("puzzle_encoded", Puzzle),
                new KeyValuePair<string, object>("t01_completed", Completed),
                new KeyValuePair<string, object>("capacity", Capacity),
            });
        }

        public static BottleSnapshot Parse(string text)
        {
            Dictionary<string, object> fields = FlatJson.Read(text);
            string phaseName = Text(fields, "phase");
            int phase = Array.IndexOf(PhaseNames, phaseName);
            if (phase < 1)
            {
                throw new FormatException("phase is " + phaseName);
            }

            return new BottleSnapshot(
                Number(fields, "schema_version"),
                (BottlePhase)phase,
                Text(fields, "level_id"),
                Number(fields, "level_revision"),
                Number(fields, "capacity"),
                Text(fields, "layout_hash"),
                Text(fields, "attempt_id"),
                Text(fields, "puzzle_encoded"),
                Flag(fields, "t01_completed"));
        }

        private static object Field(Dictionary<string, object> fields, string key)
        {
            return fields.TryGetValue(key, out object value) ? value : throw new FormatException("no " + key);
        }

        private static string Text(Dictionary<string, object> fields, string key)
        {
            return Field(fields, key) is string text ? text : throw new FormatException(key + " is not text");
        }

        private static int Number(Dictionary<string, object> fields, string key)
        {
            return Field(fields, key) is long number && number >= int.MinValue && number <= int.MaxValue ? (int)number : throw new FormatException(key + " is not a whole number");
        }

        private static bool Flag(Dictionary<string, object> fields, string key)
        {
            return Field(fields, key) is bool flag ? flag : throw new FormatException(key + " is not true or false");
        }
    }

    public sealed class SecondPotion : ILessonHost
    {
        public const string Key = "empty-bottle";
        public const string LevelId = "T01";
        public const int LevelRevision = 1;
        public const int Capacity = 4;
        public const string Layout = "AAAB A - =AAAA";

        public const int Spare = 2;
        public const int Goal = 3;

        private const string AttemptPrefix = "t01-";

        private readonly LessonSave _save;
        private bool _won;
        private bool _loadFailed;
        private readonly WrittenFact _written = new WrittenFact();

        public SecondPotion(ISaveStorage storage)
        {
            _save = new LessonSave(storage, Key);
            var level = new LevelInfo(1, LevelId, LevelRevision, 0UL, LevelLabel.Normal, Capacity, TipKind.None, Array.Empty<Move>(), Layout);
            Lesson = new GuidedLesson(level, new[] { new Move(0, Spare), new Move(0, Goal), new Move(1, Goal) }, new[] { 2 });
            Fresh();
            Load();
        }

        public static string LayoutHash { get; } = PotionSnapshot.Hash(Layout);

        public static string AfterFirstPour { get; } = FirstPour();

        public GuidedLesson Lesson { get; }

        public BottlePhase Phase { get; private set; }

        public BottleScreen Screen { get; private set; }

        public int Attempt { get; private set; }

        public string AttemptId => AttemptPrefix + Attempt.ToString("D4", CultureInfo.InvariantCulture);

        public bool Completed { get; private set; }

        public bool OnLesson => Screen == BottleScreen.Lesson;

        public bool LoadFailed => _loadFailed;

        public bool SaveFailed => _save.Failed;

        public string SaveProblem => _save.Problem;

        public string LoadProblem => _save.LoadProblem;

        public bool UsedBackup { get; private set; }

        public LessonLoad Loaded { get; private set; }

        public IPathFacts Facts { get; set; }

        public bool Begun => Phase != BottlePhase.None || _loadFailed;

        public bool SpareUsed => Lesson.Puzzle.State.Size(Spare) > 0;

        public bool SpareShown => Lesson.Moving ? Lesson.Step > 2 : SpareUsed;

        public string Snapshot => MakeSnapshot().ToJson();

        public void StartIntro()
        {
            if (Phase != BottlePhase.None || _loadFailed)
            {
                return;
            }

            Phase = BottlePhase.Intro;
            Screen = BottleScreen.Brief;
            Persist();
        }

        public void BeginLesson()
        {
            if (Screen != BottleScreen.Brief)
            {
                return;
            }

            Lesson.Reset();
            Phase = BottlePhase.Lesson;
            Screen = BottleScreen.Lesson;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
        }

        public void Continue()
        {
            if (Screen != BottleScreen.None)
            {
                return;
            }

            if (_loadFailed)
            {
                Screen = BottleScreen.LoadFailed;
                return;
            }

            if (Phase == BottlePhase.Intro)
            {
                Screen = BottleScreen.Brief;
            }
            else if (Phase == BottlePhase.Lesson)
            {
                Lesson.Settle();
                Screen = BottleScreen.Lesson;
            }
        }

        public void Repeat()
        {
            if (Phase == BottlePhase.Result && (Screen == BottleScreen.None || Screen == BottleScreen.Result))
            {
                NewAttempt();
            }
        }

        public void Home()
        {
            if (Screen == BottleScreen.None || SaveFailed)
            {
                return;
            }

            if (Screen == BottleScreen.LoadFailed)
            {
                Screen = BottleScreen.None;
                return;
            }

            _won = false;
            Lesson.Settle();
            Screen = BottleScreen.None;
            Persist();
        }

        public void Rest()
        {
            _won = false;
            Lesson.Settle();
            Screen = BottleScreen.None;
        }

        public PotionTap Tap(int bottle)
        {
            if (Screen != BottleScreen.Lesson || SaveFailed)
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
                Phase = BottlePhase.Result;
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
            if (Phase == BottlePhase.Result && Screen == BottleScreen.Lesson)
            {
                Screen = BottleScreen.Result;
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
            bool shown = Screen == BottleScreen.Lesson && !SaveFailed && Lesson.Help();
            if (shown)
            {
                Facts?.HintShown(LevelId, -1);
            }

            return shown;
        }

        public void Wait(float seconds)
        {
            if (Screen == BottleScreen.Lesson && !SaveFailed)
            {
                Lesson.Wait(seconds);
            }
        }

        public bool CanShowMixes => Screen == BottleScreen.Lesson && !Lesson.Moving && !SaveFailed;

        public void RestartAfterLoadFailure()
        {
            if (Screen != BottleScreen.LoadFailed)
            {
                return;
            }

            _loadFailed = false;
            Attempt = 1;
            Completed = false;
            Lesson.Reset();
            Phase = BottlePhase.Lesson;
            Screen = BottleScreen.Lesson;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
        }

        public bool RetrySave()
        {
            bool written = _save.Retry();
            _written.Retried(written);
            return written;
        }

        public void Suspend()
        {
            if (!SaveFailed && !_loadFailed && Phase != BottlePhase.None && MakeSnapshot().ToJson() != _save.Written)
            {
                Persist();
            }
        }

        private void NewAttempt()
        {
            Attempt++;
            Lesson.Reset();
            Phase = BottlePhase.Lesson;
            Screen = BottleScreen.Lesson;
            _won = false;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
        }

        private void Fresh()
        {
            Phase = BottlePhase.None;
            Screen = BottleScreen.None;
            Attempt = 1;
            Completed = false;
            Lesson.Reset();
            _won = false;
        }

        private BottleSnapshot MakeSnapshot()
        {
            return new BottleSnapshot(BottleSnapshot.Version, Phase, LevelId, LevelRevision, Capacity, LayoutHash, AttemptId, Lesson.Puzzle.State.Encode(Capacity), Completed);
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
                _loadFailed = true;
                Screen = BottleScreen.LoadFailed;
                return;
            }

            if (found == LessonLoad.Nothing)
            {
                return;
            }

            var s = BottleSnapshot.Parse(text);
            Phase = s.Phase;
            Attempt = FirstPotion.ParseAttempt(s.AttemptId, AttemptPrefix);
            Completed = s.Completed;
            Lesson.Restore(s.Puzzle);
            UsedBackup = found == LessonLoad.Backup;
            Screen = s.Phase == BottlePhase.Intro ? BottleScreen.Brief : s.Phase == BottlePhase.Lesson ? BottleScreen.Lesson : BottleScreen.Result;
        }

        private string ProblemOf(string text)
        {
            try
            {
                return Check(BottleSnapshot.Parse(text));
            }
            catch (FormatException e)
            {
                return e.Message;
            }
        }

        private string Check(BottleSnapshot s)
        {
            if (s.SchemaVersion != BottleSnapshot.Version)
            {
                return "schema_version is " + s.SchemaVersion.ToString(CultureInfo.InvariantCulture);
            }

            if (s.LevelId != LevelId || s.LevelRevision != LevelRevision || s.Capacity != Capacity || s.LayoutHash != LayoutHash)
            {
                return "it is for another level: " + s.LevelId + " r" + s.LevelRevision.ToString(CultureInfo.InvariantCulture);
            }

            if (FirstPotion.ParseAttempt(s.AttemptId, AttemptPrefix) < 1)
            {
                return "attempt_id is " + s.AttemptId;
            }

            int poured = FirstPotion.IndexOf(Lesson.States, s.Puzzle);
            if (poured < 0)
            {
                return "puzzle_encoded is no place of this lesson: " + s.Puzzle;
            }

            int last = Lesson.Witness.Count;
            bool fits = s.Phase switch
            {
                BottlePhase.Intro => poured == 0 && !s.Completed,
                BottlePhase.Lesson => poured < last,
                _ => poured == last && s.Completed,
            };

            return fits ? null : "phase " + BottleSnapshot.PhaseName(s.Phase) + " does not go with " + s.Puzzle + (s.Completed ? " and t01_completed" : string.Empty);
        }

        private static string FirstPour()
        {
            var state = PuzzleState.Decode(Layout, Capacity);
            state.Pour(0, Spare);
            return state.Encode(Capacity);
        }
    }
}
