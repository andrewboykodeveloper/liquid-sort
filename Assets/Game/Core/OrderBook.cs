using System;
using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation;

namespace LiquidSort.Core
{
    public enum OrderPotion
    {
        Warm,
        Love,
        Heal,
        Silver,
    }

    public sealed class OrderBrew
    {
        public OrderBrew(string id, string layout, int essence, int shortest, string name, string done)
        {
            Id = id;
            Layout = layout;
            Essence = essence;
            Shortest = shortest;
            Name = name;
            Done = done;
        }

        public string Id { get; }

        public string Layout { get; }

        public int Essence { get; }

        public int Shortest { get; }

        public string Name { get; }

        public string Done { get; }

        public string LayoutHash => PotionSnapshot.Hash(Layout);

        public int StarsFor(int moves, int hints)
        {
            int stars = PotionOrder.MaxStars;
            if (moves > Shortest + 2)
            {
                stars--;
            }

            if (moves > 2 * Shortest + 2)
            {
                stars--;
            }

            return Math.Max(1, stars - hints);
        }
    }

    public enum OrderVisit
    {
        Story,
        New,
        Again,
    }

    public sealed class OrderCard
    {
        public OrderCard(int number, string orderId, string visitor, string who, string heading, string request, string thanks, OrderPotion potion, string ready, IReadOnlyList<OrderBrew> brews, OrderVisit visit = OrderVisit.Story, string title = null)
        {
            if (brews.Count != PotionOrder.BatchCount)
            {
                throw new ArgumentException($"an order has {PotionOrder.BatchCount} brews, not {brews.Count}", nameof(brews));
            }

            Number = number;
            OrderId = orderId;
            Visitor = visitor;
            Who = who;
            Heading = heading;
            Request = request;
            Thanks = thanks;
            Potion = potion;
            Ready = ready;
            Brews = brews;
            Visit = visit;
            Title = title ?? who;
        }

        public int Number { get; }

        public int Place => Number + 1;

        public OrderVisit Visit { get; }

        public string Title { get; }

        public string OrderId { get; }

        public int Revision => 1;

        public string ReceiptKey => OrderId + "/r" + Revision;

        public string Visitor { get; }

        public string Who { get; }

        public string Heading { get; }

        public string Request { get; }

        public string Thanks { get; }

        public OrderPotion Potion { get; }

        public string Ready { get; }

        public IReadOnlyList<OrderBrew> Brews { get; }

        public int IndexOf(string brewId)
        {
            for (int i = 0; i < Brews.Count; i++)
            {
                if (Brews[i].Id == brewId)
                {
                    return i;
                }
            }

            return -1;
        }

        public bool Holds(Meeting meeting)
        {
            foreach (OrderBrew brew in Brews)
            {
                var state = PuzzleState.Decode(brew.Layout, PotionOrder.Capacity);
                if ((meeting == Meeting.Fog && state.HasHidden) || (meeting == Meeting.Seal && state.HasLids))
                {
                    return true;
                }
            }

            return false;
        }

        public LevelInfo LevelOf(int index)
        {
            return new LevelInfo(10 + index, OrderId + "/" + Brews[index].Id, Revision, 0UL, LevelLabel.Normal, PotionOrder.Capacity, TipKind.None, Array.Empty<Move>(), Brews[index].Layout);
        }
    }

    public static class OrderBook
    {
        public const int Handmade = 4;

        public const int SearchBudget = 200000;

        private const string EndlessPrefix = "VILLAGE-";
        private const ulong EndlessSeed = 20261121UL;

        private static readonly string[] EssenceNames = { "order_essence_red", "order_essence_blue", "order_essence_yellow", "order_essence_green", "order_essence_purple", "order_essence_orange" };
        private static readonly string[] EssenceDone = { "order_essence_red_done", "order_essence_blue_done", "order_essence_yellow_done", "order_essence_green_done", "order_essence_purple_done", "order_essence_orange_done" };

        private static readonly string[] Visitors =
        {
            "visitor_shepherd", "visitor_baker", "visitor_hunter", "visitor_stranger", "visitor_woodcutter", "visitor_miller", "visitor_redcap", "visitor_frog",
        };

        private static readonly string[] Whos =
        {
            "order_tobias", "order_who_greta", "order_who_konrad", "order_who_pilgrim", "order_who_michel", "order_who_hans", "order_who_redcap", "order_who_frog",
        };

        private static readonly string[] Headings =
        {
            "order_heading", "order_heading_greta", "order_heading_konrad", "order_heading_pilgrim", "order_heading_michel", "order_heading_hans", "order_heading_redcap", "order_heading_frog",
        };

        private static readonly OrderPotion[] Potions =
        {
            OrderPotion.Warm, OrderPotion.Love, OrderPotion.Heal, OrderPotion.Silver, OrderPotion.Warm, OrderPotion.Love, OrderPotion.Heal, OrderPotion.Silver,
        };

        private static readonly string[] Readies =
        {
            "order_sealed", "order_ready_love", "order_ready_heal", "order_ready_silver", "order_sealed", "order_ready_love", "order_ready_heal", "order_ready_silver",
        };

        private static readonly string[] Ids = { "TOBIAS-WARM", "GRETA-LOVE", "KONRAD-HEAL", "PILGRIM-SILVER" };
        private static readonly string[] Requests = { "order_brief", "order_love_request", "order_hunter_request", "order_stranger_request" };
        private static readonly string[] Thanks = { "order_thanks", "order_love_thanks", "order_hunter_thanks", "order_stranger_thanks" };

        private static readonly string[] Names = { "tobias", "greta", "konrad", "pilgrim", "michel", "hans", "redcap", "frog" };
        private const int Newcomers = 4;
        private const int Variants = 2;

        public static OrderCard First => Tobias();

        public static OrderCard At(int number)
        {
            if (number < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "the first order is 0");
            }

            switch (number)
            {
                case 0:
                    return First;
                case 1:
                    return Villager(1, new[]
                    {
                        Brew("rose", "BCBC CAAC - =BBAA", PuzzleState.Red, 6),
                        Brew("lilac", "AACC BCBC - @ =EE", PuzzleState.Purple, 5),
                        Brew("honey", "ABAB BCCB - =AACC", PuzzleState.Yellow, 6),
                    });
                case 2:
                    return Villager(2, new[]
                    {
                        Brew("herb", "AACA ABBC - @ =AADD", PuzzleState.Green, 6),
                        Brew("spring", "ABAB CACA - =CCBB", PuzzleState.Blue, 7),
                        Brew("heather", "CCAA CBBC - @ =EE", PuzzleState.Purple, 6),
                    });
                case 3:
                    return Villager(3, new[]
                    {
                        Brew("shadow", "CAAC CCBB - @ =CCEE", PuzzleState.Purple, 7),
                        Brew("hearth", "CAAB BCBA - @ =DDFF", PuzzleState.Orange, 8),
                        Brew("dew", "CACA BCBC - =BBAA", PuzzleState.Red, 7),
                    });
                default:
                    return Endless(number);
            }
        }

        public static string WhoAt(int number)
        {
            if (number < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "the first order is 0");
            }

            if (number < Handmade)
            {
                return Whos[number];
            }

            int turn = number - Handmade;
            return Whos[turn < Newcomers ? Handmade + turn : (turn - Newcomers) % Visitors.Length];
        }

        public static OrderCard Find(string orderId)
        {
            for (int i = 0; i < Handmade; i++)
            {
                if (Ids[i] == orderId)
                {
                    return At(i);
                }
            }

            if (orderId.StartsWith(EndlessPrefix, StringComparison.Ordinal) && int.TryParse(orderId.Substring(EndlessPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number >= Handmade)
            {
                OrderCard card = At(number);
                return card.OrderId == orderId ? card : null;
            }

            return null;
        }

        public static int ShortestOf(string layout, int capacity, int budget = SearchBudget)
        {
            int depth = Search(layout, capacity, budget, true, null);
            return depth >= 0 ? depth : -1;
        }

        public static IReadOnlyList<Move> UnneededMixLesson(string layout, int capacity, int budget = SearchBudget)
        {
            if (Search(layout, capacity, budget, false, null) != -1)
            {
                return Array.Empty<Move>();
            }

            var path = new List<Move>();
            if (Search(layout, capacity, budget, true, path) < 0)
            {
                return Array.Empty<Move>();
            }

            var state = PuzzleState.Decode(layout, capacity);
            HashSet<int> needed = RecipeColors(state);
            for (int i = 0; i < path.Count; i++)
            {
                PourResult result = state.Pour(path[i].From, path[i].To);
                if (result.MixedColor >= 0 && !needed.Contains(result.MixedColor))
                {
                    int through = i + 1 < path.Count && path[i + 1].From == path[i].To ? i + 1 : i;
                    return path.GetRange(0, through + 1);
                }
            }

            return Array.Empty<Move>();
        }

        public static bool HasTwoMixes(PuzzleState state)
        {
            int mixes = 0;
            foreach (int color in RecipeColors(state))
            {
                if (!PuzzleState.IsPrimary(color))
                {
                    mixes++;
                }
            }

            return mixes >= 2;
        }

        private static HashSet<int> RecipeColors(PuzzleState state)
        {
            var colors = new HashSet<int>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                if (!state.IsVial(b))
                {
                    continue;
                }

                for (int i = 0; i < PuzzleState.MaxSlots; i++)
                {
                    int color = state.RecipeAt(b, i);
                    if (color >= 0)
                    {
                        colors.Add(color);
                    }
                }
            }

            return colors;
        }

        private static int Search(string layout, int capacity, int budget, bool unneededMixes, List<Move> path)
        {
            var start = PuzzleState.Decode(layout, capacity);
            if (start.IsWon)
            {
                return 0;
            }

            HashSet<int> needed = RecipeColors(start);
            ulong[] scratch = new ulong[Math.Max(1, start.BottleCount)];
            StateKey startKey = start.CanonicalKey(scratch);
            var links = new Dictionary<StateKey, Link> { { startKey, new Link(startKey, default) } };
            var frontier = new List<(PuzzleState State, StateKey Key)> { (start, startKey) };
            for (int depth = 1; frontier.Count > 0; depth++)
            {
                var next = new List<(PuzzleState State, StateKey Key)>();
                foreach ((PuzzleState state, StateKey key) in frontier)
                {
                    foreach (Move move in Solver.OrderedMoves(state))
                    {
                        PuzzleState after = state.Clone();
                        PourResult result = after.Pour(move.From, move.To);
                        if (!result.Accepted || !unneededMixes && result.MixedColor >= 0 && !needed.Contains(result.MixedColor))
                        {
                            continue;
                        }

                        if (result.Won)
                        {
                            if (path != null)
                            {
                                path.Add(move);
                                for (StateKey at = key; !at.Equals(startKey); at = links[at].Parent)
                                {
                                    path.Insert(0, links[at].Move);
                                }
                            }

                            return depth;
                        }

                        StateKey afterKey = after.CanonicalKey(scratch);
                        if (links.ContainsKey(afterKey))
                        {
                            continue;
                        }

                        links.Add(afterKey, new Link(key, move));
                        if (links.Count > budget)
                        {
                            return -2;
                        }

                        next.Add((after, afterKey));
                    }
                }

                frontier = next;
            }

            return -1;
        }

        private static OrderBrew Brew(string id, string layout, int essence, int shortest)
        {
            return new OrderBrew(id, layout, essence, shortest, EssenceNames[essence], EssenceDone[essence]);
        }

        private static OrderCard Tobias()
        {
            return new OrderCard(0, Ids[0], Visitors[0], Whos[0], Headings[0], Requests[0], Thanks[0], Potions[0], Readies[0], new[]
            {
                new OrderBrew("base", "BCBB ABCA - =CCAA", PuzzleState.Yellow, 7, "order_batch_0", "order_batch_done_0"),
                new OrderBrew("spark", "AA C B @ =FF !F2", PuzzleState.Orange, 3, "order_batch_1", "order_batch_done_1"),
                new OrderBrew("binder", "BCA B - =CB", PuzzleState.Blue, 3, "order_batch_2", "order_batch_done_2"),
            });
        }

        private static OrderCard Villager(int who, OrderBrew[] brews)
        {
            return new OrderCard(who, Ids[who], Visitors[who], Whos[who], Headings[who], Requests[who], Thanks[who], Potions[who], Readies[who], brews);
        }

        private static OrderCard Endless(int number)
        {
            int turn = number - Handmade;
            int who;
            string request;
            OrderVisit visit = turn < Newcomers ? OrderVisit.New : OrderVisit.Again;
            if (visit == OrderVisit.New)
            {
                who = Handmade + turn;
                request = "order_new_" + Names[who];
            }
            else
            {
                int back = turn - Newcomers;
                who = back % Visitors.Length;
                request = "order_again_" + Names[who] + "_" + (back / Visitors.Length % Variants).ToString(CultureInfo.InvariantCulture);
            }

            string title = visit == OrderVisit.Again ? "order_again_title_" + Names[who] : Whos[who];
            var random = new Pcg32(EndlessSeed * 1000003UL + (ulong)number, 29);
            int[] primaries = new[] { PuzzleState.Red, PuzzleState.Blue, PuzzleState.Yellow };
            int[] mixes = new[] { PuzzleState.Green, PuzzleState.Purple, PuzzleState.Orange };
            ShuffleArray(primaries, random);
            ShuffleArray(mixes, random);
            var fog = new Pcg32(EndlessSeed * 7919UL + (ulong)number, 31);

            var seal = new Pcg32(EndlessSeed * 104729UL + (ulong)number, 37);
            Func<IRandom, int, OrderBrew> dealSecond = (r, empties) => turn % 2 == 0 ? Mix("b", mixes[0], r, empties) : OverPrimary("b", mixes[0], r, empties);
            Func<IRandom, int, OrderBrew> dealThird = (r, empties) => number >= 10 ? TwoMixes("c", mixes[1], mixes[0], r, empties) : Sort("c", primaries[2], primaries[0], primaries[1], r, empties);
            OrderBrew first = Fogged(Sort("a", primaries[0], primaries[1], primaries[2], random), turn == 0 ? 1 : 1 + turn % 2, fog);
            OrderBrew second = dealSecond(random, 1);
            OrderBrew third = dealThird(random, 1);

            if (turn >= 2)
            {
                OrderBrew sealedSecond = Sealed(dealSecond(seal, 2), true, seal);
                if (PuzzleState.Decode(sealedSecond.Layout, PotionOrder.Capacity).HasLids)
                {
                    second = sealedSecond;
                }
                else
                {
                    OrderBrew sealedThird = Sealed(dealThird(seal, 2), true, seal);
                    if (PuzzleState.Decode(sealedThird.Layout, PotionOrder.Capacity).HasLids)
                    {
                        third = sealedThird;
                    }
                }
            }

            OrderBrew[] brews = new[] { first, second, third };
            return new OrderCard(number, EndlessPrefix + number.ToString(CultureInfo.InvariantCulture), Visitors[who], Whos[who], Headings[who], request, request + "_thanks", Potions[who], Readies[who], brews, visit, title);
        }

        private static OrderBrew Sort(string id, int essence, int under, int other, IRandom random, int empties = 1)
        {
            return Dealt(id, new[] { under, under, essence, essence }, new[] { other, other, other, other }, essence, 6, 8, random, empties);
        }

        private static OrderBrew Mix(string id, int mix, IRandom random, int empties = 1)
        {
            (int a, int b) = LevelGenerator.Ingredients(mix);
            int other = Third(a, b);
            return Dealt(id, new[] { mix, mix }, new[] { other, other, other, a, b, other }, mix, 5, 7, random, empties);
        }

        private static OrderBrew OverPrimary(string id, int mix, IRandom random, int empties = 1)
        {
            (int a, int b) = LevelGenerator.Ingredients(mix);
            int under = Third(a, b);
            return Dealt(id, new[] { under, under, mix, mix }, new[] { a, b, under, under }, mix, 6, 8, random, empties);
        }

        private static OrderBrew TwoMixes(string id, int top, int bottom, IRandom random, int empties = 1)
        {
            (int a, int b) = LevelGenerator.Ingredients(top);
            (int c, int d) = LevelGenerator.Ingredients(bottom);
            int own = a == c || a == d ? b : a;
            int theirs = c == a || c == b ? d : c;
            return Dealt(id, new[] { bottom, bottom, top, top }, new[] { theirs, theirs, own, own }, top, 7, 10, random, empties);
        }

        private static OrderBrew Fogged(OrderBrew brew, int flasks, IRandom random)
        {
            var state = PuzzleState.Decode(brew.Layout, PotionOrder.Capacity);
            var shelves = new List<int>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                if (!state.IsVial(b) && !state.IsMixer(b) && state.Size(b) >= 2)
                {
                    shelves.Add(b);
                }
            }

            for (int n = 0; n < flasks && shelves.Count > 0; n++)
            {
                int flask = shelves[random.Range(0, shelves.Count)];
                shelves.Remove(flask);
                for (int i = 0; i < state.Size(flask) - 1; i++)
                {
                    state.SetHidden(flask, i, true);
                }
            }

            string layout = state.Encode(PotionOrder.Capacity);
            return new OrderBrew(brew.Id, layout, brew.Essence, ShortestOf(layout, PotionOrder.Capacity), brew.Name, brew.Done);
        }

        private static OrderBrew Sealed(OrderBrew brew, bool now, IRandom random)
        {
            if (!now)
            {
                return brew;
            }

            var start = PuzzleState.Decode(brew.Layout, PotionOrder.Capacity);
            int[] counts = start.ColorCounts();
            var pairs = new List<(int Flask, int Color)>();
            for (int b = 0; b < start.BottleCount; b++)
            {
                if (start.IsVial(b) || start.IsMixer(b))
                {
                    continue;
                }

                for (int c = 0; c < counts.Length; c++)
                {
                    if (counts[c] - CountIn(start, b, c) >= PotionOrder.Capacity)
                    {
                        pairs.Add((b, c));
                    }
                }
            }

            for (int i = pairs.Count - 1; i > 0; i--)
            {
                int j = random.Range(0, i + 1);
                (pairs[i], pairs[j]) = (pairs[j], pairs[i]);
            }

            foreach ((int flask, int color) in pairs)
            {
                PuzzleState state = start.Clone();
                state.SetLid(flask, color, false);
                string layout = state.Encode(PotionOrder.Capacity);
                int shortest = ShortestOf(layout, PotionOrder.Capacity);
                if (shortest > 0)
                {
                    return new OrderBrew(brew.Id, layout, brew.Essence, shortest, brew.Name, brew.Done);
                }
            }

            return brew;
        }

        private static int CountIn(PuzzleState state, int flask, int color)
        {
            int count = 0;
            for (int i = 0; i < state.Size(flask); i++)
            {
                if (state.ColorAt(flask, i) == color)
                {
                    count++;
                }
            }

            return count;
        }

        private static int Third(int a, int b)
        {
            return PuzzleState.Red + PuzzleState.Blue + PuzzleState.Yellow - a - b;
        }

        private static OrderBrew Dealt(string id, int[] recipe, int[] noise, int essence, int least, int most, IRandom random, int empties = 1)
        {
            var spec = new OrderSpec { Capacity = PotionOrder.Capacity, Empties = empties, MaxRun = 2, Noise = noise };
            spec.Recipes.Add(recipe);
            string closest = null;
            int closestShortest = 0;
            for (int attempt = 0; attempt < 300; attempt++)
            {
                PuzzleState state = LevelGenerator.DealOrder(spec, random);
                if (state == null)
                {
                    continue;
                }

                string layout = state.Encode(spec.Capacity);
                int shortest = ShortestOf(layout, spec.Capacity);
                if (shortest >= least && shortest <= most)
                {
                    return Brew(id, layout, essence, shortest);
                }

                if (shortest > 0 && (closest == null || Math.Abs(shortest - least) < Math.Abs(closestShortest - least)))
                {
                    closest = layout;
                    closestShortest = shortest;
                }
            }

            return closest != null ? Brew(id, closest, essence, closestShortest) : throw new InvalidOperationException($"no solvable field for {spec}");
        }

        private readonly struct Link
        {
            public Link(StateKey parent, Move move)
            {
                Parent = parent;
                Move = move;
            }

            public StateKey Parent { get; }

            public Move Move { get; }
        }

        private static void ShuffleArray(int[] items, IRandom random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = random.Range(0, i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
