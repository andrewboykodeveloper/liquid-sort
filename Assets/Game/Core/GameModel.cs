using System;
using System.Collections.Generic;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum GamePhase
    {
        Home,
        Playing,
        Won,
        Stuck,
    }

    public enum StuckReason
    {
        NoMoves,
        NoWin,
    }

    public enum Helper
    {
        Undo,
        Shuffle,
        AddBottle,
    }

    public enum HelperRefusal
    {
        None,
        NoHistory,
        AlreadyAdded,
        NotOnThisLevel,
        NotEnoughCoins,
        NoLayoutFound,
    }

    public enum BoardChange
    {
        Started,
        Undone,
        Shuffled,
        BottleAdded,
        Restarted,
    }

    public readonly struct PhaseChanged
    {
        public PhaseChanged(GamePhase phase)
        {
            Phase = phase;
        }

        public GamePhase Phase { get; }
    }

    public readonly struct BoardReset
    {
        public BoardReset(BoardChange change)
        {
            Change = change;
        }

        public BoardChange Change { get; }
    }

    public readonly struct SelectionChanged
    {
        public SelectionChanged(int bottle)
        {
            Bottle = bottle;
        }

        public int Bottle { get; }
    }

    public readonly struct PourDone
    {
        public PourDone(PourResult result)
        {
            Result = result;
        }

        public PourResult Result { get; }
    }

    public readonly struct TapRefused
    {
        public TapRefused(int bottle, Refusal reason, int lidColor)
        {
            Bottle = bottle;
            Reason = reason;
            LidColor = lidColor;
        }

        public int Bottle { get; }

        public Refusal Reason { get; }

        public int LidColor { get; }
    }

    public readonly struct LevelWon
    {
        public LevelWon(int number, int reward, int coins)
        {
            Number = number;
            Reward = reward;
            Coins = coins;
        }

        public int Number { get; }

        public int Reward { get; }

        public int Coins { get; }
    }

    public readonly struct StuckFound
    {
        public StuckFound(StuckReason reason)
        {
            Reason = reason;
        }

        public StuckReason Reason { get; }
    }

    public readonly struct WalletChanged
    {
    }

    public readonly struct SpendAsked
    {
        public SpendAsked(Helper helper, int price, int before, int after)
        {
            Helper = helper;
            Price = price;
            Before = before;
            After = after;
        }

        public Helper Helper { get; }

        public int Price { get; }

        public int Before { get; }

        public int After { get; }
    }

    public readonly struct HelperRefused
    {
        public HelperRefused(Helper helper, HelperRefusal reason, int price, int coins)
        {
            Helper = helper;
            Reason = reason;
            Price = price;
            Coins = coins;
        }

        public Helper Helper { get; }

        public HelperRefusal Reason { get; }

        public int Price { get; }

        public int Coins { get; }
    }

    public readonly struct HelperUsed
    {
        public HelperUsed(Helper helper, bool paidWithCoins)
        {
            Helper = helper;
            PaidWithCoins = paidWithCoins;
        }

        public Helper Helper { get; }

        public bool PaidWithCoins { get; }
    }

    public readonly struct TipShown
    {
        public TipShown(TipKind tip)
        {
            Tip = tip;
        }

        public TipKind Tip { get; }
    }

    public readonly struct AttemptLost
    {
        public AttemptLost(int number, int losses)
        {
            Number = number;
            Losses = losses;
        }

        public int Number { get; }

        public int Losses { get; }
    }

    public sealed class GameRules
    {
        public int StartUndo { get; set; } = 5;

        public int StartShuffle { get; set; } = 2;

        public int StartAddBottle { get; set; } = 2;

        public int PriceUndo { get; set; } = 10;

        public int PriceShuffle { get; set; } = 40;

        public int PriceAddBottle { get; set; } = 60;

        public int RewardNormal { get; set; } = 20;

        public int RewardHard { get; set; } = 30;

        public int RewardVeryHard { get; set; } = 40;

        public int StuckBudget { get; set; } = 30000;

        public int ShuffleBudget { get; set; } = 20000;

        public int ShuffleTries { get; set; } = 12;

        public int EndlessColors { get; set; } = 8;

        public int EndlessHiddenMin { get; set; } = 4;

        public int EndlessHiddenMax { get; set; } = 12;

        public int EndlessLidsMax { get; set; } = 2;

        public int EndlessBudget { get; set; } = 60000;

        public ulong EndlessSeed { get; set; } = 7001;
    }

    public sealed class Preferences
    {
        public bool Sound { get; set; } = true;

        public bool Symbols { get; set; } = true;

        public bool ShortMotion { get; set; }

        public string Language { get; set; } = "";
    }

    public sealed class GameModel
    {
        public const int SaveVersion = 1;
        public const string SaveKey = "progress";

        private readonly StateMachine<GamePhase> _phase = new StateMachine<GamePhase>(GamePhase.Home)
            .Allow(GamePhase.Home, GamePhase.Playing)
            .Allow(GamePhase.Home, GamePhase.Stuck)
            .Allow(GamePhase.Playing, GamePhase.Won)
            .Allow(GamePhase.Playing, GamePhase.Stuck)
            .Allow(GamePhase.Playing, GamePhase.Home)
            .Allow(GamePhase.Playing, GamePhase.Playing)
            .Allow(GamePhase.Stuck, GamePhase.Playing)
            .Allow(GamePhase.Stuck, GamePhase.Home)
            .Allow(GamePhase.Won, GamePhase.Playing)
            .Allow(GamePhase.Won, GamePhase.Home);

        private readonly GameRules _rules;
        private readonly LevelBook _book;
        private readonly LevelBook _palette;
        private readonly SaveStore _save;
        private readonly int[] _stock = new int[3];
        private readonly HashSet<TipKind> _tipsSeen = new HashSet<TipKind>();
        private readonly Dictionary<int, LevelInfo> _endless = new Dictionary<int, LevelInfo>();
        private readonly Dictionary<int, LevelInfo> _endlessOrders = new Dictionary<int, LevelInfo>();
        private Solver _analysis;
        private Helper? _pending;
        private int _shuffles;

        public event Action<PhaseChanged> PhaseChanged;

        public event Action<BoardReset> BoardReset;

        public event Action<SelectionChanged> SelectionChanged;

        public event Action<PourDone> PourDone;

        public event Action<TapRefused> TapRefused;

        public event Action<LevelWon> LevelWon;

        public event Action<StuckFound> StuckFound;

        public event Action<WalletChanged> WalletChanged;

        public event Action<SpendAsked> SpendAsked;

        public event Action<HelperRefused> HelperRefused;

        public event Action<HelperUsed> HelperUsed;

        public event Action<TipShown> TipShown;

        public event Action<AttemptLost> AttemptLost;

        public GameModel(GameRules rules, LevelBook book, ISaveStorage storage, LevelBook palette = null)
        {
            _rules = rules;
            _book = book;
            _palette = palette;
            OrdersNumber = 1;
            _save = new SaveStore(storage, SaveVersion);
            LevelNumber = 1;
            _stock[(int)Helper.Undo] = rules.StartUndo;
            _stock[(int)Helper.Shuffle] = rules.StartShuffle;
            _stock[(int)Helper.AddBottle] = rules.StartAddBottle;
            Load();
        }

        public GamePhase Phase => _phase.Current;

        public int LevelNumber { get; private set; }

        public int OrdersNumber { get; private set; }

        public int Number(GameMode mode)
        {
            return mode == GameMode.Orders ? OrdersNumber : LevelNumber;
        }

        public int Coins { get; private set; }

        public int Wins { get; private set; }

        public int Losses { get; private set; }

        public Puzzle Puzzle { get; private set; }

        public LevelInfo Level => Puzzle?.Level;

        public StuckReason LastStuck { get; private set; }

        public Preferences Preferences { get; } = new Preferences();

        public Helper? PendingSpend => _pending;

        public string SaveProblem { get; private set; }

        public bool Analysing => _analysis != null;

        public int Stock(Helper helper)
        {
            return _stock[(int)helper];
        }

        public int Price(Helper helper)
        {
            return helper == Helper.Undo ? _rules.PriceUndo : helper == Helper.Shuffle ? _rules.PriceShuffle : _rules.PriceAddBottle;
        }

        public int Reward(LevelLabel label)
        {
            return label == LevelLabel.Normal ? _rules.RewardNormal : label == LevelLabel.Hard ? _rules.RewardHard : _rules.RewardVeryHard;
        }

        public LevelInfo At(GameMode mode, int number)
        {
            return mode == GameMode.Orders ? OrderAt(number) : LevelAt(number);
        }

        public LevelInfo OrderAt(int number)
        {
            if (_palette != null && number <= _palette.Count)
            {
                return _palette.Level(number);
            }

            if (!_endlessOrders.TryGetValue(number, out LevelInfo level))
            {
                level = EndlessOrder(number);
                _endlessOrders[number] = level;
            }

            return level;
        }

        public LevelInfo LevelAt(int number)
        {
            if (number <= _book.Count)
            {
                return _book.Level(number);
            }

            if (!_endless.TryGetValue(number, out LevelInfo level))
            {
                level = Endless(number);
                _endless[number] = level;
            }

            return level;
        }

        public void StartAt(int number)
        {
            if (Phase != GamePhase.Home || number < 1)
            {
                return;
            }

            LevelNumber = number;
            Puzzle = null;
        }

        public bool HasAttempt(GameMode mode)
        {
            return Puzzle != null && Puzzle.Level.Mode == mode && Puzzle.Level.Number == Number(mode);
        }

        public void Play(GameMode mode = GameMode.Main)
        {
            if (Phase != GamePhase.Home)
            {
                return;
            }

            if (!HasAttempt(mode))
            {
                Begin(At(mode, Number(mode)), BoardChange.Started);
                return;
            }

            _phase.Go(GamePhase.Playing);
            BoardReset?.Invoke(new BoardReset(BoardChange.Started));
            PhaseChanged?.Invoke(new PhaseChanged(Phase));
            AfterChange();
        }

        public void Tap(int bottle)
        {
            if (Phase != GamePhase.Playing || _pending != null)
            {
                return;
            }

            TapOutcome outcome = Puzzle.Tap(bottle);
            switch (outcome.Kind)
            {
                case TapKind.Selected:
                case TapKind.Deselected:
                    SelectionChanged?.Invoke(new SelectionChanged(Puzzle.Selected));
                    break;
                case TapKind.Reselected:
                    TapRefused?.Invoke(new TapRefused(outcome.Bottle, outcome.Refusal, NeededColor(outcome)));
                    SelectionChanged?.Invoke(new SelectionChanged(Puzzle.Selected));
                    break;
                case TapKind.Refused:
                    TapRefused?.Invoke(new TapRefused(outcome.Bottle, outcome.Refusal, outcome.Refusal == Refusal.VialWrongColor ? NeededColor(outcome) : Puzzle.State.LidColor(outcome.Bottle)));
                    break;
                case TapKind.Poured:
                    SelectionChanged?.Invoke(new SelectionChanged(-1));
                    PourDone?.Invoke(new PourDone(outcome.Pour));
                    if (outcome.Pour.Won)
                    {
                        Win();
                        return;
                    }

                    if (outcome.Pour.Completed)
                    {
                        ShowTipOnce(TipKind.Corked);
                    }

                    AfterChange();
                    break;
            }
        }

        private int NeededColor(TapOutcome outcome)
        {
            PuzzleState state = Puzzle.State;
            return outcome.Refusal == Refusal.VialWrongColor && state.IsVial(outcome.Bottle) ? state.RecipeAt(outcome.Bottle, state.Size(outcome.Bottle)) : -1;
        }

        public void TapBackground()
        {
            if (Phase != GamePhase.Playing || Puzzle.Deselect().Kind != TapKind.Deselected)
            {
                return;
            }

            SelectionChanged?.Invoke(new SelectionChanged(-1));
        }

        public void UseHelper(Helper helper)
        {
            if ((Phase != GamePhase.Playing && Phase != GamePhase.Stuck) || _pending != null)
            {
                return;
            }

            HelperRefusal refusal = Availability(helper);
            if (refusal != HelperRefusal.None)
            {
                HelperRefused?.Invoke(new HelperRefused(helper, refusal, Price(helper), Coins));
                return;
            }

            if (_stock[(int)helper] > 0)
            {
                if (Apply(helper))
                {
                    _stock[(int)helper]--;
                    Used(helper, false);
                }

                return;
            }

            int price = Price(helper);
            if (Coins < price)
            {
                HelperRefused?.Invoke(new HelperRefused(helper, HelperRefusal.NotEnoughCoins, price, Coins));
                return;
            }

            _pending = helper;
            SpendAsked?.Invoke(new SpendAsked(helper, price, Coins, Coins - price));
        }

        public void ConfirmSpend()
        {
            if (_pending == null)
            {
                return;
            }

            Helper helper = _pending.Value;
            _pending = null;
            int price = Price(helper);
            if (Availability(helper) != HelperRefusal.None || Coins < price)
            {
                HelperRefused?.Invoke(new HelperRefused(helper, Coins < price ? HelperRefusal.NotEnoughCoins : Availability(helper), price, Coins));
                return;
            }

            if (Apply(helper))
            {
                Coins -= price;
                Used(helper, true);
            }
        }

        public void CancelSpend()
        {
            _pending = null;
        }

        public void Restart()
        {
            if (Phase != GamePhase.Playing && Phase != GamePhase.Stuck)
            {
                return;
            }

            if (Puzzle.Moves > 0)
            {
                Lose();
            }

            Begin(Puzzle.Level, BoardChange.Restarted);
        }

        public void TryAgain()
        {
            if (Phase != GamePhase.Stuck)
            {
                return;
            }

            Lose();
            Begin(Puzzle.Level, BoardChange.Restarted);
        }

        public void Next()
        {
            if (Phase != GamePhase.Won)
            {
                return;
            }

            GameMode mode = Puzzle.Level.Mode;
            Begin(At(mode, Number(mode)), BoardChange.Started);
        }

        public void Home()
        {
            if (Phase == GamePhase.Home)
            {
                return;
            }

            _pending = null;
            _analysis = null;
            if (Puzzle != null)
            {
                Puzzle.Deselect();
            }

            if (Phase == GamePhase.Won)
            {
                Puzzle = null;
            }

            _phase.Go(GamePhase.Home);
            PhaseChanged?.Invoke(new PhaseChanged(Phase));
            Save();
        }

        public void Think(int maxPositions)
        {
            if (_analysis == null)
            {
                return;
            }

            if (Phase != GamePhase.Playing)
            {
                _analysis = null;
                return;
            }

            if (_pending != null)
            {
                return;
            }

            SolveStatus status = _analysis.Step(maxPositions);
            if (status == SolveStatus.Running)
            {
                return;
            }

            _analysis = null;
            if (status == SolveStatus.Unsolvable)
            {
                GetStuck(StuckReason.NoWin);
            }
        }

        public void SetPreferences(bool sound, bool symbols, bool shortMotion, string language)
        {
            Preferences.Sound = sound;
            Preferences.Symbols = symbols;
            Preferences.ShortMotion = shortMotion;
            Preferences.Language = language ?? "";
            Save();
        }

        private HelperRefusal Availability(Helper helper)
        {
            switch (helper)
            {
                case Helper.Undo:
                    return Puzzle.CanUndo ? HelperRefusal.None : HelperRefusal.NoHistory;
                case Helper.AddBottle:
                    return Puzzle.CanAddBottle ? HelperRefusal.None : HelperRefusal.AlreadyAdded;
                default:
                    return Puzzle.ShuffleAllowed ? HelperRefusal.None : HelperRefusal.NotOnThisLevel;
            }
        }

        private bool Apply(Helper helper)
        {
            switch (helper)
            {
                case Helper.Undo:
                    return Puzzle.Undo();
                case Helper.AddBottle:
                    return Puzzle.AddBottle(Puzzle.Level.Capacity);
                default:
                    _shuffles++;
                    var random = new Pcg32(Puzzle.Level.Seed ^ ((ulong)Losses << 20), (ulong)_shuffles);
                    if (Puzzle.Shuffle(random, _rules.ShuffleBudget, _rules.ShuffleTries))
                    {
                        return true;
                    }

                    HelperRefused?.Invoke(new HelperRefused(helper, HelperRefusal.NoLayoutFound, Price(helper), Coins));
                    return false;
            }
        }

        private void Used(Helper helper, bool paidWithCoins)
        {
            HelperUsed?.Invoke(new HelperUsed(helper, paidWithCoins));
            WalletChanged?.Invoke(new WalletChanged());
            BoardReset?.Invoke(new BoardReset(helper == Helper.Undo ? BoardChange.Undone : helper == Helper.Shuffle ? BoardChange.Shuffled : BoardChange.BottleAdded));
            if (Phase == GamePhase.Stuck)
            {
                _phase.Go(GamePhase.Playing);
                PhaseChanged?.Invoke(new PhaseChanged(Phase));
            }

            AfterChange();
        }

        private void Begin(LevelInfo level, BoardChange change)
        {
            _pending = null;
            Puzzle = new Puzzle(level, level.CreateState());
            _phase.Go(GamePhase.Playing);
            BoardReset?.Invoke(new BoardReset(change));
            PhaseChanged?.Invoke(new PhaseChanged(Phase));
            if (change == BoardChange.Started && level.Tip != TipKind.None)
            {
                TipShown?.Invoke(new TipShown(level.Tip));
            }

            AfterChange();
        }

        private void AfterChange()
        {
            _analysis = null;
            Save();
            if (Phase != GamePhase.Playing)
            {
                return;
            }

            if (!Puzzle.State.HasAnyMove())
            {
                GetStuck(StuckReason.NoMoves);
                return;
            }

            _analysis = new Solver(Puzzle.State, _rules.StuckBudget);
        }

        private void GetStuck(StuckReason reason)
        {
            LastStuck = reason;
            if (Puzzle.Deselect().Kind == TapKind.Deselected)
            {
                SelectionChanged?.Invoke(new SelectionChanged(-1));
            }

            _phase.Go(GamePhase.Stuck);
            StuckFound?.Invoke(new StuckFound(reason));
            PhaseChanged?.Invoke(new PhaseChanged(Phase));
        }

        private void Win()
        {
            _analysis = null;
            int reward = Reward(Puzzle.Level.Label);
            Coins += reward;
            Wins++;
            if (Puzzle.Level.Mode == GameMode.Orders)
            {
                if (Puzzle.Level.Number == OrdersNumber)
                {
                    OrdersNumber++;
                }
            }
            else if (Puzzle.Level.Number == LevelNumber)
            {
                LevelNumber++;
            }

            _phase.Go(GamePhase.Won);
            Save();
            WalletChanged?.Invoke(new WalletChanged());
            LevelWon?.Invoke(new LevelWon(Puzzle.Level.Number, reward, Coins));
            PhaseChanged?.Invoke(new PhaseChanged(Phase));
        }

        private void Lose()
        {
            Losses++;
            AttemptLost?.Invoke(new AttemptLost(Puzzle.Level.Number, Losses));
        }

        private void ShowTipOnce(TipKind tip)
        {
            if (_tipsSeen.Add(tip))
            {
                TipShown?.Invoke(new TipShown(tip));
            }
        }

        private LevelInfo Endless(int number)
        {
            ulong seed = _rules.EndlessSeed * 1000003UL + (ulong)number;
            var random = new Pcg32(seed, 99);
            var spec = new LevelSpec
            {
                Colors = _rules.EndlessColors,
                Hidden = random.Range(_rules.EndlessHiddenMin, _rules.EndlessHiddenMax + 1),
                Lids = random.Range(0, _rules.EndlessLidsMax + 1),
            };
            GeneratedLevel made = LevelGenerator.Generate(spec, seed, _rules.EndlessBudget);
            LevelLabel label = Bots.LabelFor(Bots.GreedyWinRate(made.State, seed, 20, 300));
            return new LevelInfo(number, "endless-" + number, 1, seed, label, spec.Capacity, TipKind.None, new List<Move>(), made.State.Encode(spec.Capacity));
        }

        private LevelInfo EndlessOrder(int number)
        {
            ulong seed = _rules.EndlessSeed * 1000003UL + 500000UL + (ulong)number;
            var random = new Pcg32(seed, 77);
            var spec = OrderSpec.Random(random, 1 + random.Range(0, 2));
            GeneratedLevel made = LevelGenerator.GenerateOrder(spec, seed, _rules.EndlessBudget);
            var visit = new Visit(Visit.Stranger, Visit.StrangerRequest, Visit.StrangerPotion, Visit.StrangerThanks);
            return new LevelInfo(number, "order-endless-" + number, 1, seed, LevelLabel.Hard, spec.Capacity, TipKind.None, new List<Move>(), made.State.Encode(spec.Capacity), GameMode.Orders, null, visit);
        }

        public void Save()
        {
            _save.Save(SaveKey, SaveData.Write(this, _stock, _tipsSeen));
        }

        private void Load()
        {
            string text = _save.Load(SaveKey);
            SaveProblem = _save.LastProblem;
            if (text == null)
            {
                return;
            }

            SaveData data;
            int level, paletteLevel, coins, wins, losses, undo, shuffle, add;
            bool sound, symbols, shortMotion;
            string language;
            var tips = new List<TipKind>();
            try
            {
                data = SaveData.Read(text);
                level = Math.Max(1, data.Int("level", 1));
                paletteLevel = Math.Max(1, data.Int("orders.level", 1));
                coins = Math.Max(0, data.Int("coins", 0));
                wins = data.Int("wins", 0);
                losses = data.Int("losses", 0);
                undo = Math.Max(0, data.Int("stock.undo", _rules.StartUndo));
                shuffle = Math.Max(0, data.Int("stock.shuffle", _rules.StartShuffle));
                add = Math.Max(0, data.Int("stock.add", _rules.StartAddBottle));
                sound = data.Int("sound", 1) == 1;
                symbols = data.Int("symbols", 1) == 1;
                shortMotion = data.Int("short", 0) == 1;
                language = data.Text("language", "");
                foreach (string tip in data.Text("tips", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    tips.Add(LevelInfo.ParseTip(tip));
                }
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is OverflowException)
            {
                SaveProblem = "the save could not be read, the game starts fresh: " + e.Message;
                return;
            }

            LevelNumber = level;
            OrdersNumber = paletteLevel;
            Coins = coins;
            Wins = wins;
            Losses = losses;
            _stock[(int)Helper.Undo] = undo;
            _stock[(int)Helper.Shuffle] = shuffle;
            _stock[(int)Helper.AddBottle] = add;
            Preferences.Sound = sound;
            Preferences.Symbols = symbols;
            Preferences.ShortMotion = shortMotion;
            Preferences.Language = language;
            foreach (TipKind tip in tips)
            {
                _tipsSeen.Add(tip);
            }

            try
            {
                GameMode mode = data.Text("attempt.mode", "main") == "orders" ? GameMode.Orders : GameMode.Main;
                Puzzle = SaveData.ReadAttempt(data, At(mode, Number(mode)));
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is InvalidOperationException || e is OverflowException || e is IndexOutOfRangeException)
            {
                SaveProblem = "the attempt in the save could not be read, the level starts again: " + e.Message;
                Puzzle = null;
            }
        }
    }
}
