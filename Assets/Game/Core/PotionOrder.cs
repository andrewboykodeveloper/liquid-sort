using System;
using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum OrderPhase
    {
        None,
        Request,
        Field,
        BatchResult,
        Ritual,
        Result,
    }

    public enum HintAnswer
    {
        Shown,
        NoneLeft,
        NoneFound,
        NotNow,
    }

    public enum OrderScreen
    {
        None,
        Request,
        Field,
        Restart,
        BatchResult,
        Ritual,
        Result,

        LoadFailed,
    }

    public sealed class OrderSnapshot
    {
        public const int Version = 2;
        public const int FirstVersion = 1;

        private static readonly string[] PhaseNames = { "none", "request", "field", "batch_result", "ritual", "result" };

        public OrderSnapshot(int schemaVersion, string orderId, int orderRevision, OrderPhase phase, int batchIndex, string batchLayoutHash, string position, string undoStack, string completed, string poured, string sealReceipt, string batchStars = "", string hintsUsed = "")
        {
            SchemaVersion = schemaVersion;
            OrderId = orderId;
            OrderRevision = orderRevision;
            Phase = phase;
            BatchIndex = batchIndex;
            BatchLayoutHash = batchLayoutHash;
            Position = position;
            UndoStack = undoStack;
            Completed = completed;
            Poured = poured;
            SealReceipt = sealReceipt;
            BatchStars = batchStars;
            HintsUsed = hintsUsed;
        }

        public int SchemaVersion { get; }

        public string OrderId { get; }

        public int OrderRevision { get; }

        public OrderPhase Phase { get; }

        public int BatchIndex { get; }

        public string BatchLayoutHash { get; }

        public string Position { get; }

        public string UndoStack { get; }

        public string Completed { get; }

        public string Poured { get; }

        public string SealReceipt { get; }

        public string BatchStars { get; }

        public string HintsUsed { get; }

        public static string PhaseName(OrderPhase phase)
        {
            return PhaseNames[(int)phase];
        }

        public string ToJson()
        {
            return FlatJson.Write(new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>("schema_version", SchemaVersion),
                new KeyValuePair<string, object>("order_id", OrderId),
                new KeyValuePair<string, object>("order_revision", OrderRevision),
                new KeyValuePair<string, object>("phase", PhaseName(Phase)),
                new KeyValuePair<string, object>("batch_index", BatchIndex),
                new KeyValuePair<string, object>("batch_layout_hash", BatchLayoutHash),
                new KeyValuePair<string, object>("position_encoded", Position),
                new KeyValuePair<string, object>("undo_stack", UndoStack),
                new KeyValuePair<string, object>("completed_batch_ids", Completed),
                new KeyValuePair<string, object>("poured_ids", Poured),
                new KeyValuePair<string, object>("seal_receipt", SealReceipt),
                new KeyValuePair<string, object>("batch_stars", BatchStars),
                new KeyValuePair<string, object>("hints_used", HintsUsed),
            });
        }

        public static OrderSnapshot Parse(string text)
        {
            Dictionary<string, object> fields = FlatJson.Read(text);
            string phaseName = Text(fields, "phase");
            int phase = Array.IndexOf(PhaseNames, phaseName);
            if (phase < 1)
            {
                throw new FormatException("phase is " + phaseName);
            }

            int version = Number(fields, "schema_version");
            bool rated = version >= Version;
            return new OrderSnapshot(
                version,
                Text(fields, "order_id"),
                Number(fields, "order_revision"),
                (OrderPhase)phase,
                Number(fields, "batch_index"),
                Text(fields, "batch_layout_hash"),
                Text(fields, "position_encoded"),
                Text(fields, "undo_stack"),
                Text(fields, "completed_batch_ids"),
                Text(fields, "poured_ids"),
                Text(fields, "seal_receipt"),
                rated ? Text(fields, "batch_stars") : string.Empty,
                rated ? Text(fields, "hints_used") : string.Empty);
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
    }

    public sealed class PotionOrder
    {
        public const string Key = "order-tobias-warm";
        public const int Capacity = 4;
        public const int BatchCount = 3;

        public const int HintBudget = 3;
        public const int MaxStars = 3;

        private const char HistorySeparator = '|';
        private const char IdSeparator = ',';

        private readonly LessonSave _save;
        private readonly List<string> _completed = new List<string>();
        private readonly List<string> _poured = new List<string>();
        private readonly List<int> _stars = new List<int>();
        private readonly List<int> _hints = new List<int>();
        private string _receipt = string.Empty;
        private string _pendingPour;
        private bool _loadFailed;
        private bool _won;
        private OrderCard _card = OrderBook.First;
        private readonly WrittenFact _written = new WrittenFact();

        public PotionOrder(ISaveStorage storage)
        {
            _save = new LessonSave(storage, Key);
            Load();
        }

        public OrderCard Card => _card;

        public OrderPhase Phase { get; private set; }

        public OrderScreen Screen { get; private set; }

        public int BatchIndex { get; private set; }

        public FreeField Field { get; private set; }

        public IReadOnlyList<string> Completed => _completed;

        public IReadOnlyList<string> Poured => _poured;

        public string Receipt => _receipt;

        public IReadOnlyList<int> Stars => _stars;

        public int TotalStars => Sum(_stars);

        public bool Rated => _stars.Count == _completed.Count && !_stars.Contains(0);

        public int OrderStars => Rated && _stars.Count > 0 ? RatingOf(TotalStars, _stars.Count) : 0;

        public static int RatingOf(int total, int brews)
        {
            return Math.Max(1, Math.Min(MaxStars, (int)Math.Floor((double)total / brews + 0.5)));
        }

        public int HintsLeft => Math.Max(0, HintBudget - Sum(_hints));

        public int HintsHere => BatchIndex < _hints.Count ? _hints[BatchIndex] : 0;

        public bool Sealed => _receipt.Length > 0;

        public bool Revealing => Screen == OrderScreen.Ritual && Phase == OrderPhase.Result;

        public bool RevealReady => Revealing && !SaveFailed;

        public bool Replaying { get; private set; }

        public int PendingPour => _pendingPour == null ? -1 : _card.IndexOf(_pendingPour);

        public int PourToDraw => SaveFailed ? -1 : PendingPour;

        public bool OnField => Screen == OrderScreen.Field;

        public bool LoadFailed => _loadFailed;

        public bool SaveFailed => _save.Failed;

        public string SaveProblem => _save.Problem;

        public string LoadProblem => _save.LoadProblem;

        public bool UsedBackup { get; private set; }

        public LessonLoad Loaded { get; private set; }

        public IPathFacts Facts { get; set; }

        public bool Begun => Phase != OrderPhase.None || _loadFailed;

        public bool Still => OnField && !SaveFailed && !Field.Moving;

        public bool CanUndo => Still && Field.Puzzle.CanUndo;

        public bool CanHint => Still && !Field.Won;

        public string Snapshot => MakeSnapshot().ToJson();

        public bool IsDone(int index)
        {
            return _completed.Contains(_card.Brews[index].Id);
        }

        public bool IsPoured(int index)
        {
            return _poured.Contains(_card.Brews[index].Id);
        }

        public void StartRequest()
        {
            if (Phase != OrderPhase.None || _loadFailed)
            {
                return;
            }

            Phase = OrderPhase.Request;
            Screen = OrderScreen.Request;
            Persist();
        }

        public void Accept()
        {
            if (Screen != OrderScreen.Request || SaveFailed)
            {
                return;
            }

            Facts?.OrderAccepted(_card.OrderId, _card.Number);
            OpenField(0);
        }

        public TapOutcome Tap(int bottle)
        {
            if (!OnField || SaveFailed)
            {
                return new TapOutcome(TapKind.Ignored, bottle, Refusal.None, default);
            }

            TapOutcome outcome = Field.Tap(bottle);
            if (outcome.Kind != TapKind.Poured)
            {
                return outcome;
            }

            if (Field.Won)
            {
                _completed.Add(_card.Brews[BatchIndex].Id);
                _stars.Add(_card.Brews[BatchIndex].StarsFor(Field.Moves, HintsHere));
                Phase = OrderPhase.BatchResult;
            }

            Persist();
            if (Field.Won)
            {
                string order = _card.OrderId;
                int brew = BatchIndex, moves = Field.Moves, hints = HintsHere, stars = _stars[_stars.Count - 1];
                _written.After(SaveFailed, () => Facts?.BrewWon(order, brew, moves, hints, stars));
            }

            return outcome;
        }

        public void PourShown()
        {
            if (Field == null || !Field.Moving)
            {
                return;
            }

            Field.PourShown();
            if (Phase == OrderPhase.BatchResult && Screen == OrderScreen.Field)
            {
                Screen = OrderScreen.BatchResult;
            }
        }

        public bool Undo()
        {
            if (!CanUndo)
            {
                return false;
            }

            Field.Undo();
            Persist();
            return true;
        }

        public void AskRestart()
        {
            if (OnField && !SaveFailed && !Field.Moving)
            {
                Field.Settle();
                Screen = OrderScreen.Restart;
            }
        }

        public void ConfirmRestart()
        {
            if (Screen != OrderScreen.Restart || SaveFailed)
            {
                return;
            }

            string restarted = _card.OrderId;
            int restartedBrew = BatchIndex, movesBefore = Field.Moves, hintsBefore = HintsHere;
            Field.Restart();
            Screen = OrderScreen.Field;
            Persist();
            _written.After(SaveFailed, () => Facts?.BrewRestarted(restarted, restartedBrew, movesBefore, hintsBefore));
        }

        public void CancelRestart()
        {
            if (Screen == OrderScreen.Restart)
            {
                Screen = OrderScreen.Field;
            }
        }

        public void RestartBrew()
        {
            AskRestart();
            ConfirmRestart();
        }

        public HintAnswer Hint()
        {
            if (HintsLeft <= 0)
            {
                return HintAnswer.NoneLeft;
            }

            if (!OnField || SaveFailed)
            {
                return HintAnswer.NotNow;
            }

            if (!Field.AskHint())
            {
                return HintAnswer.NoneFound;
            }

            _hints[BatchIndex]++;
            Persist();
            string hinted = _card.OrderId;
            int hintedBrew = BatchIndex;
            _written.After(SaveFailed, () => Facts?.HintShown(hinted, hintedBrew));
            return HintAnswer.Shown;
        }

        public void Next()
        {
            if (Screen != OrderScreen.BatchResult || SaveFailed)
            {
                return;
            }

            if (BatchIndex < BatchCount - 1)
            {
                OpenField(BatchIndex + 1);
                return;
            }

            Field = null;
            _poured.Clear();
            Spell = null;
            Phase = OrderPhase.Ritual;
            Screen = OrderScreen.Ritual;
            Persist();
            Facts?.RitualStarted(_card.OrderId);
        }

        public bool PourIn(int index)
        {
            if (Screen != OrderScreen.Ritual || Phase != OrderPhase.Ritual || SaveFailed || _pendingPour != null || index < 0 || index >= BatchCount || !IsDone(index) || IsPoured(index))
            {
                return false;
            }

            _poured.Add(_card.Brews[index].Id);
            _pendingPour = _card.Brews[index].Id;
            Persist();
            return true;
        }

        public void PourInShown()
        {
            _pendingPour = null;
        }

        public bool ShowsPoured(int index)
        {
            return IsPoured(index) && PendingPour != index;
        }

        public int PouredShown => _poured.Count - (_pendingPour == null ? 0 : 1);

        public bool CanSeal => Screen == OrderScreen.Ritual && Phase == OrderPhase.Ritual && !SaveFailed && _pendingPour == null && _poured.Count == BatchCount;

        public Spell Spell { get; private set; }

        public Spell BeginSpell()
        {
            if (!CanSeal)
            {
                return null;
            }

            if (Spell == null)
            {
                var colors = new List<int>();
                foreach (string id in _poured)
                {
                    foreach (OrderBrew brew in _card.Brews)
                    {
                        if (brew.Id == id)
                        {
                            colors.Add(brew.Essence);
                        }
                    }
                }

                Spell = new Spell(colors);
            }

            return Spell;
        }

        public bool SealBySpell()
        {
            return Spell != null && Spell.Phase == SpellPhase.Done && Seal();
        }

        public bool Seal()
        {
            if (!CanSeal)
            {
                return false;
            }

            Spell = null;
            _receipt = _card.ReceiptKey;
            Phase = OrderPhase.Result;
            _won = true;
            Persist();
            string sealedOrder = _card.OrderId;
            int stars = OrderStars, totalStars = TotalStars;
            _written.After(SaveFailed, () => Facts?.OrderSealed(sealedOrder, stars, totalStars));
            return true;
        }

        public void RevealShown()
        {
            if (Revealing)
            {
                Screen = OrderScreen.Result;
                Replaying = false;
            }
        }

        public bool TakeWin()
        {
            bool won = _won;
            _won = false;
            return won;
        }

        public void WatchAgain()
        {
            if (Screen == OrderScreen.Result)
            {
                Replaying = true;
                Screen = OrderScreen.Ritual;
            }
        }

        public void Home()
        {
            if (Screen == OrderScreen.None || SaveFailed || Revealing)
            {
                return;
            }

            if (Screen == OrderScreen.LoadFailed)
            {
                Screen = OrderScreen.None;
                return;
            }

            Field?.Settle();
            _pendingPour = null;
            _won = false;
            Screen = OrderScreen.None;
            PersistIfChanged();
        }

        public void Continue()
        {
            if (Screen != OrderScreen.None)
            {
                return;
            }

            if (_loadFailed)
            {
                Screen = OrderScreen.LoadFailed;
                return;
            }

            Field?.Settle();
            Screen = ScreenOf(Phase);
        }

        public void RestartAfterLoadFailure()
        {
            if (Screen != OrderScreen.LoadFailed)
            {
                return;
            }

            _loadFailed = false;
            ClearProgress();
            OpenField(0);
        }

        public void Replay()
        {
            if (Screen != OrderScreen.Result || SaveFailed)
            {
                return;
            }

            Begin(_card);
        }

        public void NextOrder()
        {
            if (Screen != OrderScreen.Result || SaveFailed)
            {
                return;
            }

            Begin(OrderBook.At(_card.Number + 1));
        }

        public bool RetrySave()
        {
            bool written = _save.Retry();
            _written.Retried(written);
            return written;
        }

        public void Suspend()
        {
            if (!SaveFailed && !_loadFailed && Phase != OrderPhase.None)
            {
                PersistIfChanged();
            }
        }

        private static OrderScreen ScreenOf(OrderPhase phase)
        {
            switch (phase)
            {
                case OrderPhase.Request:
                    return OrderScreen.Request;
                case OrderPhase.Field:
                    return OrderScreen.Field;
                case OrderPhase.BatchResult:
                    return OrderScreen.BatchResult;
                case OrderPhase.Ritual:
                    return OrderScreen.Ritual;
                case OrderPhase.Result:
                    return OrderScreen.Result;
                default:
                    return OrderScreen.None;
            }
        }

        private static List<string> Split(string text, char separator)
        {
            var list = new List<string>();
            if (text.Length > 0)
            {
                list.AddRange(text.Split(separator));
            }

            return list;
        }

        private static int Sum(List<int> numbers)
        {
            int total = 0;
            foreach (int n in numbers)
            {
                total += n;
            }

            return total;
        }

        private static int HintsKept(OrderPhase phase, int index)
        {
            switch (phase)
            {
                case OrderPhase.Field:
                case OrderPhase.BatchResult:
                    return index + 1;
                case OrderPhase.Ritual:
                case OrderPhase.Result:
                    return BatchCount;
                default:
                    return 0;
            }
        }

        private static List<int> Numbers(string text)
        {
            var numbers = new List<int>();
            foreach (string part in Split(text, IdSeparator))
            {
                if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                {
                    throw new FormatException("not a number: " + part);
                }

                numbers.Add(number);
            }

            return numbers;
        }

        private void ClearProgress()
        {
            _completed.Clear();
            _poured.Clear();
            Spell = null;
            _stars.Clear();
            _hints.Clear();
            _receipt = string.Empty;
            _pendingPour = null;
        }

        private void Begin(OrderCard card)
        {
            _card = card;
            ClearProgress();
            Field = null;
            BatchIndex = 0;
            Replaying = false;
            _won = false;
            Phase = OrderPhase.Request;
            Screen = OrderScreen.Request;
            Persist();
        }

        private void OpenField(int index)
        {
            while (_hints.Count <= index)
            {
                _hints.Add(0);
            }

            BatchIndex = index;
            Field = new FreeField(_card.LevelOf(index));
            Phase = OrderPhase.Field;
            Screen = OrderScreen.Field;
            Persist();
            Facts?.BrewStarted(_card.OrderId, index);
        }

        private OrderSnapshot MakeSnapshot()
        {
            bool onField = Field != null && (Phase == OrderPhase.Field || Phase == OrderPhase.BatchResult);
            return new OrderSnapshot(
                OrderSnapshot.Version,
                _card.OrderId,
                _card.Revision,
                Phase,
                BatchIndex,
                _card.Brews[BatchIndex].LayoutHash,
                onField ? Field.Position : string.Empty,
                onField ? string.Join(HistorySeparator.ToString(), Field.History) : string.Empty,
                string.Join(IdSeparator.ToString(), _completed),
                string.Join(IdSeparator.ToString(), _poured),
                _receipt,
                string.Join(IdSeparator.ToString(), _stars),
                string.Join(IdSeparator.ToString(), _hints));
        }

        private void Persist()
        {
            _save.Persist(MakeSnapshot().ToJson());
        }

        private void PersistIfChanged()
        {
            if (Phase != OrderPhase.None && MakeSnapshot().ToJson() != _save.Written)
            {
                Persist();
            }
        }

        private void Load()
        {
            LessonLoad found = _save.Load(ProblemOf, out string text);
            Loaded = found;
            if (found == LessonLoad.Broken)
            {
                _card = OrderNamedBy(_save.Damaged) ?? OrderNamedBy(_save.DamagedBackup) ?? OrderBook.First;
                _loadFailed = true;
                Screen = OrderScreen.LoadFailed;
                return;
            }

            if (found == LessonLoad.Nothing)
            {
                return;
            }

            var s = OrderSnapshot.Parse(text);
            _card = OrderBook.Find(s.OrderId);
            Phase = s.Phase;
            BatchIndex = s.BatchIndex;
            _completed.AddRange(Split(s.Completed, IdSeparator));
            _poured.AddRange(Split(s.Poured, IdSeparator));
            _receipt = s.SealReceipt;
            _stars.AddRange(Numbers(s.BatchStars));
            _hints.AddRange(Numbers(s.HintsUsed));
            while (_stars.Count < _completed.Count)
            {
                _stars.Add(0);
            }

            while (_hints.Count < HintsKept(Phase, BatchIndex))
            {
                _hints.Add(0);
            }

            if (Phase == OrderPhase.Field || Phase == OrderPhase.BatchResult)
            {
                Field = new FreeField(_card.LevelOf(BatchIndex));
                Field.Restore(s.Position, Split(s.UndoStack, HistorySeparator));
            }

            UsedBackup = found == LessonLoad.Backup;
            Screen = ScreenOf(Phase);
        }

        private static OrderCard OrderNamedBy(string text)
        {
            if (text == null)
            {
                return null;
            }

            try
            {
                string id = OrderSnapshot.Parse(text).OrderId;
                return id == null ? null : OrderBook.Find(id);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private static string ProblemOf(string text)
        {
            try
            {
                var s = OrderSnapshot.Parse(text);
                OrderCard card = OrderBook.Find(s.OrderId);
                return card == null ? "it is no order of the book: " + s.OrderId : Check(s, card);
            }
            catch (FormatException e)
            {
                return e.Message;
            }
        }

        private static string Check(OrderSnapshot s, OrderCard card)
        {
            if (s.SchemaVersion != OrderSnapshot.Version && s.SchemaVersion != OrderSnapshot.FirstVersion)
            {
                return "schema_version is " + s.SchemaVersion.ToString(CultureInfo.InvariantCulture);
            }

            if (s.OrderRevision != card.Revision)
            {
                return "it is another revision: " + s.OrderId + " r" + s.OrderRevision.ToString(CultureInfo.InvariantCulture);
            }

            if (s.BatchIndex < 0 || s.BatchIndex >= BatchCount || s.BatchLayoutHash != card.Brews[s.BatchIndex].LayoutHash)
            {
                return "batch " + s.BatchIndex.ToString(CultureInfo.InvariantCulture) + " is not this order's";
            }

            List<string> completed = Split(s.Completed, IdSeparator);
            for (int i = 0; i < completed.Count; i++)
            {
                if (i >= BatchCount || completed[i] != card.Brews[i].Id)
                {
                    return "completed_batch_ids is " + s.Completed;
                }
            }

            List<string> poured = Split(s.Poured, IdSeparator);
            var seen = new HashSet<string>();
            foreach (string id in poured)
            {
                if (!completed.Contains(id) || !seen.Add(id))
                {
                    return "poured_ids is " + s.Poured;
                }
            }

            if (s.SealReceipt.Length > 0 && s.SealReceipt != card.ReceiptKey)
            {
                return "seal_receipt is " + s.SealReceipt;
            }

            if (s.SchemaVersion == OrderSnapshot.Version)
            {
                List<int> stars = Numbers(s.BatchStars);
                List<int> hints = Numbers(s.HintsUsed);
                if (stars.Count != completed.Count || stars.Exists(n => n < 1 || n > MaxStars))
                {
                    return "batch_stars is " + s.BatchStars;
                }

                if (hints.Count != HintsKept(s.Phase, s.BatchIndex) || hints.Exists(n => n < 0) || Sum(hints) > HintBudget)
                {
                    return "hints_used is " + s.HintsUsed;
                }
            }

            List<string> history = Split(s.UndoStack, HistorySeparator);
            bool onField = s.Phase == OrderPhase.Field || s.Phase == OrderPhase.BatchResult;
            if (!onField && (s.Position.Length > 0 || history.Count > 0))
            {
                return "a position is kept off the field";
            }

            if (onField && !new FreeField(card.LevelOf(s.BatchIndex)).IsChain(s.Position, history))
            {
                return "position_encoded is no place of brew " + card.Brews[s.BatchIndex].Id + ": " + s.Position;
            }

            bool won = onField && PuzzleState.Decode(s.Position, Capacity).IsWon;
            bool isSealed = s.SealReceipt.Length > 0;
            bool fits;
            switch (s.Phase)
            {
                case OrderPhase.Request:
                    fits = completed.Count == 0 && poured.Count == 0 && !isSealed && s.BatchIndex == 0;
                    break;
                case OrderPhase.Field:
                    fits = completed.Count == s.BatchIndex && poured.Count == 0 && !isSealed && !won;
                    break;
                case OrderPhase.BatchResult:
                    fits = completed.Count == s.BatchIndex + 1 && poured.Count == 0 && !isSealed && won;
                    break;
                case OrderPhase.Ritual:
                    fits = completed.Count == BatchCount && !isSealed && s.BatchIndex == BatchCount - 1;
                    break;
                default:
                    fits = completed.Count == BatchCount && poured.Count == BatchCount && isSealed && s.BatchIndex == BatchCount - 1;
                    break;
            }

            return fits ? null : "phase " + OrderSnapshot.PhaseName(s.Phase) + " does not go with brews " + s.Completed + ", bowl " + s.Poured + (isSealed ? ", sealed" : string.Empty);
        }
    }
}
