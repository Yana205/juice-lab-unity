using System;
using System.Collections.Generic;

namespace JuiceLab.Core
{
    /// <summary>What the customer asks for: so many items of one tier, paid in coins.</summary>
    public readonly struct Order
    {
        public readonly int Tier;
        public readonly int Count;
        public readonly int Coins;

        public Order(int tier, int count, int coins)
        {
            Tier = tier;
            Count = count;
            Coins = coins;
        }
    }

    /// <summary>The numbers of the loop. The Unity side fills this from the GameRules asset.</summary>
    public sealed class SessionRules
    {
        public int Width = 4;
        public int Height = 4;
        public int MaxTier = 5;
        public int StartItems = 8;
        /// <summary>The tiers of the first items, used in a loop. Mostly first tier, so the first order is one merge away.</summary>
        public int[] StartTiers = { 1, 1, 1, 1, 2, 1, 2, 3 };
        public int BaseCoins = 10;
        /// <summary>The orders, in a loop: tier then count, two numbers per order.</summary>
        public int[] Orders = { 2, 1, 3, 1, 2, 3, 4, 1, 3, 2 };
    }

    public enum SessionState { Playing, ChestReady }

    /// <summary>Everything one drag changed, for the view to animate.</summary>
    public sealed class MoveOutcome
    {
        public MoveResult Result;
        public int From, To;
        /// <summary>The tier made by a merge, or 0.</summary>
        public int MergedTier;
        /// <summary>The merged item went straight to the order.</summary>
        public bool Delivered;
        public bool OrderCompleted;
        /// <summary>Cells where a new item appeared after the move.</summary>
        public readonly List<int> Spawned = new List<int>();
        /// <summary>Cells that were cleared to keep the board playable.</summary>
        public readonly List<int> Removed = new List<int>();
    }

    /// <summary>
    /// The playable loop around the reward: merge items, the merged item that matches the order is delivered,
    /// a finished order earns a chest, claiming the chest pays coins and brings the next order.
    /// Plain C#, no Unity, the same seed gives the same game.
    /// </summary>
    public sealed class GameSession
    {
        readonly SessionRules rules;
        readonly DeterministicRandom random;

        public MergeBoard Board { get; }
        public Order Order { get; private set; }
        public int Delivered { get; private set; }
        public int Coins { get; private set; }
        public int OrdersDone { get; private set; }
        public SessionState State { get; private set; }

        public GameSession(SessionRules rules, int seed)
        {
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (rules.Orders == null || rules.Orders.Length < 2 || rules.Orders.Length % 2 != 0)
                throw new ArgumentException("Orders are pairs of tier and count.");
            random = new DeterministicRandom(seed);
            Board = new MergeBoard(rules.Width, rules.Height, rules.MaxTier);
            int start = Math.Min(rules.StartItems, Board.CellCount);
            for (int i = 0; i < start; i++)
            {
                int tier = rules.StartTiers == null || rules.StartTiers.Length == 0 ? 1 : rules.StartTiers[i % rules.StartTiers.Length];
                Board.Spawn(Math.Max(1, Math.Min(tier, rules.MaxTier - 1)), random);
            }
            KeepPlayable(null);
            Order = OrderAt(0);
        }

        /// <summary>The order at a place in the loop. Coins double with each tier.</summary>
        public Order OrderAt(int number)
        {
            int pairs = rules.Orders.Length / 2;
            int at = ((number % pairs) + pairs) % pairs * 2;
            int tier = Math.Max(2, Math.Min(rules.Orders[at], rules.MaxTier));
            int count = Math.Max(1, rules.Orders[at + 1]);
            return new Order(tier, count, rules.BaseCoins * (1 << (tier - 1)) * count);
        }

        public MoveOutcome Move(int from, int to)
        {
            var outcome = new MoveOutcome { From = from, To = to, Result = MoveResult.Rejected };
            if (State != SessionState.Playing) return outcome;

            outcome.Result = Board.Move(from, to);
            if (outcome.Result != MoveResult.Merged) return outcome;

            outcome.MergedTier = Board[to];
            if (outcome.MergedTier == Order.Tier)
            {
                Board[to] = MergeBoard.Empty;
                outcome.Delivered = true;
                Delivered++;
                if (Delivered >= Order.Count)
                {
                    outcome.OrderCompleted = true;
                    State = SessionState.ChestReady;
                }
            }

            int spawned = Board.Spawn(1, random);
            if (spawned >= 0) outcome.Spawned.Add(spawned);
            KeepPlayable(outcome);
            return outcome;
        }

        /// <summary>Opens the chest: pays the order's coins and brings the next order. Returns the coins paid.</summary>
        public int ClaimReward()
        {
            if (State != SessionState.ChestReady) return 0;
            int paid = Order.Coins;
            Coins += paid;
            OrdersDone++;
            Delivered = 0;
            Order = OrderAt(OrdersDone);
            State = SessionState.Playing;
            return paid;
        }

        /// <summary>Pays coins outside an order, for example when the reward is replayed in the lab.</summary>
        public void Grant(int coins)
        {
            if (coins > 0) Coins += coins;
        }

        /// <summary>A merge must always be possible: add first-tier items, or on a full board clear the highest one.</summary>
        void KeepPlayable(MoveOutcome outcome)
        {
            int guard = Board.CellCount * 4;
            while (!Board.HasMerge() && guard-- > 0)
            {
                int spawned = Board.Spawn(1, random);
                if (spawned >= 0)
                {
                    outcome?.Spawned.Add(spawned);
                    continue;
                }
                int highest = Board.HighestCell();
                Board[highest] = MergeBoard.Empty;
                outcome?.Spawned.Remove(highest);
                outcome?.Removed.Add(highest);
            }
        }
    }
}
