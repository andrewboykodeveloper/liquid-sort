using System;
using System.Collections.Generic;
using System.Text;

namespace LiquidSort.Core
{
    public enum Refusal
    {
        None,
        SameBottle,
        EmptySource,
        SourceClosed,
        SourceComplete,
        TargetClosed,
        TargetFull,
        ColorMismatch,
        MixerOnlyPrimaries,
        MixNotNeeded,
        VialWrongColor,
        SourceVial,
    }

    public readonly struct PourResult
    {
        public PourResult(Refusal refusal)
        {
            Refusal = refusal;
            From = -1;
            To = -1;
            Color = -1;
            Quantity = 0;
            RevealedBottle = -1;
            RevealedColor = -1;
            Completed = false;
            OpenedLids = 0;
            Won = false;
            MixedColor = -1;
        }

        public PourResult(int from, int to, int color, int quantity, int revealedBottle, int revealedColor, bool completed, long openedLids, bool won, int mixedColor = -1)
        {
            MixedColor = mixedColor;
            Refusal = Refusal.None;
            From = from;
            To = to;
            Color = color;
            Quantity = quantity;
            RevealedBottle = revealedBottle;
            RevealedColor = revealedColor;
            Completed = completed;
            OpenedLids = openedLids;
            Won = won;
        }

        public Refusal Refusal { get; }

        public bool Accepted => Refusal == Refusal.None;

        public int From { get; }

        public int To { get; }

        public int Color { get; }

        public int Quantity { get; }

        public int RevealedBottle { get; }

        public int RevealedColor { get; }

        public bool Completed { get; }

        public long OpenedLids { get; }

        public bool Won { get; }

        public int MixedColor { get; }
    }

    public sealed class PuzzleState : IEquatable<PuzzleState>
    {
        public const int MaxSlots = 7;
        public const int MaxBottles = 60;
        public const int MaxColors = 30;

        private const int Header = 6;
        private const int BottleHeader = 3;
        private const byte HiddenBit = 0x80;
        private const byte MixerBit = 0x80;
        private const byte CapacityMask = 0x7F;

        public const int Red = 0;
        public const int Blue = 1;
        public const int Yellow = 2;
        public const int Green = 3;
        public const int Purple = 4;
        public const int Orange = 5;

        public const int MixerCapacity = 2;
        private const byte ColorMask = 0x7F;

        private readonly byte[] _data;

        private PuzzleState(byte[] data)
        {
            _data = data;
        }

        public int BottleCount => _data[0];

        public int Slots => _data[1];

        private int Stride => BottleHeader + 2 * _data[1];

        public static PuzzleState Empty(int bottles, int slots)
        {
            if (slots < 1 || slots > MaxSlots)
            {
                throw new ArgumentException($"slots must be 1..{MaxSlots}: {slots}");
            }

            if (bottles < 0 || bottles > MaxBottles)
            {
                throw new ArgumentException($"bottles must be 0..{MaxBottles}: {bottles}");
            }

            byte[] data = new byte[Header + bottles * (BottleHeader + 2 * slots)];
            data[0] = (byte)bottles;
            data[1] = (byte)slots;
            return new PuzzleState(data);
        }

        public PuzzleState Clone()
        {
            return new PuzzleState((byte[])_data.Clone());
        }

        public PuzzleState WithEmptyBottle(int capacity)
        {
            PuzzleState next = Empty(BottleCount + 1, Slots);
            Array.Copy(_data, 2, next._data, 2, _data.Length - 2);
            next.SetCapacity(BottleCount, capacity);
            return next;
        }

        public int Capacity(int bottle)
        {
            return _data[Offset(bottle)] & CapacityMask;
        }

        public bool IsMixer(int bottle)
        {
            return (_data[Offset(bottle)] & MixerBit) != 0;
        }

        public void SetMixer(int bottle, bool mixer)
        {
            int at = Offset(bottle);
            _data[at] = (byte)(mixer ? _data[at] | MixerBit : _data[at] & CapacityMask);
        }

        public bool IsVial(int bottle)
        {
            return _data[Offset(bottle) + BottleHeader + Slots] != 0;
        }

        public int RecipeAt(int bottle, int index)
        {
            return index < Slots ? _data[Offset(bottle) + BottleHeader + Slots + index] - 1 : -1;
        }

        public void SetRecipe(int bottle, IReadOnlyList<int> colors)
        {
            if (colors.Count < 1 || colors.Count > Slots)
            {
                throw new ArgumentException($"a recipe holds 1..{Slots} portions: {colors.Count}");
            }

            SetCapacity(bottle, colors.Count);
            int at = Offset(bottle) + BottleHeader + Slots;
            for (int i = 0; i < Slots; i++)
            {
                _data[at + i] = (byte)(i < colors.Count ? colors[i] + 1 : 0);
            }
        }

        public int LayerLeft(int bottle)
        {
            int size = Size(bottle);
            int next = RecipeAt(bottle, size);
            int left = 0;
            for (int i = size; i < Capacity(bottle) && RecipeAt(bottle, i) == next; i++)
            {
                left++;
            }

            return left;
        }

        public bool HasVials
        {
            get
            {
                for (int b = 0; b < BottleCount; b++)
                {
                    if (IsVial(b))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool HasMixer
        {
            get
            {
                for (int b = 0; b < BottleCount; b++)
                {
                    if (IsMixer(b))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool MixesLimited => _data[2] != 0;

        public int MixBudget(int color)
        {
            return color >= Green && color <= Orange ? _data[3 + color - Green] : 0;
        }

        public void SetMixBudget(int color, int count)
        {
            if (color < Green || color > Orange || count < 0 || count > 255)
            {
                throw new ArgumentException($"no budget of {count} for color {color}");
            }

            _data[2] = 1;
            _data[3 + color - Green] = (byte)count;
        }

        public int CountOf(int color)
        {
            int n = 0;
            for (int b = 0; b < BottleCount; b++)
            {
                int size = Size(b);
                for (int i = 0; i < size; i++)
                {
                    n += ColorAt(b, i) == color ? 1 : 0;
                }
            }

            return n;
        }

        public static bool IsPrimary(int color)
        {
            return color == Red || color == Blue || color == Yellow;
        }

        public static int Mix(int a, int b)
        {
            if (a == b || !IsPrimary(a) || !IsPrimary(b))
            {
                return -1;
            }

            if (a != Red && b != Red)
            {
                return Green;
            }

            return a != Blue && b != Blue ? Orange : Purple;
        }

        public void SetCapacity(int bottle, int capacity)
        {
            if (capacity < 1 || capacity > Slots)
            {
                throw new ArgumentException($"capacity must be 1..{Slots}: {capacity}");
            }

            int at = Offset(bottle);
            _data[at] = (byte)(capacity | (_data[at] & MixerBit));
        }

        public int LidColor(int bottle)
        {
            return _data[Offset(bottle) + 1] - 1;
        }

        public bool LidOpen(int bottle)
        {
            return _data[Offset(bottle) + 2] != 0;
        }

        public void SetLid(int bottle, int color, bool open)
        {
            int at = Offset(bottle);
            _data[at + 1] = (byte)(color + 1);
            _data[at + 2] = (byte)(open ? 1 : 0);
        }

        public bool IsClosed(int bottle)
        {
            return LidColor(bottle) >= 0 && !LidOpen(bottle);
        }

        public int Size(int bottle)
        {
            int at = Offset(bottle) + BottleHeader;
            int slots = Slots;
            int n = 0;
            while (n < slots && _data[at + n] != 0)
            {
                n++;
            }

            return n;
        }

        public int Free(int bottle)
        {
            return Capacity(bottle) - Size(bottle);
        }

        public bool IsEmpty(int bottle)
        {
            return _data[Offset(bottle) + BottleHeader] == 0;
        }

        public int ColorAt(int bottle, int index)
        {
            byte cell = _data[Offset(bottle) + BottleHeader + index];
            return cell == 0 ? -1 : (cell & ColorMask) - 1;
        }

        public bool HiddenAt(int bottle, int index)
        {
            return (_data[Offset(bottle) + BottleHeader + index] & HiddenBit) != 0;
        }

        public void Push(int bottle, int color, bool hidden = false)
        {
            if (color < 0 || color >= MaxColors)
            {
                throw new ArgumentException($"color must be 0..{MaxColors - 1}: {color}");
            }

            int size = Size(bottle);
            if (size >= Capacity(bottle))
            {
                throw new InvalidOperationException($"bottle {bottle} is full");
            }

            _data[Offset(bottle) + BottleHeader + size] = (byte)((color + 1) | (hidden ? HiddenBit : 0));
        }

        public void SetHidden(int bottle, int index, bool hidden)
        {
            int at = Offset(bottle) + BottleHeader + index;
            if (_data[at] == 0)
            {
                throw new InvalidOperationException($"no portion at {bottle}:{index}");
            }

            _data[at] = (byte)(hidden ? _data[at] | HiddenBit : _data[at] & ColorMask);
        }

        public void SetColor(int bottle, int index, int color)
        {
            int at = Offset(bottle) + BottleHeader + index;
            if (_data[at] == 0)
            {
                throw new InvalidOperationException($"no portion at {bottle}:{index}");
            }

            _data[at] = (byte)((color + 1) | (_data[at] & HiddenBit));
        }

        public int TopColor(int bottle)
        {
            int size = Size(bottle);
            return size == 0 ? -1 : ColorAt(bottle, size - 1);
        }

        public int TopRun(int bottle)
        {
            int size = Size(bottle);
            if (size == 0)
            {
                return 0;
            }

            int color = ColorAt(bottle, size - 1);
            int run = 0;
            for (int i = size - 1; i >= 0 && !HiddenAt(bottle, i) && ColorAt(bottle, i) == color; i--)
            {
                run++;
            }

            return run;
        }

        public bool IsComplete(int bottle)
        {
            if (IsMixer(bottle))
            {
                return false;
            }

            if (IsVial(bottle))
            {
                return Size(bottle) == Capacity(bottle);
            }

            int capacity = Capacity(bottle);
            if (Size(bottle) != capacity)
            {
                return false;
            }

            int color = ColorAt(bottle, 0);
            for (int i = 1; i < capacity; i++)
            {
                if (ColorAt(bottle, i) != color)
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsWon
        {
            get
            {
                if (HasVials)
                {
                    for (int b = 0; b < BottleCount; b++)
                    {
                        if (IsVial(b) && !IsComplete(b))
                        {
                            return false;
                        }
                    }

                    return true;
                }

                for (int b = 0; b < BottleCount; b++)
                {
                    if (!IsEmpty(b) && !IsComplete(b))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public bool HasHidden
        {
            get
            {
                for (int b = 0; b < BottleCount; b++)
                {
                    int size = Size(b);
                    for (int i = 0; i < size; i++)
                    {
                        if (HiddenAt(b, i))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        public bool HasLids
        {
            get
            {
                for (int b = 0; b < BottleCount; b++)
                {
                    if (LidColor(b) >= 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public Refusal SourceRefusal(int bottle)
        {
            if (IsEmpty(bottle))
            {
                return Refusal.EmptySource;
            }

            if (IsClosed(bottle))
            {
                return Refusal.SourceClosed;
            }

            if (IsVial(bottle))
            {
                return Refusal.SourceVial;
            }

            return IsComplete(bottle) ? Refusal.SourceComplete : Refusal.None;
        }

        public Refusal Check(int from, int to)
        {
            if (from == to)
            {
                return Refusal.SameBottle;
            }

            Refusal source = SourceRefusal(from);
            if (source != Refusal.None)
            {
                return source;
            }

            if (IsClosed(to))
            {
                return Refusal.TargetClosed;
            }

            if (Free(to) == 0)
            {
                return Refusal.TargetFull;
            }

            if (IsVial(to))
            {
                return TopColor(from) == RecipeAt(to, Size(to)) ? Refusal.None : Refusal.VialWrongColor;
            }

            if (IsEmpty(to) || TopColor(to) == TopColor(from))
            {
                return Refusal.None;
            }

            if (IsMixer(to))
            {
                int mix = Mix(TopColor(to), TopColor(from));
                if (Size(to) != 1 || mix < 0)
                {
                    return Refusal.MixerOnlyPrimaries;
                }

                return !MixesLimited || CountOf(mix) + 2 <= MixBudget(mix) ? Refusal.None : Refusal.MixNotNeeded;
            }

            return Refusal.ColorMismatch;
        }

        public bool CanPour(int from, int to)
        {
            return Check(from, to) == Refusal.None;
        }

        public bool HasAnyMove()
        {
            for (int a = 0; a < BottleCount; a++)
            {
                if (SourceRefusal(a) != Refusal.None)
                {
                    continue;
                }

                for (int b = 0; b < BottleCount; b++)
                {
                    if (CanPour(a, b))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public PourResult Pour(int from, int to)
        {
            Refusal refusal = Check(from, to);
            if (refusal != Refusal.None)
            {
                return new PourResult(refusal);
            }

            int color = TopColor(from);
            int quantity = Math.Min(TopRun(from), Free(to));
            if (IsVial(to))
            {
                quantity = Math.Min(quantity, LayerLeft(to));
            }

            int fromAt = Offset(from) + BottleHeader;
            int size = Size(from);
            for (int i = 0; i < quantity; i++)
            {
                _data[fromAt + size - 1 - i] = 0;
                Push(to, color);
            }

            int mixed = -1;
            if (IsMixer(to) && Size(to) == 2 && ColorAt(to, 0) != ColorAt(to, 1))
            {
                mixed = Mix(ColorAt(to, 0), ColorAt(to, 1));
                SetColor(to, 0, mixed);
                SetColor(to, 1, mixed);
            }

            int revealedBottle = -1;
            int revealedColor = -1;
            int left = size - quantity;
            if (left > 0 && HiddenAt(from, left - 1))
            {
                SetHidden(from, left - 1, false);
                revealedBottle = from;
                revealedColor = ColorAt(from, left - 1);
            }

            bool completed = IsComplete(to);
            long opened = 0;
            if (completed && !IsVial(to))
            {
                for (int i = 0; i < Capacity(to); i++)
                {
                    SetHidden(to, i, false);
                }

                for (int b = 0; b < BottleCount; b++)
                {
                    if (LidColor(b) == color && !LidOpen(b))
                    {
                        _data[Offset(b) + 2] = 1;
                        opened |= 1L << b;
                    }
                }
            }

            return new PourResult(from, to, color, quantity, revealedBottle, revealedColor, completed, opened, IsWon, mixed);
        }

        public int[] ColorCounts()
        {
            int[] counts = new int[MaxColors];
            for (int b = 0; b < BottleCount; b++)
            {
                int size = Size(b);
                for (int i = 0; i < size; i++)
                {
                    counts[ColorAt(b, i)]++;
                }
            }

            return counts;
        }

        public bool ColorsFollowFrom(PuzzleState start)
        {
            int[] was = start.ColorCounts();
            int[] now = ColorCounts();
            foreach ((int a, int b) in new[] { (Red, Yellow), (Yellow, Blue), (Red, Blue) })
            {
                int mix = Mix(a, b);
                int made = now[mix] - was[mix];
                if (made < 0 || made % 2 != 0)
                {
                    return false;
                }

                now[mix] = was[mix];
                now[a] += made / 2;
                now[b] += made / 2;
            }

            for (int color = 0; color < MaxColors; color++)
            {
                if (now[color] != was[color])
                {
                    return false;
                }
            }

            return true;
        }

        public int ColorCount
        {
            get
            {
                int[] counts = ColorCounts();
                int n = 0;
                foreach (int c in counts)
                {
                    if (c > 0)
                    {
                        n++;
                    }
                }

                return n;
            }
        }

        public ulong BottleCode(int bottle)
        {
            int at = Offset(bottle);
            ulong code = _data[at];
            int slots = Slots;
            for (int i = 0; i < slots; i++)
            {
                code = (code << 8) | _data[at + BottleHeader + i];
            }

            return code;
        }

        private ulong RecipeCode(int bottle)
        {
            ulong code = 0;
            int at = Offset(bottle) + BottleHeader + Slots;
            for (int i = 0; i < Slots; i++)
            {
                code = (code << 6) | (byte)(_data[at + i] & 0x3F);
            }

            return code;
        }

        public StateKey CanonicalKey(ulong[] scratch)
        {
            int n = BottleCount;
            int free = 0;
            ulong fixedA = 0x9E3779B97F4A7C15UL;
            ulong fixedB = 0xC2B2AE3D27D4EB4FUL;
            for (int b = 0; b < n; b++)
            {
                if (IsClosed(b) || IsVial(b))
                {
                    ulong code = BottleCode(b);
                    ulong place = (ulong)(b * MaxColors + LidColor(b) + 1) ^ (RecipeCode(b) << 16);
                    fixedA = Mix(Mix(fixedA ^ code) ^ place);
                    fixedB = Mix(Mix(fixedB + code * 0x94D049BB133111EBUL) + place);
                }
                else
                {
                    scratch[free++] = BottleCode(b);
                }
            }

            Array.Sort(scratch, 0, free);
            ulong a = fixedA;
            ulong c = fixedB;
            for (int i = 0; i < free; i++)
            {
                a = Mix(a ^ scratch[i]);
                c = Mix(c + scratch[i] * 0xBF58476D1CE4E5B9UL + (ulong)i);
            }

            return new StateKey(a, c);
        }

        private static ulong Mix(ulong z)
        {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private int Offset(int bottle)
        {
            if (bottle < 0 || bottle >= BottleCount)
            {
                throw new ArgumentOutOfRangeException(nameof(bottle), bottle, $"there are {BottleCount} bottles");
            }

            return Header + bottle * Stride;
        }

        public string Encode(int capacity)
        {
            var text = new StringBuilder();
            for (int b = 0; b < BottleCount; b++)
            {
                if (b > 0)
                {
                    text.Append(' ');
                }

                int size = Size(b);
                bool mixer = IsMixer(b);
                if (IsVial(b))
                {
                    text.Append('=');
                    for (int i = 0; i < Capacity(b); i++)
                    {
                        text.Append((char)('A' + RecipeAt(b, i)));
                    }

                    if (size > 0)
                    {
                        text.Append('+').Append(size);
                    }

                    continue;
                }

                if (mixer)
                {
                    text.Append('@');
                }
                else if (size == 0)
                {
                    text.Append('-');
                }

                for (int i = 0; i < size; i++)
                {
                    char letter = (char)('A' + ColorAt(b, i));
                    text.Append(HiddenAt(b, i) ? char.ToLowerInvariant(letter) : letter);
                }

                if (LidColor(b) >= 0)
                {
                    char lid = (char)('A' + LidColor(b));
                    text.Append('#').Append(LidOpen(b) ? char.ToLowerInvariant(lid) : lid);
                }

                if (Capacity(b) != (mixer ? MixerCapacity : capacity))
                {
                    text.Append(':').Append(Capacity(b));
                }
            }

            if (MixesLimited)
            {
                text.Append(" !");
                for (int c = Green; c <= Orange; c++)
                {
                    if (MixBudget(c) > 0)
                    {
                        text.Append((char)('A' + c)).Append(MixBudget(c));
                    }
                }
            }

            return text.ToString();
        }

        public static PuzzleState Decode(string text, int capacity)
        {
            string[] tokens = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var bottles = new List<(string Cells, int Lid, bool Open, int Capacity, bool Mixer)>();
            var vials = new Dictionary<int, (string Recipe, int Filled)>();
            int slots = capacity;
            List<(int Color, int Count)> budgets = null;
            foreach (string token in tokens)
            {
                if (token.StartsWith("!", StringComparison.Ordinal))
                {
                    budgets = new List<(int, int)>();
                    int i = 1;
                    while (i < token.Length)
                    {
                        int color = token[i] - 'A';
                        int j = i + 1;
                        while (j < token.Length && char.IsDigit(token[j]))
                        {
                            j++;
                        }

                        if (j == i + 1)
                        {
                            throw new FormatException($"a mix budget is a color letter and a count: '{token}'");
                        }

                        budgets.Add((color, int.Parse(token.Substring(i + 1, j - i - 1), System.Globalization.CultureInfo.InvariantCulture)));
                        i = j;
                    }

                    continue;
                }

                if (token.StartsWith("=", StringComparison.Ordinal))
                {
                    int plus = token.IndexOf('+');
                    string recipe = plus < 0 ? token.Substring(1) : token.Substring(1, plus - 1);
                    int filled = plus < 0 ? 0 : int.Parse(token.Substring(plus + 1), System.Globalization.CultureInfo.InvariantCulture);
                    if (recipe.Length == 0 || filled > recipe.Length)
                    {
                        throw new FormatException($"a vial is '=' and its recipe, and '+n' filled: '{token}'");
                    }

                    vials[bottles.Count] = (recipe, filled);
                    slots = Math.Max(slots, recipe.Length);
                    bottles.Add(("", -1, false, recipe.Length, false));
                    continue;
                }

                string cells = token;
                bool mixer = cells.StartsWith("@", StringComparison.Ordinal);
                if (mixer)
                {
                    cells = cells.Substring(1);
                }

                int cap = mixer ? MixerCapacity : capacity;
                int colon = cells.IndexOf(':');
                if (colon >= 0)
                {
                    cap = int.Parse(cells.Substring(colon + 1), System.Globalization.CultureInfo.InvariantCulture);
                    cells = cells.Substring(0, colon);
                }

                int lid = -1;
                bool open = false;
                int hash = cells.IndexOf('#');
                if (hash >= 0)
                {
                    if (hash + 1 >= cells.Length || !char.IsLetter(cells[hash + 1]))
                    {
                        throw new FormatException($"a lid needs its color after '#': '{token}'");
                    }

                    char letter = cells[hash + 1];
                    open = char.IsLower(letter);
                    lid = char.ToUpperInvariant(letter) - 'A';
                    cells = cells.Substring(0, hash);
                }

                if (cells == "-" && !mixer)
                {
                    cells = "";
                }

                if (cells.Length > cap)
                {
                    throw new FormatException($"bottle '{token}' holds more than {cap}");
                }

                slots = Math.Max(slots, cap);
                bottles.Add((cells, lid, open, cap, mixer));
            }

            PuzzleState state = Empty(bottles.Count, slots);
            if (budgets != null)
            {
                state._data[2] = 1;
                foreach ((int color, int count) in budgets)
                {
                    state.SetMixBudget(color, count);
                }
            }

            for (int b = 0; b < bottles.Count; b++)
            {
                (string cells, int lid, bool open, int cap, bool mixer) = bottles[b];
                state.SetCapacity(b, cap);
                state.SetMixer(b, mixer);
                if (vials.TryGetValue(b, out (string Recipe, int Filled) vial))
                {
                    var colors = new List<int>();
                    foreach (char letter in vial.Recipe)
                    {
                        colors.Add(letter - 'A');
                    }

                    state.SetRecipe(b, colors);
                    for (int i = 0; i < vial.Filled; i++)
                    {
                        state.Push(b, colors[i]);
                    }
                }
                foreach (char letter in cells)
                {
                    if (!char.IsLetter(letter))
                    {
                        throw new FormatException($"'{letter}' is not a color in '{text}'");
                    }

                    state.Push(b, char.ToUpperInvariant(letter) - 'A', char.IsLower(letter));
                }

                if (lid >= 0)
                {
                    state.SetLid(b, lid, open);
                }
            }

            return state;
        }

        public bool Equals(PuzzleState other)
        {
            if (other is null || other._data.Length != _data.Length)
            {
                return false;
            }

            for (int i = 0; i < _data.Length; i++)
            {
                if (_data[i] != other._data[i])
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return obj is PuzzleState other && Equals(other);
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (byte b in _data)
            {
                hash = unchecked(hash * 31 + b);
            }

            return hash;
        }

        public override string ToString()
        {
            return Encode(Slots);
        }
    }

    public readonly struct StateKey : IEquatable<StateKey>
    {
        public StateKey(ulong a, ulong b)
        {
            A = a;
            B = b;
        }

        public ulong A { get; }

        public ulong B { get; }

        public bool Equals(StateKey other)
        {
            return A == other.A && B == other.B;
        }

        public override bool Equals(object obj)
        {
            return obj is StateKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((int)A ^ (int)(A >> 32) ^ (int)B);
        }
    }
}
