using System;
using System.Collections.Generic;

namespace JuiceLab.Core
{
    /// <summary>What a drag from one cell to another did.</summary>
    public enum MoveResult { Rejected, Moved, Swapped, Merged }

    /// <summary>
    /// A merge-2 board: a grid of items, each with a tier (0 is an empty cell). Dropping an item on one of the same tier
    /// merges them into the next tier. Cells are numbered row by row from the bottom left.
    /// </summary>
    public sealed class MergeBoard
    {
        public const int Empty = 0;

        readonly int[] cells;

        public int Width { get; }
        public int Height { get; }
        public int MaxTier { get; }
        public int CellCount => cells.Length;

        public MergeBoard(int width, int height, int maxTier)
        {
            if (width < 1 || height < 1) throw new ArgumentException("A board needs at least one cell.");
            if (maxTier < 2) throw new ArgumentException("Merging needs at least two tiers.");
            Width = width;
            Height = height;
            MaxTier = maxTier;
            cells = new int[width * height];
        }

        public int this[int index]
        {
            get => cells[index];
            set
            {
                if (value < Empty || value > MaxTier) throw new ArgumentOutOfRangeException(nameof(value));
                cells[index] = value;
            }
        }

        public bool InBounds(int index) => index >= 0 && index < cells.Length;

        public int ItemCount
        {
            get
            {
                int count = 0;
                foreach (int tier in cells) if (tier != Empty) count++;
                return count;
            }
        }

        public bool CanMerge(int from, int to) =>
            InBounds(from) && InBounds(to) && from != to && cells[from] != Empty && cells[from] == cells[to] && cells[from] < MaxTier;

        /// <summary>Drags the item in one cell onto another: it merges, moves into an empty cell, or trades places.</summary>
        public MoveResult Move(int from, int to)
        {
            if (!InBounds(from) || !InBounds(to) || from == to || cells[from] == Empty) return MoveResult.Rejected;
            if (CanMerge(from, to))
            {
                cells[to]++;
                cells[from] = Empty;
                return MoveResult.Merged;
            }
            if (cells[to] == Empty)
            {
                cells[to] = cells[from];
                cells[from] = Empty;
                return MoveResult.Moved;
            }
            (cells[from], cells[to]) = (cells[to], cells[from]);
            return MoveResult.Swapped;
        }

        /// <summary>True when two items of the same tier (below the top tier) are on the board, wherever they are.</summary>
        public bool HasMerge()
        {
            var seen = new bool[MaxTier + 1];
            foreach (int tier in cells)
            {
                if (tier == Empty || tier >= MaxTier) continue;
                if (seen[tier]) return true;
                seen[tier] = true;
            }
            return false;
        }

        /// <summary>Puts an item in a random empty cell. Returns the cell, or -1 when the board is full.</summary>
        public int Spawn(int tier, DeterministicRandom random)
        {
            var empty = new List<int>();
            for (int i = 0; i < cells.Length; i++) if (cells[i] == Empty) empty.Add(i);
            if (empty.Count == 0) return -1;
            int index = empty[random.Range(empty.Count)];
            this[index] = tier;
            return index;
        }

        /// <summary>The cell of the highest item, or -1 on an empty board.</summary>
        public int HighestCell()
        {
            int best = -1;
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] != Empty && (best < 0 || cells[i] > cells[best])) best = i;
            return best;
        }

        public int[] Snapshot() => (int[])cells.Clone();
    }
}
