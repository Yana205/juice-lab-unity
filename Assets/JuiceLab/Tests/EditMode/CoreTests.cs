using System.Linq;
using JuiceLab.Core;
using NUnit.Framework;

namespace JuiceLab.Tests
{
    /// <summary>The rules of the merge loop, tested as plain C#: no scene, no frame, no Unity object.</summary>
    public class CoreTests
    {
        static MergeBoard Board(params int[] cells)
        {
            var board = new MergeBoard(cells.Length, 1, 5);
            for (int i = 0; i < cells.Length; i++) board[i] = cells[i];
            return board;
        }

        [Test]
        public void Move_SameTier_MergesIntoTheNextTier()
        {
            MergeBoard board = Board(2, 2, 0);
            Assert.AreEqual(MoveResult.Merged, board.Move(0, 1));
            CollectionAssert.AreEqual(new[] { 0, 3, 0 }, board.Snapshot());
        }

        [Test]
        public void Move_OntoEmptyCell_Moves()
        {
            MergeBoard board = Board(2, 0, 0);
            Assert.AreEqual(MoveResult.Moved, board.Move(0, 2));
            CollectionAssert.AreEqual(new[] { 0, 0, 2 }, board.Snapshot());
        }

        [Test]
        public void Move_DifferentTiers_Swap()
        {
            MergeBoard board = Board(1, 3);
            Assert.AreEqual(MoveResult.Swapped, board.Move(0, 1));
            CollectionAssert.AreEqual(new[] { 3, 1 }, board.Snapshot());
        }

        [Test]
        public void Move_FromEmptyOrOutside_IsRejected()
        {
            MergeBoard board = Board(0, 1);
            Assert.AreEqual(MoveResult.Rejected, board.Move(0, 1));
            Assert.AreEqual(MoveResult.Rejected, board.Move(1, 1));
            Assert.AreEqual(MoveResult.Rejected, board.Move(1, 9));
            CollectionAssert.AreEqual(new[] { 0, 1 }, board.Snapshot());
        }

        [Test]
        public void Move_TwoTopTierItems_DoNotMerge()
        {
            MergeBoard board = Board(5, 5);
            Assert.AreEqual(MoveResult.Swapped, board.Move(0, 1));
            Assert.IsFalse(board.HasMerge());
        }

        [Test]
        public void HasMerge_NeedsTwoOfATier()
        {
            Assert.IsFalse(Board(1, 2, 3, 0).HasMerge());
            Assert.IsTrue(Board(1, 2, 3, 2).HasMerge());
        }

        [Test]
        public void Session_SameSeed_GivesTheSameBoard()
        {
            int[] a = new GameSession(new SessionRules(), 42).Board.Snapshot();
            int[] b = new GameSession(new SessionRules(), 42).Board.Snapshot();
            int[] c = new GameSession(new SessionRules(), 43).Board.Snapshot();
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(a, c);
        }

        [Test]
        public void Session_StartsWithAMergeAndTheFirstOrder()
        {
            var session = new GameSession(new SessionRules(), 7);
            Assert.IsTrue(session.Board.HasMerge());
            Assert.AreEqual(8, session.Board.ItemCount);
            Assert.AreEqual(2, session.Order.Tier);
            Assert.AreEqual(1, session.Order.Count);
            Assert.AreEqual(20, session.Order.Coins);
            Assert.AreEqual(SessionState.Playing, session.State);
        }

        [Test]
        public void Session_MergingTheOrderedTier_DeliversIt_AndEarnsTheChest()
        {
            var session = new GameSession(new SessionRules(), 7);
            (int from, int to) = Pair(session.Board, 1);

            MoveOutcome outcome = session.Move(from, to);

            Assert.AreEqual(MoveResult.Merged, outcome.Result);
            Assert.AreEqual(2, outcome.MergedTier);
            Assert.IsTrue(outcome.Delivered);
            Assert.IsTrue(outcome.OrderCompleted);
            Assert.AreEqual(SessionState.ChestReady, session.State);
            Assert.AreEqual(0, session.Coins, "Coins are paid when the chest is opened, not before.");
        }

        [Test]
        public void Session_WhileTheChestWaits_MovesAreRejected()
        {
            var session = new GameSession(new SessionRules(), 7);
            (int from, int to) = Pair(session.Board, 1);
            session.Move(from, to);
            int[] before = session.Board.Snapshot();

            (int a, int b) = Pair(session.Board, 1);
            Assert.AreEqual(MoveResult.Rejected, session.Move(a, b).Result);
            CollectionAssert.AreEqual(before, session.Board.Snapshot());
        }

        [Test]
        public void Session_ClaimReward_PaysOnce_AndBringsTheNextOrder()
        {
            var session = new GameSession(new SessionRules(), 7);
            (int from, int to) = Pair(session.Board, 1);
            session.Move(from, to);

            Assert.AreEqual(20, session.ClaimReward());
            Assert.AreEqual(20, session.Coins);
            Assert.AreEqual(0, session.ClaimReward(), "A second claim pays nothing.");
            Assert.AreEqual(3, session.Order.Tier);
            Assert.AreEqual(0, session.Delivered);
            Assert.AreEqual(SessionState.Playing, session.State);
        }

        [Test]
        public void Session_AnOrderForThree_NeedsThreeDeliveries()
        {
            var rules = new SessionRules { Orders = new[] { 2, 3 } };
            var session = new GameSession(rules, 11);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(SessionState.Playing, session.State);
                (int from, int to) = Pair(session.Board, 1);
                Assert.IsTrue(session.Move(from, to).Delivered);
            }
            Assert.AreEqual(SessionState.ChestReady, session.State);
            Assert.AreEqual(60, session.ClaimReward());
        }

        /// <summary>The board must never dead-end: after any merge there is always another merge to make.</summary>
        [Test]
        public void Session_PlayedByABot_NeverRunsOutOfMoves([Values(1, 7, 99, 12345)] int seed)
        {
            var session = new GameSession(new SessionRules(), seed);
            for (int turn = 0; turn < 400; turn++)
            {
                if (session.State == SessionState.ChestReady) session.ClaimReward();
                Assert.IsTrue(session.Board.HasMerge(), $"No merge left on turn {turn}.");
                int tier = Enumerable.Range(1, 4).First(t => session.Board.Snapshot().Count(c => c == t) >= 2);
                (int from, int to) = Pair(session.Board, tier);
                Assert.AreEqual(MoveResult.Merged, session.Move(from, to).Result);
            }
            Assert.Greater(session.OrdersDone, 20);
            Assert.Greater(session.Coins, 0);
        }

        [Test]
        public void Order_CoinsDoubleWithEachTier()
        {
            var session = new GameSession(new SessionRules { BaseCoins = 10, Orders = new[] { 2, 1, 3, 1, 4, 2 } }, 1);
            Assert.AreEqual(20, session.OrderAt(0).Coins);
            Assert.AreEqual(40, session.OrderAt(1).Coins);
            Assert.AreEqual(160, session.OrderAt(2).Coins);
            Assert.AreEqual(20, session.OrderAt(3).Coins, "The orders loop.");
        }

        [Test]
        public void ParticleBudget_GrantsOnlyWhatIsLeft()
        {
            var budget = new ParticleBudget(100);
            Assert.AreEqual(30, budget.Grant(30, 0));
            Assert.AreEqual(10, budget.Grant(30, 90));
            Assert.AreEqual(0, budget.Grant(30, 100));
            Assert.AreEqual(0, budget.Grant(30, 250));
        }

        static (int from, int to) Pair(MergeBoard board, int tier)
        {
            int[] cells = Enumerable.Range(0, board.CellCount).Where(i => board[i] == tier).Take(2).ToArray();
            Assert.AreEqual(2, cells.Length, $"The board has no pair of tier {tier}.");
            return (cells[0], cells[1]);
        }
    }
}
