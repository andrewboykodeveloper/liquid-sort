using System;
using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum CauldronPhase
    {
        None,
        Brief,
        Lesson,
        Result,
    }

    public enum CauldronScreen
    {
        None,
        Brief,
        Lesson,
        Result,

        LoadFailed,
    }

    public sealed class CauldronSnapshot
    {
        public const int Version = 1;

        private static readonly string[] PhaseNames = { "none", "brief", "lesson", "result" };

        public CauldronSnapshot(int schemaVersion, CauldronPhase phase, string levelId, int levelRevision, int capacity, string fixtureHash, string attemptId, string state, bool recipeSeen, bool completed)
        {
            SchemaVersion = schemaVersion;
            Phase = phase;
            LevelId = levelId;
            LevelRevision = levelRevision;
            Capacity = capacity;
            FixtureHash = fixtureHash;
            AttemptId = attemptId;
            State = state;
            RecipeSeen = recipeSeen;
            Completed = completed;
        }

        public int SchemaVersion { get; }

        public CauldronPhase Phase { get; }

        public string LevelId { get; }

        public int LevelRevision { get; }

        public int Capacity { get; }

        public string FixtureHash { get; }

        public string AttemptId { get; }

        public string State { get; }

        public bool RecipeSeen { get; }

        public bool Completed { get; }

        public static string PhaseName(CauldronPhase phase)
        {
            return PhaseNames[(int)phase];
        }

        public string ToJson()
        {
            return FlatJson.Write(new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>("schema_version", SchemaVersion),
                new KeyValuePair<string, object>("phase", PhaseName(Phase)),
                new KeyValuePair<string, object>("attempt_id", AttemptId),
                new KeyValuePair<string, object>("level_id", LevelId),
                new KeyValuePair<string, object>("level_revision", LevelRevision),
                new KeyValuePair<string, object>("capacity", Capacity),
                new KeyValuePair<string, object>("fixture_hash", FixtureHash),
                new KeyValuePair<string, object>("encoded_state", State),
                new KeyValuePair<string, object>("recipe_seen", RecipeSeen),
                new KeyValuePair<string, object>("t02_completed", Completed),
            });
        }

        public static CauldronSnapshot Parse(string text)
        {
            Dictionary<string, object> fields = FlatJson.Read(text);
            string phaseName = Text(fields, "phase");
            int phase = Array.IndexOf(PhaseNames, phaseName);
            if (phase < 1)
            {
                throw new FormatException("phase is " + phaseName);
            }

            return new CauldronSnapshot(
                Number(fields, "schema_version"),
                (CauldronPhase)phase,
                Text(fields, "level_id"),
                Number(fields, "level_revision"),
                Number(fields, "capacity"),
                Text(fields, "fixture_hash"),
                Text(fields, "attempt_id"),
                Text(fields, "encoded_state"),
                Flag(fields, "recipe_seen"),
                Flag(fields, "t02_completed"));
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

    public sealed class ThirdPotion : ILessonHost
    {
        public const string Key = "cauldron-t02";
        public const string LevelId = "T02";
        public const int LevelRevision = 1;
        public const int Capacity = 4;
        public const string Layout = "A B @ =EE";

        public const int Red = 0;
        public const int Blue = 1;
        public const int Cauldron = 2;
        public const int Goal = 3;

        public const int MixesButton = 0;

        private const string AttemptPrefix = "t02-";

        private readonly LessonSave _save;
        private bool _won;
        private bool _loadFailed;
        private bool _mixesOpen;
        private bool _recipeOpen;
        private bool _recipeShown;
        private readonly WrittenFact _written = new WrittenFact();

        public ThirdPotion(ISaveStorage storage)
        {
            _save = new LessonSave(storage, Key);
            var level = new LevelInfo(2, LevelId, LevelRevision, 0UL, LevelLabel.Normal, Capacity, TipKind.None, Array.Empty<Move>(), Layout);

            Lesson = new GuidedLesson(
                level,
                new IReadOnlyList<Move>[]
                {
                    new[] { new Move(Red, Cauldron), new Move(Blue, Cauldron), new Move(Cauldron, Goal) },
                    new[] { new Move(Blue, Cauldron), new Move(Red, Cauldron), new Move(Cauldron, Goal) },
                },
                new int[0]);

            RecipeHand = new LessonHand(new int[0]);

            int essence = Lesson.Puzzle.State.RecipeAt(Goal, 0);
            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            RecipeRow = -1;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].Result == essence)
                {
                    RecipeRow = i;
                }
            }

            Fresh();
            Load();
        }

        public static string FixtureHash { get; } = PotionSnapshot.Hash(Layout);

        public static string AfterFirstPour { get; } = FirstPour();

        public GuidedLesson Lesson { get; }

        public LessonHand RecipeHand { get; }

        public int RecipeRow { get; }

        public CauldronPhase Phase { get; private set; }

        public CauldronScreen Screen { get; private set; }

        public int Attempt { get; private set; }

        public string AttemptId => AttemptPrefix + Attempt.ToString("D4", CultureInfo.InvariantCulture);

        public bool Completed { get; private set; }

        public bool RecipeSeen { get; private set; }

        public bool OnLesson => Screen == CauldronScreen.Lesson;

        public bool Discovering => OnLesson && !RecipeSeen;

        public bool MixesOpen => _mixesOpen;

        public bool RecipeOpen => _recipeOpen;

        public bool LoadFailed => _loadFailed;

        public bool SaveFailed => _save.Failed;

        public string SaveProblem => _save.Problem;

        public string LoadProblem => _save.LoadProblem;

        public bool UsedBackup { get; private set; }

        public LessonLoad Loaded { get; private set; }

        public IPathFacts Facts { get; set; }

        public bool Begun => Phase != CauldronPhase.None || _loadFailed;

        public bool CanShowMixes => Screen == CauldronScreen.Lesson && !Lesson.Moving && !SaveFailed && !_mixesOpen;

        public string Snapshot => MakeSnapshot().ToJson();

        public bool Preview(out MixPreview preview)
        {
            preview = default;
            if (!OnLesson || Discovering || _mixesOpen || Lesson.Moving || SaveFailed)
            {
                return false;
            }

            return MixTable.TryPreview(Lesson.Puzzle.State, Lesson.Puzzle.Selected, Cauldron, out preview);
        }

        public void StartBrief()
        {
            if (Phase != CauldronPhase.None || _loadFailed)
            {
                return;
            }

            Phase = CauldronPhase.Brief;
            Screen = CauldronScreen.Brief;
            Persist();
        }

        public void BeginLesson()
        {
            if (Screen != CauldronScreen.Brief)
            {
                return;
            }

            Lesson.Reset();
            Phase = CauldronPhase.Lesson;
            Screen = CauldronScreen.Lesson;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
            RecipeHand.Reset();
            _recipeShown = false;
            Introduce();
        }

        public void Continue()
        {
            if (Screen != CauldronScreen.None)
            {
                return;
            }

            if (_loadFailed)
            {
                Screen = CauldronScreen.LoadFailed;
                return;
            }

            if (Phase == CauldronPhase.Brief)
            {
                Screen = CauldronScreen.Brief;
            }
            else if (Phase == CauldronPhase.Lesson)
            {
                Lesson.Settle();
                Screen = CauldronScreen.Lesson;
                Introduce();
            }
        }

        public void Repeat()
        {
            if (Phase == CauldronPhase.Result && (Screen == CauldronScreen.None || Screen == CauldronScreen.Result))
            {
                Attempt++;
                NewAttempt();
            }
        }

        public void Home()
        {
            if (Screen == CauldronScreen.None || SaveFailed)
            {
                return;
            }

            if (Screen == CauldronScreen.LoadFailed)
            {
                Screen = CauldronScreen.None;
                return;
            }

            _won = false;
            _mixesOpen = false;
            _recipeOpen = false;
            Lesson.Settle();
            Screen = CauldronScreen.None;
            Persist();
        }

        public void Rest()
        {
            _won = false;
            _mixesOpen = false;
            _recipeOpen = false;
            Lesson.Settle();
            Screen = CauldronScreen.None;
        }

        public void ShowMixes()
        {
            if (!CanShowMixes)
            {
                return;
            }

            _mixesOpen = true;
            _recipeOpen = Discovering;
            Lesson.Hand.Touch();
            RecipeHand.Touch();
        }

        public void CloseMixes()
        {
            if (!_mixesOpen)
            {
                return;
            }

            _mixesOpen = false;
            Lesson.Hand.Touch();
            if (!_recipeOpen)
            {
                return;
            }

            _recipeOpen = false;
            RecipeSeen = true;
            Persist();
            Introduce();
        }

        public void LeaveMixes()
        {
            _mixesOpen = false;
            _recipeOpen = false;
        }

        public PotionTap Tap(int bottle)
        {
            if (Screen != CauldronScreen.Lesson || SaveFailed || _mixesOpen)
            {
                return new PotionTap(PotionTapKind.Ignored, bottle, default);
            }

            if (Discovering)
            {
                if (bottle < 0 || bottle >= Lesson.Puzzle.State.BottleCount)
                {
                    return new PotionTap(PotionTapKind.Ignored, bottle, default);
                }

                RecipeHand.Point(MixesButton, HandReason.Wrong);
                return new PotionTap(PotionTapKind.Wrong, bottle, default);
            }

            PotionTap tap = Lesson.Tap(bottle);
            if (tap.Kind != PotionTapKind.Poured)
            {
                return tap;
            }

            if (tap.Pour.Won)
            {
                Phase = CauldronPhase.Result;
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
            if (Phase == CauldronPhase.Result && Screen == CauldronScreen.Lesson)
            {
                Screen = CauldronScreen.Result;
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
            if (Screen != CauldronScreen.Lesson || SaveFailed || _mixesOpen)
            {
                return false;
            }

            if (Discovering)
            {
                RecipeHand.Help(MixesButton);
                Facts?.HintShown(LevelId, -1);
                return true;
            }

            bool shown = Lesson.Help();
            if (shown)
            {
                Facts?.HintShown(LevelId, -1);
            }

            return shown;
        }

        public void Wait(float seconds)
        {
            if (Screen != CauldronScreen.Lesson || SaveFailed || _mixesOpen)
            {
                return;
            }

            if (Discovering)
            {
                RecipeHand.Wait(seconds, MixesButton);
            }
            else
            {
                Lesson.Wait(seconds);
            }
        }

        public void RestartAfterLoadFailure()
        {
            if (Screen != CauldronScreen.LoadFailed)
            {
                return;
            }

            _loadFailed = false;
            Attempt = 1;
            Completed = false;
            RecipeSeen = false;
            NewAttempt();
        }

        public bool RetrySave()
        {
            bool saved = _save.Retry();
            if (saved)
            {
                Introduce();
            }

            _written.Retried(saved);
            return saved;
        }

        public void Suspend()
        {
            if (!SaveFailed && !_loadFailed && Phase != CauldronPhase.None && MakeSnapshot().ToJson() != _save.Written)
            {
                Persist();
            }
        }

        private void NewAttempt()
        {
            Lesson.Reset();
            Phase = CauldronPhase.Lesson;
            Screen = CauldronScreen.Lesson;
            _won = false;
            _mixesOpen = false;
            _recipeOpen = false;
            Persist();
            Facts?.LessonStarted(LevelId, AttemptId);
            RecipeHand.Reset();
            _recipeShown = false;
            Introduce();
        }

        private void Introduce()
        {
            if (Screen != CauldronScreen.Lesson || SaveFailed)
            {
                return;
            }

            if (!RecipeSeen)
            {
                RecipeHand.Enter(1, MixesButton);
                if (!_recipeShown)
                {
                    _recipeShown = true;
                    RecipeHand.Point(MixesButton, HandReason.Teach);
                }
            }
            else if (Lesson.Step == 1)
            {
                Lesson.Teach();
            }
        }

        private void Fresh()
        {
            Phase = CauldronPhase.None;
            Screen = CauldronScreen.None;
            Attempt = 1;
            Completed = false;
            RecipeSeen = false;
            Lesson.Reset();
            RecipeHand.Reset();
            _recipeShown = false;
            _won = false;
        }

        private CauldronSnapshot MakeSnapshot()
        {
            return new CauldronSnapshot(CauldronSnapshot.Version, Phase, LevelId, LevelRevision, Capacity, FixtureHash, AttemptId, Lesson.Puzzle.State.Encode(Capacity), RecipeSeen, Completed);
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
                Screen = CauldronScreen.LoadFailed;
                return;
            }

            if (found == LessonLoad.Nothing)
            {
                return;
            }

            var s = CauldronSnapshot.Parse(text);
            Phase = s.Phase;
            Attempt = FirstPotion.ParseAttempt(s.AttemptId, AttemptPrefix);
            Completed = s.Completed;
            RecipeSeen = s.RecipeSeen;
            Lesson.Restore(s.State);
            UsedBackup = found == LessonLoad.Backup;
            Screen = s.Phase == CauldronPhase.Brief ? CauldronScreen.Brief : s.Phase == CauldronPhase.Lesson ? CauldronScreen.Lesson : CauldronScreen.Result;
            Introduce();
        }

        private string ProblemOf(string text)
        {
            try
            {
                return Check(CauldronSnapshot.Parse(text));
            }
            catch (FormatException e)
            {
                return e.Message;
            }
        }

        private string Check(CauldronSnapshot s)
        {
            if (s.SchemaVersion != CauldronSnapshot.Version)
            {
                return "schema_version is " + s.SchemaVersion.ToString(CultureInfo.InvariantCulture);
            }

            if (s.LevelId != LevelId || s.LevelRevision != LevelRevision || s.Capacity != Capacity || s.FixtureHash != FixtureHash)
            {
                return "it is for another level: " + s.LevelId + " r" + s.LevelRevision.ToString(CultureInfo.InvariantCulture);
            }

            if (FirstPotion.ParseAttempt(s.AttemptId, AttemptPrefix) < 1)
            {
                return "attempt_id is " + s.AttemptId;
            }

            int poured = Lesson.Depth(s.State);
            if (poured < 0)
            {
                return "encoded_state is no place of this lesson: " + s.State;
            }

            if ((poured > 0 || s.Completed) && !s.RecipeSeen)
            {
                return "recipe_seen is false with " + s.State + (s.Completed ? " and t02_completed" : string.Empty);
            }

            int last = Lesson.Witness.Count;
            bool fits = s.Phase switch
            {
                CauldronPhase.Brief => poured == 0 && !s.Completed,
                CauldronPhase.Lesson => poured < last,
                _ => poured == last && s.Completed,
            };

            return fits ? null : "phase " + CauldronSnapshot.PhaseName(s.Phase) + " does not go with " + s.State + (s.Completed ? " and t02_completed" : string.Empty);
        }

        private static string FirstPour()
        {
            var state = PuzzleState.Decode(Layout, Capacity);
            state.Pour(Red, Cauldron);
            return state.Encode(Capacity);
        }
    }
}
